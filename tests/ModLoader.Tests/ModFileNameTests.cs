using ModLoader.Core;

namespace ModLoader.Tests;

public class ModFileNameTests
{
    [Fact]
    public void Disabling_then_enabling_gives_the_original_name()
    {
        string disabled = ModFileName.ToDisabled("IronNestBallistics.dll");

        Assert.Equal("IronNestBallistics.dll.disabled", disabled);
        Assert.Equal("IronNestBallistics.dll", ModFileName.ToEnabled(disabled));
    }

    [Theory]
    [InlineData("Mod.dll", true, false)]
    [InlineData("MOD.DLL", true, false)]
    [InlineData("Mod.dll.disabled", false, true)]
    [InlineData("readme.txt", false, false)]
    public void State_comes_from_the_file_ending(string fileName, bool isEnabled, bool isDisabled)
    {
        Assert.Equal(isEnabled, ModFileName.IsEnabled(fileName));
        Assert.Equal(isDisabled, ModFileName.IsDisabled(fileName));
    }

    [Fact]
    public void Converting_a_file_that_is_already_in_that_state_is_an_error()
    {
        Assert.Throws<ArgumentException>(() => ModFileName.ToDisabled("Mod.dll.disabled"));
        Assert.Throws<ArgumentException>(() => ModFileName.ToEnabled("Mod.dll"));
    }

    [Fact]
    public void A_conflict_is_reported_when_both_names_exist()
    {
        string[] files = ["Both.dll", "BOTH.dll.disabled", "OnlyOn.dll", "OnlyOff.dll.disabled"];

        Assert.Equal(["Both.dll"], ModFileName.FindConflicts(files));
    }
}
