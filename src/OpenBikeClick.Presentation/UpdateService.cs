using Microsoft.Extensions.Logging;
using OpenBikeClick.Core.Updates;

namespace OpenBikeClick.Presentation;

/// <summary>
/// The update check at startup (update-notice spec, design D3): reads the switches once, asks the release
/// feed, and shows the notice for a newer release. Nothing about the check reaches the screen except the
/// notice; the outcome and every failure go to the log file.
/// </summary>
public sealed class UpdateService(SettingsService settings, IReleaseFeed feed, UpdateNoticeViewModel notice, IUiDispatcher dispatcher, ILogger logger)
{
    public const string PretendVersionOption = "--pretend-version";

    /// <summary>
    /// The version to compare with: the one after <c>--pretend-version</c> when it is valid (design D7),
    /// otherwise the running one; null, with a log entry, when the running version cannot be read.
    /// </summary>
    public static SemanticVersion? VersionToCompare(string running, IReadOnlyList<string> args, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(logger);
        var index = args.ToList().IndexOf(PretendVersionOption);
        if (index >= 0)
        {
            var value = index + 1 < args.Count ? args[index + 1] : null;
            if (SemanticVersion.TryParse(value, out var pretend))
            {
                return pretend;
            }

            logger.LogWarning("{Option} ignored: '{Value}' is not a Semantic Version.", PretendVersionOption, value);
        }

        if (SemanticVersion.TryParse(running, out var version))
        {
            return version;
        }

        logger.LogWarning("Update check skipped: the app's version '{Version}' is not a Semantic Version.", running);
        return null;
    }

    /// <summary>Runs the check; never throws, except when <paramref name="cancellationToken"/> is cancelled.</summary>
    public async Task CheckAsync(SemanticVersion current, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(current);
        var switches = settings.Current;
        if (!switches.CheckForUpdates)
        {
            logger.LogInformation("Update check skipped (turned off).");
            return;
        }

        try
        {
            var releases = await feed.GetReleasesAsync(cancellationToken).ConfigureAwait(false);
            var update = UpdateCheck.FindNewer(releases, current, switches.IncludePrereleases);
            if (update is null)
            {
                logger.LogInformation(
                    "Update check: {Version} is up to date ({Count} releases, pre-releases {Prereleases}).",
                    current,
                    releases.Count,
                    switches.IncludePrereleases ? "included" : "ignored");
                return;
            }

            logger.LogInformation("Update check: {Version}{Kind} is available.", update.Version, update.IsPrerelease ? " (pre-release)" : "");
            dispatcher.Post(() => notice.Show(update));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning("Update check failed: {Type}: {Message}", exception.GetType().Name, exception.Message);
        }
    }
}
