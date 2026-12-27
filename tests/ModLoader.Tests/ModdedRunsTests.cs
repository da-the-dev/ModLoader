using ModLoader.Core;

namespace ModLoader.Tests;

public sealed class ModdedRunsTests : IDisposable
{
    private readonly TemporaryFolder _folder = new();

    private string FilePath => Path.Combine(_folder.Path, "data", "runs.json");

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void A_marked_run_is_still_marked_after_a_restart()
    {
        new ModdedRuns(FilePath, out _).Add("first");

        var reloaded = new ModdedRuns(FilePath, out string? problem);

        Assert.Null(problem);
        Assert.True(reloaded.Contains("first"));
        Assert.False(reloaded.Contains("second"));
        Assert.False(reloaded.Contains(null));
    }

    [Fact]
    public void Only_the_newest_200_runs_are_kept()
    {
        var runs = new ModdedRuns(FilePath, out _);
        for (int number = 0; number <= 200; number++)
        {
            runs.Add($"run {number}");
        }

        Assert.False(runs.Contains("run 0"));
        Assert.True(runs.Contains("run 1"));
        Assert.True(runs.Contains("run 200"));
    }

    [Fact]
    public void A_run_that_could_not_be_saved_can_be_marked_again()
    {
        var runs = new ModdedRuns(FilePath, out _);
        string obstacle = FilePath + ".tmp";
        Directory.CreateDirectory(obstacle);

        Assert.ThrowsAny<Exception>(() => runs.Add("first"));
        Assert.False(runs.Contains("first"));

        Directory.Delete(obstacle);
        runs.Add("first");
        Assert.True(new ModdedRuns(FilePath, out _).Contains("first"));
    }

    [Fact]
    public void A_damaged_file_is_reported_and_starts_an_empty_list()
    {
        new ModdedRuns(FilePath, out _).Add("first");
        File.WriteAllText(FilePath, "[\"fir");

        var runs = new ModdedRuns(FilePath, out string? problem);

        Assert.NotNull(problem);
        Assert.False(runs.Contains("first"));
    }
}
