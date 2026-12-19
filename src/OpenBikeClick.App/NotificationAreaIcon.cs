using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.WindowsAndMessaging;
using OpenBikeClick.Presentation;

namespace OpenBikeClick.App;

/// <summary>
/// The app's icon next to the clock, and its menu (tray-icon design D3, D4). The Windows App SDK has no API for it, so
/// this talks to Shell_NotifyIcon through a window of its own that is never shown. It is a top-level window and not a
/// message-only one, because only top-level windows hear that the taskbar was created again.
/// </summary>
internal sealed class NotificationAreaIcon : INotificationAreaIcon, IDisposable
{
    private const string ClassName = "OpenBikeClick.NotificationArea";
    private const string Tooltip = "OpenBikeClick";
    private const uint IconId = 1;
    private const uint IconMessage = PInvoke.WM_APP + 1;

    // shellapi.h: NINF_KEY (1) added to NIN_SELECT, which is what Enter or Space on the icon sends.
    private const uint KeySelect = PInvoke.NIN_SELECT | 1;

    private const int OpenCommand = 1;
    private const int QuitCommand = 2;

    // Held here, so that the garbage collector does not take the callback Windows still calls.
    private readonly WNDPROC _windowProcedure;
    private readonly string _iconPath;
    private readonly uint _taskbarCreated;
    private readonly HWND _window;
    private HICON _picture;
    private bool _wanted;
    private bool _shown;

    public NotificationAreaIcon(string iconPath)
    {
        _iconPath = iconPath;
        _windowProcedure = WindowProcedure;
        _taskbarCreated = PInvoke.RegisterWindowMessage("TaskbarCreated");
        _window = CreateHiddenWindow(_windowProcedure);
        DarkMenus.Allow();
    }

    public event EventHandler? OpenRequested;

    public event EventHandler? QuitRequested;

    public bool Show()
    {
        if (_window.IsNull)
        {
            return false;
        }

        _wanted = true;

        // Modifying fails when the icon is not there, for example after Explorer has stopped.
        _shown = (_shown && Notify(NOTIFY_ICON_MESSAGE.NIM_MODIFY)) || Add();
        return _shown;
    }

    public void Hide()
    {
        _wanted = false;
        if (_shown)
        {
            _shown = false;
            Notify(NOTIFY_ICON_MESSAGE.NIM_DELETE);
        }
    }

    public void Dispose()
    {
        Hide();
        if (!_window.IsNull)
        {
            PInvoke.DestroyWindow(_window);
        }

        ReleasePicture();
    }

    private static unsafe HWND CreateHiddenWindow(WNDPROC procedure)
    {
        fixed (char* name = ClassName)
        {
            var instance = PInvoke.GetModuleHandle(default(PCWSTR));
            var windowClass = new WNDCLASSEXW
            {
                cbSize = (uint)Marshal.SizeOf<WNDCLASSEXW>(),
                lpfnWndProc = procedure,
                hInstance = instance,
                lpszClassName = name,
            };
            PInvoke.RegisterClassEx(windowClass);
            return PInvoke.CreateWindowEx(
                WINDOW_EX_STYLE.WS_EX_TOOLWINDOW, name, name, WINDOW_STYLE.WS_POPUP, 0, 0, 0, 0, HWND.Null, HMENU.Null, instance, null);
        }
    }

    private bool Add()
    {
        LoadPicture();

        // An icon left from before would make Windows refuse a new one with the same id.
        Notify(NOTIFY_ICON_MESSAGE.NIM_DELETE);
        if (!Notify(NOTIFY_ICON_MESSAGE.NIM_ADD))
        {
            return false;
        }

        if (Notify(NOTIFY_ICON_MESSAGE.NIM_SETVERSION))
        {
            return true;
        }

        Notify(NOTIFY_ICON_MESSAGE.NIM_DELETE);
        return false;
    }

    private bool Notify(NOTIFY_ICON_MESSAGE message)
    {
        var data = new NOTIFYICONDATAW
        {
            cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATAW>(),
            hWnd = _window,
            uID = IconId,
            uFlags = NOTIFY_ICON_DATA_FLAGS.NIF_MESSAGE | NOTIFY_ICON_DATA_FLAGS.NIF_ICON | NOTIFY_ICON_DATA_FLAGS.NIF_TIP | NOTIFY_ICON_DATA_FLAGS.NIF_SHOWTIP,
            uCallbackMessage = IconMessage,
            hIcon = _picture,
            szTip = Tooltip,
        };
        data.Anonymous.uVersion = PInvoke.NOTIFYICON_VERSION_4;
        return PInvoke.Shell_NotifyIcon(message, data);
    }

