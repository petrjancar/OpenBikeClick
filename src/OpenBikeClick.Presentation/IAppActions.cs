namespace OpenBikeClick.Presentation;

/// <summary>What view models ask the app shell to do: navigation and opening things in Windows.</summary>
public interface IAppActions
{
    /// <summary>Opens the Bluetooth page of Windows Settings.</summary>
    void OpenBluetoothSettings();

    /// <summary>Shows the Devices page.</summary>
    void ShowDevices();

    /// <summary>Opens a folder in File Explorer.</summary>
    void OpenFolder(string path);

    /// <summary>Opens a web page in the default browser.</summary>
    void OpenWebPage(Uri address);

    /// <summary>Shows the window when it is hidden or minimized, and brings it to the front.</summary>
    void ShowWindow();

    /// <summary>Ends the app, also when closing the window would only hide it.</summary>
    void Quit();
}
