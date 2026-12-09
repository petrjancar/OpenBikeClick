namespace OpenBikeClick.Core.Controllers;

/// <summary>Writes raw dump lines to one or more writers while the raw dump setting is on.</summary>
public sealed class RawDumpLogger(bool enabled, params TextWriter[] writers)
{
    private readonly Lock _gate = new();

    public bool Enabled { get; } = enabled;

    public void Log(RawTrafficRecord record)
    {
        if (!Enabled)
        {
            return;
        }

        var line = RawDumpFormat.Format(record);
        lock (_gate)
        {
            foreach (var writer in writers)
            {
                writer.WriteLine(line);
            }
        }
    }

    /// <summary>Writes a <c>#</c> comment line, for example a capture header.</summary>
    public void Comment(string text)
    {
        if (!Enabled)
        {
            return;
        }

        lock (_gate)
        {
            foreach (var writer in writers)
            {
                writer.WriteLine($"# {text}");
            }
        }
    }
}
