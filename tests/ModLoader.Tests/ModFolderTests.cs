using ModLoader.Core;

namespace ModLoader.Tests;

public sealed class ModFolderTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose()
    {
        _folder.Dispose();
    }

    private ModFolder Mods => new(_folder.Path);

    [Fact]
    public void Scan_lists_top_level_mods_sorted_ignoring_case()
    {
        _folder.CreateFiles("beta.dll", "Alpha.dll.disabled", "readme.txt");
        Directory.CreateDirectory(_folder.File("Folder.dll"));
        File.WriteAllText(Path.Combine(_folder.File("Folder.dll"), "Inner.dll"), "");

        ModFile[] expected = [new("Alpha.dll", ModFileState.Disabled), new("beta.dll", ModFileState.Enabled)];
        Assert.Equal(expected, Mods.Scan());
    }

    [Fact]
    public void A_missing_folder_has_no_mods()
    {
        var mods = new ModFolder(_folder.File("nowhere"));

        Assert.Empty(mods.Scan());
        RenameResult result = Assert.Single(mods.Apply(Wanted(("Mod.dll", false))));
        Assert.Equal(RenameStatus.Missing, result.Status);
    }

    [Fact]
    public void A_mod_can_be_turned_off_and_on_again()
    {
        _folder.CreateFiles("Mod.dll");

        RenameResult off = Assert.Single(Mods.Apply(Wanted(("Mod.dll", false))));
        Assert.Equal(new RenameResult("Mod.dll", RenameStatus.Renamed, null), off);
        Assert.Equal(["Mod.dll.disabled"], _folder.FileNames());

        RenameResult on = Assert.Single(Mods.Apply(Wanted(("Mod.dll", true))));
        Assert.Equal(RenameStatus.Renamed, on.Status);
        Assert.Equal(["Mod.dll"], _folder.FileNames());
        Assert.Equal("Mod.dll", File.ReadAllText(_folder.File("Mod.dll")));
    }

    [Fact]
    public void A_rename_keeps_the_case_of_the_file_on_disk()
    {
        _folder.CreateFiles("MyMod.dll");

        Mods.Apply(Wanted(("mymod.dll", false)));

        Assert.Equal(["MyMod.dll.disabled"], _folder.FileNames());
    }

    [Fact]
    public void When_both_names_exist_neither_file_is_touched()
    {
        _folder.CreateFiles("Mod.dll", "Mod.dll.disabled");

        Assert.Equal([new ModFile("Mod.dll", ModFileState.Conflict)], Mods.Scan());
        foreach (bool isOn in new[] { true, false })
        {
            RenameResult result = Assert.Single(Mods.Apply(Wanted(("Mod.dll", isOn))));
            Assert.Equal(RenameStatus.Conflict, result.Status);
        }

        Assert.Equal("Mod.dll", File.ReadAllText(_folder.File("Mod.dll")));
        Assert.Equal("Mod.dll.disabled", File.ReadAllText(_folder.File("Mod.dll.disabled")));
    }

    [Fact]
    public void A_run_interrupted_halfway_is_finished_by_the_next_one()
    {
        // "First" was renamed before the interruption and "Second" wasn't.
        _folder.CreateFiles("First.dll.disabled", "Second.dll");

        IReadOnlyList<RenameResult> results = Mods.Apply(Wanted(("First.dll", false), ("Second.dll", false)));

        Assert.Equal([RenameStatus.AlreadyDone, RenameStatus.Renamed], results.Select(result => result.Status));
        Assert.Equal(["First.dll.disabled", "Second.dll.disabled"], _folder.FileNames());
    }

    [Fact]
    public void One_failed_rename_does_not_stop_the_others()
    {
        _folder.CreateFiles("Blocked.dll", "Fine.dll");
        // A folder with the target name makes the rename fail.
        Directory.CreateDirectory(_folder.File("Blocked.dll.disabled"));

        IReadOnlyList<RenameResult> results = Mods.Apply(Wanted(("Blocked.dll", false), ("Fine.dll", false)));

        Assert.Equal(RenameStatus.Failed, results[0].Status);
        Assert.False(string.IsNullOrEmpty(results[0].Error));
        Assert.Equal(RenameStatus.Renamed, results[1].Status);
        Assert.Equal(["Blocked.dll", "Fine.dll.disabled"], _folder.FileNames());
    }

    [Fact]
    public void A_mod_that_is_gone_is_reported_missing()
    {
        RenameResult result = Assert.Single(Mods.Apply(Wanted(("Gone.dll", false))));

        Assert.Equal(RenameStatus.Missing, result.Status);
    }

    [Theory]
    [InlineData("../Outside.dll")]
    [InlineData("..\\Outside.dll")]
    [InlineData("sub/Outside.dll")]
    [InlineData("C:Outside.dll")]
    [InlineData("Outside.dll.disabled")]
    [InlineData("notes.txt")]
    [InlineData("")]
    public void Names_that_are_not_plain_mod_names_are_rejected(string name)
    {
        var mods = new ModFolder(_folder.File("Mods"));
        Directory.CreateDirectory(_folder.File("Mods"));
        _folder.CreateFiles("Outside.dll", "notes.txt");

        RenameResult result = Assert.Single(mods.Apply(Wanted((name, false))));

        Assert.Equal(RenameStatus.Failed, result.Status);
        Assert.Equal(["Outside.dll", "notes.txt"], _folder.FileNames());
    }

    private static Dictionary<string, bool> Wanted(params (string Name, bool IsOn)[] choices)
    {
        return choices.ToDictionary(choice => choice.Name, choice => choice.IsOn);
    }
}
