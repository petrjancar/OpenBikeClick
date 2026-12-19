using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;
using OpenBikeClick.Presentation;
using Windows.Win32;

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

    /// <summary>True when Windows started the app at sign-in, not the user.</summary>
    public static bool StartedByWindows { get; } = StartupSwitch.IsStartedByWindows(Environment.GetCommandLineArgs().Skip(1));

    [STAThread]
    public static int Main()
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();
        var instance = AppInstance.FindOrRegisterForKey(InstanceKey);
        if (!instance.IsCurrent)
        {
            // The user did not ask for the window when Windows starts the app a second time.
            if (!StartedByWindows)
            {
                RedirectToFirst(instance);
            }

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
        // A just-started process may take the foreground. It passes this right on, because only the first instance can
        // show its window, which may be hidden (tray-icon design D5).
        PInvoke.AllowSetForegroundWindow(first.ProcessId);
        var activation = AppInstance.GetCurrent().GetActivatedEventArgs();
        Task.Run(() => first.RedirectActivationToAsync(activation).AsTask()).Wait(TimeSpan.FromSeconds(5));
    }
}
