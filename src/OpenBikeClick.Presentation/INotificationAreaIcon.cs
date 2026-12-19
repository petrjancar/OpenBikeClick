namespace OpenBikeClick.Presentation;

/// <summary>The app's icon in the Windows notification area, next to the clock. Used on the UI thread only.</summary>
public interface INotificationAreaIcon
{
    /// <summary>The user clicked the icon, or chose Open in its menu.</summary>
    event EventHandler? OpenRequested;

    /// <summary>The user chose Quit in the icon's menu.</summary>
    event EventHandler? QuitRequested;

    /// <summary>
    /// Shows the icon, or makes sure that it is still there.
    /// </summary>
    /// <returns>False when Windows does not show it.</returns>
    bool Show();

    /// <summary>Removes the icon; does nothing when there is none.</summary>
    void Hide();
}
