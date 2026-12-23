using ModLoader.Core;

namespace ModLoader.Tests;

public sealed class ChoicesStoreTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    public void Dispose()
    {
        _folder.Dispose();
    }

    [Fact]
    public void Saved_choices_come_back_with_names_that_ignore_case()
    {
        var store = new ChoicesStore(Path.Combine(_folder.Path, "new", "choices.json"));
        var choices = new ModChoices();
        choices.DisableAll([new ModFile("Mod.dll", ModFileState.Enabled)]);

        store.Save(choices);
        store.Save(choices);
        ModChoices loaded = store.Load(out string? problem);

        Assert.Null(problem);
        Assert.False(loaded.Pending["MOD.DLL"]);
        Assert.NotNull(loaded.Previous);
        Assert.True(loaded.Previous["mod.dll"]);
        Assert.Single(Directory.GetFiles(Path.Combine(_folder.Path, "new")));
    }

    [Fact]
    public void A_missing_file_gives_empty_choices_without_a_problem()
    {
        ModChoices choices = new ChoicesStore(_folder.File("choices.json")).Load(out string? problem);

        Assert.Null(problem);
        Assert.Empty(choices.Pending);
        Assert.Null(choices.Previous);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{\"Pending\": {\"Mod.dll\": fal")]
    [InlineData("null")]
    [InlineData("[1, 2]")]
    public void A_corrupt_file_is_moved_aside_and_kept(string contents)
    {
        string path = _folder.File("choices.json");
        File.WriteAllText(path, contents);

        ModChoices choices = new ChoicesStore(path).Load(out string? problem);

        Assert.Empty(choices.Pending);
        Assert.NotNull(problem);
        Assert.Contains("choices.json.broken", problem, StringComparison.Ordinal);
        Assert.Equal(["choices.json.broken"], _folder.FileNames());
        Assert.Equal(contents, File.ReadAllText(path + ".broken"));
    }

    [Fact]
    public void An_earlier_corrupt_file_is_not_overwritten()
    {
        _folder.CreateFiles("choices.json", "choices.json.broken");

        new ChoicesStore(_folder.File("choices.json")).Load(out _);

        Assert.Equal(["choices.json.broken", "choices.json.broken2"], _folder.FileNames());
        Assert.Equal("choices.json.broken", File.ReadAllText(_folder.File("choices.json.broken")));
    }

    [Fact]
    public void A_corrupt_file_that_cannot_be_renamed_is_reported_and_left_alone()
    {
        // The name is so long that adding ".broken" passes the file system's limit of 255 characters.
        string name = new('a', 250);
        _folder.CreateFiles(name);

        ModChoices choices = new ChoicesStore(_folder.File(name)).Load(out string? problem);

        Assert.Empty(choices.Pending);
        Assert.NotNull(problem);
        Assert.Contains("could not be renamed", problem, StringComparison.Ordinal);
        Assert.Equal([name], _folder.FileNames());
    }
}