    /// <summary>Loads the picture in the size the taskbar of the main screen uses.</summary>
    private unsafe void LoadPicture()
    {
        ReleasePicture();
        var dpi = PInvoke.GetDpiForWindow(_window);
        var width = PInvoke.GetSystemMetricsForDpi(SYSTEM_METRICS_INDEX.SM_CXSMICON, dpi);
        var height = PInvoke.GetSystemMetricsForDpi(SYSTEM_METRICS_INDEX.SM_CYSMICON, dpi);
        fixed (char* path = _iconPath)
        {
            _picture = new HICON(PInvoke.LoadImage(HINSTANCE.Null, path, GDI_IMAGE_TYPE.IMAGE_ICON, width, height, IMAGE_FLAGS.LR_LOADFROMFILE).Value);
        }
    }

    private void ReleasePicture()
    {
        if (!_picture.IsNull)
        {
            PInvoke.DestroyIcon(_picture);
            _picture = HICON.Null;
        }
    }

    private LRESULT WindowProcedure(HWND window, uint message, WPARAM wParam, LPARAM lParam)
    {
        if (message == IconMessage)
        {
            OnIconMessage((uint)(lParam.Value & 0xFFFF), (short)(wParam.Value & 0xFFFF), (short)((wParam.Value >> 16) & 0xFFFF));
            return new LRESULT(0);
        }

        if (message == _taskbarCreated && _wanted)
        {
            // Explorer has restarted and knows nothing about the icon, or has only now started after the sign-in.
            _shown = Add();
        }
        else if (message == PInvoke.WM_DPICHANGED && _shown)
        {
            LoadPicture();
            Notify(NOTIFY_ICON_MESSAGE.NIM_MODIFY);
        }

        return PInvoke.DefWindowProc(window, message, wParam, lParam);
    }

    private void OnIconMessage(uint notification, int x, int y)
    {
        switch (notification)
        {
            case PInvoke.NIN_SELECT or KeySelect:
                OpenRequested?.Invoke(this, EventArgs.Empty);
                break;
            case PInvoke.WM_CONTEXTMENU:
                ShowMenu(x, y);
                break;
        }
    }

    private unsafe void ShowMenu(int x, int y)
    {
        var menu = PInvoke.CreatePopupMenu();
        if (menu.IsNull)
        {
            return;
        }

        int chosen;
        try
        {
            fixed (char* open = "Open", quit = "Quit")
            {
                PInvoke.AppendMenu(menu, MENU_ITEM_FLAGS.MF_STRING, OpenCommand, open);
                PInvoke.AppendMenu(menu, MENU_ITEM_FLAGS.MF_STRING, QuitCommand, quit);
            }

            // Without the foreground the menu would stay open when the user clicks elsewhere; the empty message
            // afterwards makes a second right click work (documented for TrackPopupMenuEx).
            DarkMenus.Refresh();
            PInvoke.SetForegroundWindow(_window);
            var side = PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_MENUDROPALIGNMENT) != 0 ? TRACK_POPUP_MENU_FLAGS.TPM_RIGHTALIGN : TRACK_POPUP_MENU_FLAGS.TPM_LEFTALIGN;
            chosen = PInvoke.TrackPopupMenuEx(
                menu, (uint)(side | TRACK_POPUP_MENU_FLAGS.TPM_BOTTOMALIGN | TRACK_POPUP_MENU_FLAGS.TPM_RIGHTBUTTON | TRACK_POPUP_MENU_FLAGS.TPM_RETURNCMD | TRACK_POPUP_MENU_FLAGS.TPM_NONOTIFY), x, y, _window, null);
            PInvoke.PostMessage(_window, PInvoke.WM_NULL, default, default);
        }
        finally
        {
            PInvoke.DestroyMenu(menu);
        }

        switch (chosen)
        {
            case OpenCommand:
                OpenRequested?.Invoke(this, EventArgs.Empty);
                break;
            case QuitCommand:
                QuitRequested?.Invoke(this, EventArgs.Empty);
                break;
        }
    }

    /// <summary>
    /// Lets Windows draw the menu dark in dark mode. Microsoft does not document these two functions of uxtheme.dll; when
    /// one is missing the menu is light, and nothing else changes (tray-icon design D4).
    /// </summary>
    private static class DarkMenus
    {
        private const int AllowDark = 1;

        public static void Allow() => Try(() => _ = SetPreferredAppMode(AllowDark));

        /// <summary>Takes over a change between light and dark since the last menu.</summary>
        public static void Refresh() => Try(FlushMenuThemes);

        private static void Try(Action call)
        {
            try
            {
                call();
            }
            catch (Exception exception) when (exception is EntryPointNotFoundException or DllNotFoundException)
            {
                // A light menu.
            }
        }

        [DllImport("uxtheme.dll", EntryPoint = "#135", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern int SetPreferredAppMode(int mode);

        [DllImport("uxtheme.dll", EntryPoint = "#136", ExactSpelling = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        private static extern void FlushMenuThemes();
    }
}
