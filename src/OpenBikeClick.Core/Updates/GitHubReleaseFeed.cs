using System.Globalization;
using System.Net.Http.Headers;

namespace OpenBikeClick.Core.Updates;

/// <summary>Where the published releases come from (update-notice design D2).</summary>
public interface IReleaseFeed
{
    /// <summary>The published releases, newest first; throws when they cannot be read.</summary>
    Task<IReadOnlyList<ReleaseInfo>> GetReleasesAsync(CancellationToken cancellationToken);
}

/// <summary>
/// The GitHub Releases API of this repository: one GET request carrying only a User-Agent with the app's
/// version and an Accept header (update-notice spec, "Minimal data sent").
/// </summary>
public sealed class GitHubReleaseFeed(HttpClient http, string version) : IReleaseFeed
{
    public static Uri ReleasesUri { get; } = new("https://api.github.com/repos/petrjancar/OpenBikeClick/releases?per_page=30");

    public async Task<IReadOnlyList<ReleaseInfo>> GetReleasesAsync(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, ReleasesUri);
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("OpenBikeClick", version));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        using var response = await http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                string.Create(CultureInfo.InvariantCulture, $"GitHub answered {(int)response.StatusCode} {response.ReasonPhrase}."),
                null,
                response.StatusCode);
        }

        return ReleaseList.Parse(await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false));
    }
}
