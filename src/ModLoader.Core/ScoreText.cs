namespace ModLoader.Core;

/// <summary>The message above the mod list. It has room for about 60 letters.</summary>
public static class ScoreText
{
    public static (string Text, Tone Tone) Describe(bool canBlock, bool areModsRunning, bool isRunModded, bool needsRestart)
    {
        bool isBlocked = areModsRunning || isRunModded;
        if (isBlocked && !canBlock)
        {
            return ("Scores can't be blocked. Avoid ranked runs with mods.", Tone.Error);
        }

        if (needsRestart)
        {
            string scores = isBlocked ? " Scores are off." : "";
            return ($"Restart the game to apply your changes.{scores}", Tone.Warning);
        }

        if (areModsRunning)
        {
            return ("Leaderboard scores are off while mods are running.", Tone.Faint);
        }

        return isRunModded ? ("No score for this run. It was played with mods.", Tone.Faint) : ("", Tone.Normal);
    }
}
