namespace ModLoader.Core;

public enum ModStatus
{
    Running,
    Off,
    FailedToLoad,
    Conflict,
    Unreadable,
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
/// <param name="IsLocked">The mod says it can't be switched live right now.</param>
/// <param name="LockReason">Why it is locked, in the mod's own words, or null.</param>
/// <param name="InactiveReason">Why the mod loaded but keeps itself off, in its own words, or null.</param>
/// <param name="LiveError">What the mod's own code reported when it was switched live, or null.</param>
/// <param name="NewerVersion">A newer version the player could install, or null. Only known for ModLoader itself.</param>
/// <param name="RenameError">Why the mod's file couldn't be renamed at this launch, or null.</param>
public sealed record ModState(
    ModStatus Status,
    bool CanSwitchNextLaunch,
    bool CanSwitchLive,
    bool IsPending,
    bool IsLocked,
    string? LockReason,
    string? InactiveReason,
    string? LiveError,
    string? RenameError,
    string? NewerVersion = null);

/// <summary>The status under each mod's name. When several things are true, the most urgent one is shown.</summary>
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

        if (mod.InactiveReason != null)
        {
            return ($"Not active. {mod.InactiveReason}", Tone.Warning);
        }

        if (mod.IsLocked)
        {
            return ($"Running. Can't be switched now. {mod.LockReason}".TrimEnd(), Tone.Good);
        }

        return mod.Status switch
        {
            ModStatus.Off => ("Off", Tone.Faint),
            ModStatus.Unreadable => ("The file can't be read. It may be damaged.", Tone.Error),
            ModStatus.FailedToLoad => ("Failed to load. See the log.", Tone.Error),
            _ => (DescribeRunning(mod), Tone.Good),
        };
    }

    private static string DescribeRunning(ModState mod)
    {
        if (mod.NewerVersion != null)
        {
            return $"Running. Version {mod.NewerVersion} is out. Get it from the page you downloaded ModLoader from.";
        }

        if (!mod.CanSwitchNextLaunch)
        {
            return "Running. Can't be turned off here.";
        }

        return mod.CanSwitchLive ? "Running, can be switched live" : "Running";
    }
}
