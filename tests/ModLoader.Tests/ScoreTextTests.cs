using ModLoader.Core;

namespace ModLoader.Tests;

public class ScoreTextTests
{
    [Theory]
    [InlineData(true, false, false, false, "")]
    [InlineData(true, true, true, false, "Leaderboard scores are off while mods are running.")]
    [InlineData(true, false, true, false, "No score for this run. It was played with mods.")]
    [InlineData(true, false, false, true, "Restart the game to apply your changes.")]
    [InlineData(true, true, false, true, "Restart the game to apply your changes. Scores are off.")]
    [InlineData(false, true, false, true, "Scores can't be blocked. Avoid ranked runs with mods.")]
    [InlineData(false, false, false, false, "")]
    public void The_message_fits_the_situation(
        bool canBlock, bool areModsRunning, bool isRunModded, bool needsRestart, string expected)
    {
        string text = ScoreText.Describe(canBlock, areModsRunning, isRunModded, needsRestart).Text;

        Assert.Equal(expected, text);
        Assert.True(text.Length <= 60);
    }
}
