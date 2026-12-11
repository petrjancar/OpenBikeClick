using System.Diagnostics;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace OpenBikeClick.App;

/// <summary>
/// Starts one instance only (FR-21, design D9): a second launch hands its activation to the first, brings the
/// first window to the front and exits.
/// </summary>
public static class Program
{
    public const string InstanceKey = "OpenBikeClick";

    /// <summary>
    /// A named mutex that exists while the app runs, so that the installer and the uninstaller can ask the user to
    /// close it. installer/OpenBikeClick.iss uses the same name (AppMutex).
    /// </summary>
    public const string RunningMutexName = "OpenBikeClick.Running";

    [STAThread]
    public static int Main()
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();
        var instance = AppInstance.FindOrRegisterForKey(InstanceKey);
        if (!instance.IsCurrent)
        {
            RedirectToFirst(instance);
            return 0;
        }

        using var running = new Mutex(initiallyOwned: false, RunningMutexName);
        Application.Start(_ignored =>
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            _ = new App(instance);
        });
        return 0;
    }

    private static void RedirectToFirst(AppInstance first)
    {
        var activation = AppInstance.GetCurrent().GetActivatedEventArgs();
        Task.Run(() => first.RedirectActivationToAsync(activation).AsTask()).Wait(TimeSpan.FromSeconds(5));

        try
        {
            using var process = Process.GetProcessById((int)first.ProcessId);
            if (process.MainWindowHandle != 0)
            {
                // A just-started process may give the foreground away; the first instance also activates itself.
                PInvoke.SetForegroundWindow(new HWND(process.MainWindowHandle));
            }
        }
        catch (ArgumentException)
        {
            // The first instance has just exited.
        }
    }
}
