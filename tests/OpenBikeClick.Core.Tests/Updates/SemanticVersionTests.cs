using OpenBikeClick.Core.Updates;

namespace OpenBikeClick.Core.Tests.Updates;

public sealed class SemanticVersionTests
{
    [Theory]
    [InlineData("1.2.3", "1.2.3")]
    [InlineData("v1.2.3", "1.2.3")]
    [InlineData("V0.10.0", "0.10.0")]
    [InlineData("0.5.0-beta.1", "0.5.0-beta.1")]
    [InlineData("v0.4.1-dev.57", "0.4.1-dev.57")]
    [InlineData("1.2.3+abc.5", "1.2.3")]
    [InlineData("1.2.3-dev+0123abc", "1.2.3-dev")]
    [InlineData(" 1.2.3 ", "1.2.3")]
    public void Parses_and_drops_build_metadata(string text, string shown)
    {
        Assert.True(SemanticVersion.TryParse(text, out var version));
        Assert.Equal(shown, version!.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1.2")]
    [InlineData("1.2.3.4")]
    [InlineData("01.2.3")]
    [InlineData("1.2.x")]
    [InlineData("1.2.3-")]
    [InlineData("1.2.3-beta..1")]
    [InlineData("1.2.3-beta.01")]
    [InlineData("1.2.3-beta_1")]
    [InlineData("1.2.3+")]
    [InlineData("vv1.2.3")]
    [InlineData("1.2.99999999999")]
    [InlineData("release")]
    public void Rejects_what_is_not_a_semantic_version(string? text)
    {
        Assert.False(SemanticVersion.TryParse(text, out var version));
        Assert.Null(version);
    }

    [Theory]
    [InlineData("0.9.0", "0.10.0")]
    [InlineData("1.9.9", "2.0.0")]
    [InlineData("1.2.3", "1.2.4")]
    [InlineData("1.2.3-dev", "1.2.3")]
    [InlineData("0.5.0-beta.2", "0.5.0")]
    [InlineData("0.5.0-beta.1", "0.5.0-beta.2")]
    [InlineData("0.5.0-beta.2", "0.5.0-beta.10")]
    [InlineData("1.0.0-alpha", "1.0.0-alpha.1")]
    [InlineData("1.0.0-alpha.1", "1.0.0-alpha.beta")]
    [InlineData("1.0.0-alpha.beta", "1.0.0-beta")]
    [InlineData("1.0.0-beta.11", "1.0.0-rc.1")]
    [InlineData("0.4.1-dev", "0.4.1-dev.57")]
    [InlineData("0.4.1", "0.5.0-beta.1")]
    public void Orders_by_precedence(string lower, string higher)
    {
        var a = SemanticVersion.Parse(lower);
        var b = SemanticVersion.Parse(higher);

        Assert.True(a < b);
        Assert.True(b > a);
        Assert.True(a.CompareTo(b) < 0);
        Assert.True(b.CompareTo(a) > 0);
    }

    [Fact]
    public void Build_metadata_does_not_change_the_order()
    {
        Assert.Equal(0, SemanticVersion.Parse("1.2.3+a").CompareTo(SemanticVersion.Parse("1.2.3+b")));
        Assert.Equal(SemanticVersion.Parse("1.2.3+a"), SemanticVersion.Parse("v1.2.3"));
    }

    [Fact]
    public void Knows_a_pre_release()
    {
        Assert.True(SemanticVersion.Parse("0.5.0-beta.1").IsPrerelease);
        Assert.False(SemanticVersion.Parse("0.5.0").IsPrerelease);
    }

    [Fact]
    public void Parse_throws_for_invalid_text()
    {
        Assert.Throws<FormatException>(() => SemanticVersion.Parse("1.2"));
    }

    [Fact]
    public void Compares_with_null_as_lowest()
    {
        Assert.True(SemanticVersion.Parse("0.0.0").CompareTo(null) > 0);
    }
}
