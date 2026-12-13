using System.Text.Json;
using OpenBikeClick.Core.Updates;

namespace OpenBikeClick.Core.Tests.Updates;

public sealed class UpdateCheckTests
{
    private static readonly SemanticVersion Current = SemanticVersion.Parse("0.4.1");

    private static ReleaseInfo Release(string tag, bool prerelease = false, bool draft = false) =>
        new(tag, prerelease, draft, new Uri($"https://github.com/petrjancar/OpenBikeClick/releases/tag/{tag}"));

    [Fact]
    public void Finds_the_highest_newer_release()
    {
        var update = UpdateCheck.FindNewer([Release("v0.4.0"), Release("v0.5.0"), Release("v0.4.2")], Current, includePrereleases: false);

        Assert.NotNull(update);
        Assert.Equal("0.5.0", update.Version.ToString());
        Assert.False(update.IsPrerelease);
        Assert.Equal("https://github.com/petrjancar/OpenBikeClick/releases/tag/v0.5.0", update.PageUrl.AbsoluteUri);
    }

    [Fact]
    public void Nothing_when_up_to_date()
    {
        Assert.Null(UpdateCheck.FindNewer([Release("v0.4.0"), Release("v0.4.1")], Current, includePrereleases: true));
    }

    [Fact]
    public void Drafts_never_count()
    {
        Assert.Null(UpdateCheck.FindNewer([Release("v0.5.0", draft: true)], Current, includePrereleases: true));
    }

    [Fact]
    public void Pre_releases_only_with_the_switch()
    {
        ReleaseInfo[] releases = [Release("v0.5.0-beta.1", prerelease: true)];

        Assert.Null(UpdateCheck.FindNewer(releases, Current, includePrereleases: false));
        var update = UpdateCheck.FindNewer(releases, Current, includePrereleases: true);
        Assert.NotNull(update);
        Assert.Equal("0.5.0-beta.1", update.Version.ToString());
        Assert.True(update.IsPrerelease);
    }

    [Fact]
    public void Invalid_tags_are_ignored()
    {
        Assert.Null(UpdateCheck.FindNewer([Release("nightly"), Release("v1.0"), Release("1.0.0.0")], Current, includePrereleases: true));
    }

    [Fact]
    public void Final_release_is_newer_than_its_pre_release()
    {
        var update = UpdateCheck.FindNewer([Release("v0.5.0"), Release("v0.5.0-beta.2", prerelease: true)], SemanticVersion.Parse("0.5.0-beta.2"), includePrereleases: false);

        Assert.Equal("0.5.0", update?.Version.ToString());
    }

    [Fact]
    public void Next_pre_release_for_a_pre_release()
    {
        var update = UpdateCheck.FindNewer([Release("v0.5.0-beta.2", prerelease: true), Release("v0.4.1")], SemanticVersion.Parse("0.5.0-beta.1"), includePrereleases: true);

        Assert.Equal("0.5.0-beta.2", update?.Version.ToString());
    }

    [Fact]
    public void Released_version_is_newer_than_a_stale_development_build()
    {
        var update = UpdateCheck.FindNewer([Release("v0.4.1")], SemanticVersion.Parse("0.4.1-dev"), includePrereleases: false);

        Assert.Equal("0.4.1", update?.Version.ToString());
    }

    [Fact]
    public void Parses_the_releases_api_answer()
    {
        const string json = """
            [
              { "tag_name": "v0.5.0", "html_url": "https://github.com/petrjancar/OpenBikeClick/releases/tag/v0.5.0", "prerelease": false, "draft": false, "body": "notes" },
              { "tag_name": "v0.5.0-beta.1", "html_url": "https://github.com/petrjancar/OpenBikeClick/releases/tag/v0.5.0-beta.1", "prerelease": true, "draft": false },
              { "tag_name": "v0.6.0", "html_url": "https://github.com/petrjancar/OpenBikeClick/releases/tag/untagged-1", "draft": true },
              { "tag_name": 5, "html_url": "https://example.com/" },
              { "html_url": "https://github.com/petrjancar/OpenBikeClick/releases/tag/v1.0.0" },
              { "tag_name": "v1.0.0" },
              { "tag_name": "v1.0.0", "html_url": "http://github.com/petrjancar/OpenBikeClick/releases/tag/v1.0.0" },
              { "tag_name": "v1.0.0", "html_url": "not a url" },
              "text",
              { "tag_name": "v0.4.0", "html_url": "https://github.com/petrjancar/OpenBikeClick/releases/tag/v0.4.0", "prerelease": "yes" }
            ]
            """;

        var releases = ReleaseList.Parse(json);

        Assert.Equal(
            [
                Release("v0.5.0"),
                Release("v0.5.0-beta.1", prerelease: true),
                new ReleaseInfo("v0.6.0", false, true, new Uri("https://github.com/petrjancar/OpenBikeClick/releases/tag/untagged-1")),
                Release("v0.4.0"),
            ],
            releases);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("\"text\"")]
    [InlineData("")]
    [InlineData("[")]
    public void Rejects_an_answer_that_is_not_a_list(string json)
    {
        Assert.ThrowsAny<JsonException>(() => ReleaseList.Parse(json));
    }
}
