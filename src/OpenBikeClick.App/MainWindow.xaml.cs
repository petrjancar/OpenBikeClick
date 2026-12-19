using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics;
using Windows.Win32;
using Windows.Win32.Foundation;
using OpenBikeClick.Presentation;

namespace OpenBikeClick.App;

/// <summary>The window: a navigation pane with Status, Devices, Buttons and Settings (layout A, design D9; buttons-page D1).</summary>
public sealed partial class MainWindow : Window
{
    public const string StatusTag = "status";
    public const string DevicesTag = "devices";
    public const string ButtonsTag = "buttons";
    public const string SettingsTag = "settings";

    private readonly Dictionary<string, FrameworkElement> _pages = [];
    private bool _quitting;

    /// <summary>The icon of the window, the taskbar button and the notification area.</summary>
    public static string IconPath => Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");

    public MainWindow()
    {
        InitializeComponent();
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);

        // Windows draws the caption buttons (minimize, maximize, close). Make them as tall as the 48 px title bar,
        // and give them the theme the content uses, also after Windows switches mode while the app is open.
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
        if (Content is FrameworkElement root)
        {
            void MatchTheme() => AppWindow.TitleBar.PreferredTheme =
                root.ActualTheme == ElementTheme.Dark ? TitleBarTheme.Dark : TitleBarTheme.Light;
            MatchTheme();
            root.ActualThemeChanged += (_, _) => MatchTheme();
        }

        // The taskbar and Alt+Tab take the .ico; the title bar draws the SVG so it stays sharp at any scale.
        AppWindow.SetIcon(IconPath);
        TitleBarIcon.Source = new SvgImageSource(new Uri(Path.ChangeExtension(IconPath, ".svg")));

        // AppWindow sizes are physical pixels; the design sizes are effective pixels. The default is wide enough
        // for the two-column Status page, whose breakpoint (960) applies to the content, not the outer frame.
        var scale = PInvoke.GetDpiForWindow(new HWND(Win32Interop.GetWindowFromWindowId(AppWindow.Id))) / 96.0;
        AppWindow.Resize(new SizeInt32((int)(1100 * scale), (int)(720 * scale)));
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            // At 640 wide the cards stack; 720 high leaves the log a few rows below them.
            presenter.PreferredMinimumWidth = (int)(640 * scale);
            presenter.PreferredMinimumHeight = (int)(720 * scale);
        }
    }

    internal void Attach(AppServices services)
    {
        _pages[StatusTag] = new StatusPage(services.Status);
        _pages[DevicesTag] = new DevicesPage(services.Devices);
        _pages[ButtonsTag] = new ButtonsPage(services.Buttons);
        _pages[SettingsTag] = new SettingsPage(services.Settings);
        foreach (var page in _pages.Values)
        {
            page.Visibility = Visibility.Collapsed;
            Pages.Children.Add(page);
        }

        ShowPage(StatusTag);
        AttachUpdateNotice(services.UpdateNotice);

        // The rider may come back from Windows Settings, where "Start with Windows" can be turned off too.
        Activated += (_, e) =>
        {
            if (e.WindowActivationState != WindowActivationState.Deactivated)
            {
                services.Settings.Refresh();
            }
        };

        // The close button, Alt+F4 and the taskbar's Close window hide the window while the icon is shown (tray-icon D2).
        AppWindow.Closing += (_, e) =>
        {
            if (!_quitting && services.NotificationArea.ShouldHideOnClose())
            {
                e.Cancel = true;
                AppWindow.Hide();
            }
        };
    }

    /// <summary>Closes the window and so ends the app, also when closing it would only hide it.</summary>
    public void Quit()
    {
        _quitting = true;
        Close();
    }

    /// <summary>
    /// Shows the update notice when its view model opens (update-notice design D5). The InfoBar announces itself to
    /// screen readers when it opens and does not take focus; its close button closes the view model too.
    /// </summary>
    private void AttachUpdateNotice(UpdateNoticeViewModel notice)
    {
        ViewReleaseButton.Command = notice.ViewReleaseCommand;
        notice.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(UpdateNoticeViewModel.IsOpen))
            {
                UpdateBar.Message = notice.Message;
                UpdateBar.IsOpen = notice.IsOpen;
                DispatcherQueue.TryEnqueue(NameCloseButton);
            }
        };
        UpdateBar.Closed += (_, _) => notice.IsOpen = false;
        UpdateBar.Loaded += (_, _) => NameCloseButton();
    }

    /// <summary>The template's close button is named "Close" by default; say what it closes.</summary>
    private void NameCloseButton()
    {
        if (FindByName(UpdateBar, "CloseButton") is Button close && AutomationProperties.GetName(close) != "Close update notice")
        {
            AutomationProperties.SetName(close, "Close update notice");
        }
    }

    private static DependencyObject? FindByName(DependencyObject parent, string name)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is FrameworkElement element && element.Name == name)
            {
                return child;
            }

            if (FindByName(child, name) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Selects a page in the pane and shows it.</summary>
    public void ShowPage(string tag)
    {
        var item = Navigation.MenuItems.Concat(Navigation.FooterMenuItems).OfType<NavigationViewItem>().First(i => (string)i.Tag == tag);
        if (!ReferenceEquals(Navigation.SelectedItem, item))
        {
            Navigation.SelectedItem = item;
        }

        foreach (var (key, page) in _pages)
        {
            page.Visibility = key == tag ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    /// <summary>
    /// Shows the window again, also when it is hidden or minimized: after a second launch (FR-21) or a click on the
    /// notification area icon.
    /// </summary>
    public void BringToFront()
    {
        AppWindow.Show();
        if (AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter)
        {
            presenter.Restore();
        }

        Activate();
        PInvoke.SetForegroundWindow(new HWND(Win32Interop.GetWindowFromWindowId(AppWindow.Id)));
    }

    private void OnSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is NavigationViewItem { Tag: string tag })
        {
            ShowPage(tag);
        }
    }
}
