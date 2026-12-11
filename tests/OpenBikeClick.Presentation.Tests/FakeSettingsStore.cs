using OpenBikeClick.Core.Settings;

namespace OpenBikeClick.Presentation.Tests;

/// <summary>Keeps saved settings in memory.</summary>
internal sealed class FakeSettingsStore : ISettingsStore
{
    public List<AppSettings> Saved { get; } = [];

    public Exception? SaveFailure { get; set; }

    public SettingsLoad Load() => new(Saved.LastOrDefault() ?? AppSettings.Default, null);

    public void Save(AppSettings settings)
    {
        if (SaveFailure is { } failure)
        {
            throw failure;
        }

        Saved.Add(settings);
    }
}
