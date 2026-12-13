using System.Net;
using System.Text;
using OpenBikeClick.Core.Updates;

namespace OpenBikeClick.Core.Tests.Updates;

public sealed class GitHubReleaseFeedTests
{
    private const string Answer = """
        [{ "tag_name": "v0.5.0", "html_url": "https://github.com/petrjancar/OpenBikeClick/releases/tag/v0.5.0", "prerelease": false, "draft": false }]
        """;

    [Fact]
    public async Task Sends_one_get_with_only_the_user_agent_and_accept_headers()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, Answer);
        using var http = new HttpClient(handler);

        var releases = await new GitHubReleaseFeed(http, "0.4.1-dev").GetReleasesAsync(TestContext.Current.CancellationToken);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://api.github.com/repos/petrjancar/OpenBikeClick/releases?per_page=30", request.RequestUri!.AbsoluteUri);
        Assert.Null(request.Content);
        Assert.Equal(["Accept", "User-Agent"], request.Headers.Select(h => h.Key).Order());
        Assert.Equal("OpenBikeClick/0.4.1-dev", request.Headers.UserAgent.ToString());
        Assert.Equal("application/vnd.github+json", request.Headers.Accept.ToString());
        Assert.Equal("v0.5.0", Assert.Single(releases).Tag);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task Failed_answer_throws_with_the_status(HttpStatusCode status)
    {
        using var http = new HttpClient(new RecordingHandler(status, "{}"));

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => new GitHubReleaseFeed(http, "0.4.1").GetReleasesAsync(TestContext.Current.CancellationToken));

        Assert.Equal(status, error.StatusCode);
        Assert.Contains(((int)status).ToString(System.Globalization.CultureInfo.InvariantCulture), error.Message, StringComparison.Ordinal);
    }

    private sealed class RecordingHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json"), ReasonPhrase = status.ToString() });
        }
    }
}
