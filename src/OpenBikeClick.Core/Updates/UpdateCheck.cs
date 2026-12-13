using System.Text.Json;

namespace OpenBikeClick.Core.Updates;

/// <summary>A release as listed by the GitHub Releases API.</summary>
public sealed record ReleaseInfo(string Tag, bool IsPrerelease, bool IsDraft, Uri PageUrl);

/// <summary>A release worth announcing (update-notice spec).</summary>
public sealed record AvailableUpdate(SemanticVersion Version, bool IsPrerelease, Uri PageUrl);

/// <summary>Reads the answer of <c>GET /repos/{owner}/{repo}/releases</c> (update-notice design D1).</summary>
public static class ReleaseList
{
    /// <summary>
    /// The releases in the JSON array. Entries without a string tag or an https page URL are skipped.
    /// Throws <see cref="JsonException"/> when the text is not a JSON array.
    /// </summary>
    public static IReadOnlyList<ReleaseInfo> Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("Expected a JSON array of releases.");
        }

        var releases = new List<ReleaseInfo>();
        foreach (var item in document.RootElement.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.Object
                && String(item, "tag_name") is { } tag
                && Uri.TryCreate(String(item, "html_url"), UriKind.Absolute, out var page)
                && page.Scheme == Uri.UriSchemeHttps)
            {
                releases.Add(new ReleaseInfo(tag, IsTrue(item, "prerelease"), IsTrue(item, "draft"), page));
            }
        }

        return releases;
    }

    private static string? String(JsonElement item, string name) =>
        item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static bool IsTrue(JsonElement item, string name) =>
        item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;
}

/// <summary>Decides which release to announce (update-notice spec, design D1).</summary>
public static class UpdateCheck
{
    /// <summary>
    /// The highest eligible release newer than <paramref name="current"/>, or null. Drafts never count,
    /// pre-releases only when <paramref name="includePrereleases"/> is set, and tags that are not a
    /// Semantic Version are ignored.
    /// </summary>
    public static AvailableUpdate? FindNewer(IEnumerable<ReleaseInfo> releases, SemanticVersion current, bool includePrereleases)
    {
        ArgumentNullException.ThrowIfNull(releases);
        ArgumentNullException.ThrowIfNull(current);
        AvailableUpdate? best = null;
        foreach (var release in releases)
        {
            if (release.IsDraft || (release.IsPrerelease && !includePrereleases) || !SemanticVersion.TryParse(release.Tag, out var version))
            {
                continue;
            }

            if (version > current && (best is null || version > best.Version))
            {
                best = new AvailableUpdate(version, release.IsPrerelease, release.PageUrl);
            }
        }

        return best;
    }
}
