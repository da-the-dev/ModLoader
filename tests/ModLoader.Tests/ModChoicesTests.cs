using ModLoader.Core;

namespace ModLoader.Tests;

public class ModChoicesTests
{
    private static readonly ModFile On = new("On.dll", ModFileState.Enabled);
    private static readonly ModFile Off = new("Off.dll", ModFileState.Disabled);
    private static readonly ModFile Both = new("Both.dll", ModFileState.Conflict);

    [Fact]
    public void Without_a_choice_a_mod_is_wanted_as_it_is_on_disk()
    {
        var choices = new ModChoices();

        Assert.True(choices.IsWantedOn(On));
        Assert.False(choices.IsWantedOn(Off));
    }

    [Fact]
    public void Changing_a_choice_back_leaves_nothing_pending()
    {
        var choices = new ModChoices();

        choices.SetWanted(On, false);
        Assert.False(choices.IsWantedOn(On));
        Assert.False(choices.Pending["ON.DLL"]);

        choices.SetWanted(On, true);
        Assert.Empty(choices.Pending);
    }

    [Fact]
    public void A_conflicting_mod_cannot_be_chosen()
    {
        var choices = new ModChoices();

        choices.SetWanted(Both, true);
        choices.DisableAll([Both]);

        Assert.Empty(choices.Pending);
        Assert.Null(choices.Previous);
    }

    [Fact]
    public void Disabling_all_twice_then_restoring_brings_back_the_first_choices()
    {
        ModFile alsoOff = new("AlsoOff.dll", ModFileState.Disabled);
        ModFile[] files = [On, Off, alsoOff, Both];
        var choices = new ModChoices();
        choices.SetWanted(alsoOff, true);

        choices.DisableAll(files);
        choices.DisableAll(files);
        Assert.All(files, file => Assert.False(choices.IsWantedOn(file)));

        choices.RestorePrevious(files);

        Assert.True(choices.IsWantedOn(On));
        Assert.False(choices.IsWantedOn(Off));
        Assert.True(choices.IsWantedOn(alsoOff));
        Assert.Null(choices.Previous);
        Assert.Equal(["AlsoOff.dll"], choices.Pending.Keys);
    }

    [Fact]
    public void Restoring_skips_mods_that_are_gone()
    {
        var choices = new ModChoices();
        choices.DisableAll([On]);

        choices.RestorePrevious([Off]);

        Assert.Null(choices.Previous);
        Assert.False(choices.IsWantedOn(Off));
    }

    [Fact]
    public void Restoring_without_a_snapshot_changes_nothing()
    {
        var choices = new ModChoices();
        choices.SetWanted(On, false);

        choices.RestorePrevious([On]);

        Assert.False(choices.IsWantedOn(On));
    }

    [Theory]
    [InlineData(RenameStatus.Renamed, false)]
    [InlineData(RenameStatus.AlreadyDone, false)]
    [InlineData(RenameStatus.Missing, false)]
    [InlineData(RenameStatus.Conflict, true)]
    [InlineData(RenameStatus.Failed, true)]
    public void Only_unfinished_changes_stay_pending(RenameStatus status, bool stays)
    {
        var choices = new ModChoices();
        choices.SetWanted(On, false);

        choices.RemoveFinished([new RenameResult("on.dll", status, null)]);

        Assert.Equal(stays, choices.Pending.ContainsKey("On.dll"));
    }

    [Fact]
    public void Disabling_all_again_before_restoring_keeps_the_mods_from_the_first_time()
    {
        var choices = new ModChoices();
        choices.DisableAll([new ModFile("A.dll", ModFileState.Enabled), new ModFile("B.dll", ModFileState.Enabled)]);
        ModFile[] afterTurningOnlyAOn =
            [new ModFile("A.dll", ModFileState.Enabled), new ModFile("B.dll", ModFileState.Disabled)];

        choices.DisableAll(afterTurningOnlyAOn);
        choices.RestorePrevious(afterTurningOnlyAOn);

        Assert.True(choices.IsWantedOn(afterTurningOnlyAOn[0]));
        Assert.True(choices.IsWantedOn(afterTurningOnlyAOn[1]));
    }
}
