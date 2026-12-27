using ModLoader.Core;

namespace ModLoader.Tests;

public class ModStatusTextTests
{
    private static readonly ModState Running = new(
        ModStatus.Running,
        CanSwitchNextLaunch: true,
        CanSwitchLive: false,
        IsPending: false,
        IsLocked: false,
        LockReason: null,
        InactiveReason: null,
        LiveError: null,
        RenameError: null);

    [Theory]
    [InlineData(ModStatus.Running, "Running", Tone.Good)]
    [InlineData(ModStatus.Off, "Off", Tone.Faint)]
    [InlineData(ModStatus.FailedToLoad, "Failed to load. See the log.", Tone.Error)]
    [InlineData(ModStatus.Unreadable, "The file can't be read. It may be damaged.", Tone.Error)]
    [InlineData(ModStatus.Conflict, "Both .dll and .dll.disabled exist. Remove one.", Tone.Error)]
    public void Each_status_has_its_own_text(ModStatus status, string text, Tone tone)
    {
        Assert.Equal((text, tone), ModStatusText.Describe(Running with { Status = status }));
    }

    [Fact]
    public void A_running_mod_says_how_it_can_be_switched()
    {
        Assert.Equal("Running, can be switched live", TextOf(Running with { CanSwitchLive = true }));
        Assert.Equal("Running. Can't be turned off here.", TextOf(Running with { CanSwitchNextLaunch = false }));
    }

    [Fact]
    public void A_locked_mod_gives_its_reason_if_it_has_one()
    {
        ModState locked = Running with { CanSwitchLive = true, IsLocked = true };

        Assert.Equal("Running. Can't be switched now.", TextOf(locked));
        Assert.Equal(
            "Running. Can't be switched now. A shell is in flight.",
            TextOf(locked with { LockReason = "A shell is in flight." }));
    }

    [Fact]
    public void A_mod_that_keeps_itself_off_says_why()
    {
        ModState mod = Running with { IsLocked = true, InactiveReason = "Another mod does the same." };

        Assert.Equal(("Not active. Another mod does the same.", Tone.Warning), ModStatusText.Describe(mod));
    }

    [Fact]
    public void A_newer_version_is_mentioned()
    {
        Assert.StartsWith("Running. Version 9.0.0 is out.", TextOf(Running with { NewerVersion = "9.0.0" }));
    }

    [Fact]
    public void A_pending_change_hides_the_running_state()
    {
        Assert.Equal(("Needs restart", Tone.Warning), ModStatusText.Describe(Running with { IsPending = true }));
    }

    [Fact]
    public void Problems_a_restart_cannot_fix_come_before_a_pending_change()
    {
        ModState pending = Running with { IsPending = true };

        Assert.StartsWith("Both", TextOf(pending with { Status = ModStatus.Conflict }));
        Assert.Equal("Could not rename the file: locked", TextOf(pending with { RenameError = "locked" }));
    }

    [Fact]
    public void An_error_from_the_mod_itself_comes_first()
    {
        ModState mod = Running with { LiveError = "boom", RenameError = "locked", Status = ModStatus.Conflict };

        Assert.Equal("The mod reported an error: boom", TextOf(mod));
    }

    private static string TextOf(ModState mod) => ModStatusText.Describe(mod).Text;
}
