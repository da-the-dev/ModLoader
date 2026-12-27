using MelonLoader;
using MelonLoader.Utils;
using ModLoader.Core;

namespace ModLoader.Mod;

/// <summary>
/// The choices from the mod list, kept on disk. They are saved after every change, and carried out at the next launch
/// before MelonLoader looks in the Mods folder.
/// </summary>
internal sealed class SavedChoices
{
    private readonly ModFolder _modFolder = new(MelonEnvironment.ModsDirectory);
    private readonly ChoicesStore _store;
    private readonly MelonLogger.Instance _logger;
    private readonly HashSet<string> _reportedFiles = new(StringComparer.OrdinalIgnoreCase);

    public SavedChoices(string dataFolder, MelonLogger.Instance logger)
    {
        _store = new ChoicesStore(Path.Combine(dataFolder, "choices.json"));
        _logger = logger;

        Choices = _store.Load(out string? problem);
        if (problem != null)
        {
            _logger.Warning(problem);
        }
    }

    public ModChoices Choices { get; }

    /// <summary>Why files could not be renamed at this launch, by file name.</summary>
    public Dictionary<string, string> RenameErrors { get; } = new(StringComparer.OrdinalIgnoreCase);

    public List<ModRow> ReadCatalog()
    {
        List<ModRow> rows = ModCatalog.Read(_modFolder);
        foreach (ModRow row in rows)
        {
            // The list is read often, so report each file once.
            if (row.ReadProblem != null && _reportedFiles.Add(row.Info.Name))
            {
                _logger.Warning($"Could not read {row.Info.Name} in the Mods folder: {row.ReadProblem}");
            }
        }

        return rows;
    }

    public void SetWanted(ModFile file, bool isOn)
    {
        Choices.SetWanted(file, isOn);
        Save();
    }

    public void DisableAll()
    {
        Choices.DisableAll(ReadModFiles());
        Save();
    }

    public void RestorePrevious()
    {
        Choices.RestorePrevious(ReadModFiles());
        Save();
    }

    /// <summary>Renames the files. Only call this before the mods load.</summary>
    public void Apply()
    {
        if (Choices.Pending.Count == 0)
        {
            return;
        }

        IReadOnlyList<RenameResult> results = _modFolder.Apply(Choices.Pending);
        foreach (RenameResult result in results)
        {
            Report(result, Choices.Pending[result.Name]);
        }

        // If the game dies before this save, the next launch finds the renames already done and carries on.
        Choices.RemoveFinished(results);
        Save();
    }

    private void Report(RenameResult result, bool isOn)
    {
        switch (result.Status)
        {
            case RenameStatus.Renamed:
                _logger.Msg($"Turned {(isOn ? "on" : "off")} {result.Name}.");
                break;
            case RenameStatus.Missing:
                _logger.Warning($"{result.Name} is no longer in the Mods folder.");
                break;
            case RenameStatus.Conflict:
                _logger.Warning($"{result.Name} was left alone because {result.Name}.disabled exists too. Remove one.");
                break;
            case RenameStatus.Failed:
                RenameErrors[result.Name] = result.Error ?? "unknown error";
                _logger.Error($"Could not rename {result.Name}: {result.Error}");
                break;
            case RenameStatus.AlreadyDone:
            default:
                break;
        }
    }

    // Helper libraries in the Mods folder must stay on, so only real mods count.
    private List<ModFile> ReadModFiles()
    {
        var files = new List<ModFile>();
        foreach (ModRow row in ReadCatalog())
        {
            if (row.File != null)
            {
                files.Add(row.File);
            }
        }

        return files;
    }

    private void Save()
    {
        try
        {
            _store.Save(Choices);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            _logger.Error($"Could not save your mod choices, so the next launch won't use them: {error.Message}");
        }
    }
}
