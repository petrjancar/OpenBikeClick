using System.Text.Json;
using System.Text.Json.Serialization;
using OpenBikeClick.Core.Controllers;

namespace OpenBikeClick.Core.Settings;

/// <summary>
/// Settings as JSON in <c>settings.json</c> (FR-25, winui-app design D6). A save writes a temporary file
/// and moves it over the old one, so an interrupted save leaves the previous file whole.
/// </summary>
public sealed class JsonSettingsStore(string folder) : ISettingsStore
{
    public const string FileName = "settings.json";

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary><c>%LocalAppData%\OpenBikeClick</c>, the folder for settings and logs.</summary>
    public static string DefaultFolder { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpenBikeClick");

    public string FilePath { get; } = Path.Combine(folder, FileName);

    private const int ReplaceAttempts = 10;
    private static readonly TimeSpan ReplaceRetryDelay = TimeSpan.FromMilliseconds(100);

    private string TempPath => FilePath + ".tmp";

    public SettingsLoad Load()
    {
        string text;
        try
        {
            if (!File.Exists(FilePath))
            {
                return new SettingsLoad(AppSettings.Default, null);
            }

            text = File.ReadAllText(FilePath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Damaged(exception.Message);
        }

        SettingsFile? file;
        try
        {
            file = JsonSerializer.Deserialize<SettingsFile>(text, Json);
        }
        catch (JsonException exception)
        {
            return Damaged(exception.Message);
        }

        if (file is null)
        {
            return Damaged("the file is empty");
        }

        var settings = new AppSettings(null, file.RawDump, file.CheckForUpdates, file.IncludePrereleases, file.KeepRunningWhenClosed);
        if (file.Controller is null)
        {
            return new SettingsLoad(settings, null);
        }

        if (!BluetoothAddress.TryParse(file.Controller.Address, out var address))
        {
            return new SettingsLoad(settings, $"The settings name a controller with an invalid address \"{file.Controller.Address}\"; no controller is remembered.");
        }

        var controller = new RememberedController(address, file.Controller.Model, file.Controller.Side, file.Controller.Name ?? "", file.Controller.ConnectOnStartup);
        if (!controller.IsSupported)
        {
            return new SettingsLoad(settings, $"The settings name a controller that is not a right-hand Click V2 ({file.Controller.Model} {file.Controller.Side}); no controller is remembered.");
        }

        return new SettingsLoad(settings with { Controller = controller }, null);
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);

        var file = new SettingsFile
        {
            Controller = settings.Controller is { } c
                ? new ControllerEntry { Address = BluetoothAddress.Format(c.Address), Model = c.Model, Side = c.Side, Name = c.Name, ConnectOnStartup = c.ConnectOnStartup }
                : null,
            RawDump = settings.RawDump,
            CheckForUpdates = settings.CheckForUpdates,
            IncludePrereleases = settings.IncludePrereleases,
            KeepRunningWhenClosed = settings.KeepRunningWhenClosed,
        };

        using (var stream = new FileStream(TempPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            JsonSerializer.Serialize(stream, file, Json);
            stream.Flush(flushToDisk: true);
        }

        ReplaceFile();
    }

    /// <summary>
    /// Moves the written temp file over settings.json. Windows refuses the replace while another process, such as a
    /// virus scanner, still has the file open, so it is retried for about a second before the error is passed on.
    /// </summary>
    private void ReplaceFile()
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                File.Move(TempPath, FilePath, overwrite: true);
                return;
            }
            catch (Exception exception) when (attempt < ReplaceAttempts && exception is IOException or UnauthorizedAccessException)
            {
                Thread.Sleep(ReplaceRetryDelay);
            }
        }
    }

    private SettingsLoad Damaged(string reason) =>
        new(AppSettings.Default, $"The settings file {FilePath} could not be read ({reason}); starting with defaults.");

    private sealed class SettingsFile
    {
        public ControllerEntry? Controller { get; set; }

        public bool RawDump { get; set; }

        /// <summary>True when the file does not mention it, as in files of older versions.</summary>
        public bool CheckForUpdates { get; set; } = true;

        public bool IncludePrereleases { get; set; }

        /// <summary>False when the file does not mention it, as in files of older versions (tray-icon design D1).</summary>
        public bool KeepRunningWhenClosed { get; set; }
    }

    private sealed class ControllerEntry
    {
        public string? Address { get; set; }

        public ControllerModel Model { get; set; }

        public ControllerSide Side { get; set; }

        public string? Name { get; set; }

        /// <summary>True when the file does not mention it, as in files of older versions (manual-connect design D1).</summary>
        public bool ConnectOnStartup { get; set; } = true;
    }
}
