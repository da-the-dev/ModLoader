using System.Text.Json;

namespace ModLoader.Core;

/// <summary>Understands GitHub's answer about the latest release.</summary>
public static class ReleaseInfo
{
    /// <summary>Returns the version of the release if it is newer than the running one, or null.</summary>
    /// <param name="json">What GitHub answers to "releases/latest".</param>
    /// <param name="runningVersion">For example "1.4.0".</param>
    /// <exception cref="FormatException">The answer isn't what we expect from GitHub.</exception>
    public static string? FindNewerVersion(string json, string runningVersion)
    {
        string tag = ReadTag(json);

        // Tags look like "v1.4.0".
        if (!Version.TryParse(tag.TrimStart('v'), out Version? latest) || latest.Build < 0)
        {
            throw new FormatException($"The latest release is called '{tag}', which is not a version.");
        }

        return latest > Version.Parse(runningVersion) ? latest.ToString() : null;
    }

    private static string ReadTag(string json)
    {
        try
        {
            using JsonDocument answer = JsonDocument.Parse(json);
            return answer.RootElement.GetProperty("tag_name").GetString() ?? "";
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new FormatException("GitHub's answer has no release in it.", error);
        }
    }
}
