namespace ModLoader.Core;

public enum ModStatus
{
    Running,
    Off,
    FailedToLoad,
    Conflict,
}

/// <summary>How a message should stand out.</summary>
public enum Tone
{
    Normal,
    Faint,
    Good,
    Warning,
    Error,
}

/// <summary>What the mod list knows about one mod.</summary>
/// <param name="CanSwitchNextLaunch">False for plugins and mods in subfolders.</param>
/// <param name="CanSwitchLive">True if the mod can switch while the game runs.</param>
/// <param name="IsPending">The player changed the switch, and the game hasn't restarted since.</param>
/// <param name="LiveError">What the mod's own code reported when it was switched live, or null.</param>
/// <param name="RenameError">Why the mod's file couldn't be renamed at this launch, or null.</param>
public sealed record ModState(
    ModStatus Status,
    bool CanSwitchNextLaunch,
    bool CanSwitchLive,
    bool IsPending,
    string? LiveError,
    string? RenameError);

/// <summary>The one line under each mod's name. When several things are true, the most urgent one is shown.</summary>
public static class ModStatusText
{
    public static (string Text, Tone Tone) Describe(ModState mod)
    {
        ArgumentNullException.ThrowIfNull(mod);
        if (mod.LiveError != null)
        {
            return ($"The mod reported an error: {mod.LiveError}", Tone.Error);
        }

        // Before the pending check, because the player has to fix these before a restart can help.
        if (mod.Status == ModStatus.Conflict)
        {
            return ("Both .dll and .dll.disabled exist. Remove one.", Tone.Error);
        }

        if (mod.RenameError != null)
        {
            return ($"Could not rename the file: {mod.RenameError}", Tone.Error);
        }

        if (mod.IsPending)
        {
            return ("Needs restart", Tone.Warning);
        }

        return mod.Status switch
        {
            ModStatus.Off => ("Off", Tone.Faint),
            ModStatus.FailedToLoad => ("Failed to load. See the log.", Tone.Error),
            _ => (DescribeRunning(mod), Tone.Good),
        };
    }

    private static string DescribeRunning(ModState mod)
    {
        if (!mod.CanSwitchNextLaunch)
        {
            return "Running. Can't be turned off here.";
        }

        return mod.CanSwitchLive ? "Running, can be switched live" : "Running";
    }
}
