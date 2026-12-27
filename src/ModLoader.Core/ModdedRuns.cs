using System.Text.Json;

namespace ModLoader.Core;

/// <summary>
/// Remembers which leaderboard runs were played with mods, by the ID the game gives each run. The list is kept on disk,
/// so a run stays marked when the player turns the mods off and continues it another day.
/// </summary>
public sealed class ModdedRuns
{
    // A run is finished or given up long before this many newer ones.
    private const int MostRuns = 200;

    private readonly string _path;
    private List<string> _runs;

    /// <param name="problem">What went wrong with reading the file, or null.</param>
    public ModdedRuns(string path, out string? problem)
    {
        _path = path;
        _runs = Load(path, out problem);
    }

    public bool Contains(string? run) => run != null && _runs.Contains(run);

    /// <summary>
    /// Marks a run and saves the list. Does nothing if the run is marked already. If saving fails, the run stays unmarked,
    /// so that the caller can try again.
    /// </summary>
    public void Add(string run)
    {
        if (_runs.Contains(run))
        {
            return;
        }

        var runs = new List<string>(_runs) { run };
        if (runs.Count > MostRuns)
        {
            runs.RemoveAt(0);
        }

        // Written next to the real file first, so that a crash can't leave half a list.
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        string temporaryPath = _path + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(runs));
        File.Move(temporaryPath, _path, overwrite: true);
        _runs = runs;
    }

    private static List<string> Load(string path, out string? problem)
    {
        problem = null;
        if (!File.Exists(path))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(File.ReadAllText(path)) ?? [];
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
        {
            problem = $"Could not read which runs were played with mods: {error.Message}";
            return [];
        }
    }
}
