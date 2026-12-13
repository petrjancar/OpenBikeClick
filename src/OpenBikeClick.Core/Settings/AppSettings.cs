using OpenBikeClick.Core.Controllers;

namespace OpenBikeClick.Core.Settings;

/// <summary>The controller the app reconnects to on startup (FR-9).</summary>
public sealed record RememberedController(ulong Address, ControllerModel Model, ControllerSide Side, string Name)
{
    /// <summary>Only a right-hand Click V2 can be remembered (FR-7).</summary>
    public bool IsSupported => Model == ControllerModel.ClickV2 && Side == ControllerSide.Right;
}

/// <summary>
/// Everything the app keeps between runs (FR-25, winui-app design D6), with the update switches
/// (update-notice design D6).
/// </summary>
public sealed record AppSettings(RememberedController? Controller, bool RawDump, bool CheckForUpdates = true, bool IncludePrereleases = false)
{
    /// <summary>No controller, raw dump off, update checks on, pre-releases off.</summary>
    public static AppSettings Default { get; } = new(null, false);
}

/// <summary>Settings as read, with a warning when the file could not be used as it is.</summary>
public sealed record SettingsLoad(AppSettings Settings, string? Warning);

/// <summary>Reads and saves the settings; implemented by <see cref="JsonSettingsStore"/>.</summary>
public interface ISettingsStore
{
    /// <summary>Reads the settings, falling back to defaults; never throws for a missing or damaged file.</summary>
    SettingsLoad Load();

    /// <summary>Replaces the saved settings as a whole.</summary>
    void Save(AppSettings settings);
}
