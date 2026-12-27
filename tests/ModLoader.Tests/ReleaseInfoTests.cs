using ModLoader.Core;

namespace ModLoader.Tests;

public class ReleaseInfoTests
{
    [Theory]
    [InlineData("v1.4.1", "1.4.1")]
    [InlineData("v1.10.0", "1.10.0")]
    [InlineData("v1.4.0", null)]
    [InlineData("v1.3.9", null)]
    public void Only_a_newer_version_is_reported(string tag, string? expected)
    {
        Assert.Equal(expected, ReleaseInfo.FindNewerVersion($$"""{"tag_name": "{{tag}}", "id": 1}""", "1.4.0"));
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("""{"message": "API rate limit exceeded"}""")]
    [InlineData("""{"tag_name": 5}""")]
    [InlineData("""{"tag_name": "nightly"}""")]
    [InlineData("""{"tag_name": "v2.0"}""")]
    public void An_unexpected_answer_is_an_error(string json)
    {
        Assert.Throws<FormatException>(() => ReleaseInfo.FindNewerVersion(json, "1.4.0"));
    }
}
