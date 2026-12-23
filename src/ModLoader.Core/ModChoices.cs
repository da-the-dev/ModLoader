namespace ModLoader.Core;

/// <summary>The user's choices that are saved between launches. Mod names ignore case.</summary>
public sealed class ModChoices
{
    private readonly Dictionary<string, bool> _pending = new(StringComparer.OrdinalIgnoreCase);
    private Dictionary<string, bool>? _previous;

    public ModChoices()
    {
    }

    // ChoicesStore uses this to bring back saved choices.
    internal ModChoices(IReadOnlyDictionary<string, bool>? pending, IReadOnlyDictionary<string, bool>? previous)
    {
        if (pending != null)
        {
            _pending = CopyIgnoringCase(pending);
        }

        if (previous != null)
        {
            _previous = CopyIgnoringCase(previous);
        }
    }

    /// <summary>Changes to make at the next launch. A mod without an entry stays as it is on disk.</summary>
    public IReadOnlyDictionary<string, bool> Pending => _pending;

    /// <summary>What was wanted before <see cref="DisableAll"/>, or null.</summary>
    public IReadOnlyDictionary<string, bool>? Previous => _previous;

    public bool IsWantedOn(ModFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (_pending.TryGetValue(file.Name, out bool isOn))
        {
            return isOn;
        }

        return file.State == ModFileState.Enabled;
    }

    public void SetWanted(ModFile file, bool isOn)
    {
        ArgumentNullException.ThrowIfNull(file);
        if (file.State == ModFileState.Conflict)
        {
            return;
        }

        bool isOnDisk = file.State == ModFileState.Enabled;
        if (isOn == isOnDisk)
        {
            _pending.Remove(file.Name);
            return;
        }

        _pending[file.Name] = isOn;
    }

    public void DisableAll(IEnumerable<ModFile> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        var snapshot = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        var modsToDisable = new List<ModFile>();

        foreach (ModFile file in files)
        {
            if (file.State == ModFileState.Conflict)
            {
                continue;
            }

            bool isOn = IsWantedOn(file);

            // If the last snapshot was never restored, its mods still count as on. Otherwise a second crash while
            // looking for the bad mod would lose the rest of the list.
            snapshot[file.Name] = isOn || WasOnBefore(file.Name);
            if (isOn)
            {
                modsToDisable.Add(file);
            }
        }

        // Pressing the button a second time must not replace the snapshot with "everything off".
        if (modsToDisable.Count == 0)
        {
            return;
        }

        _previous = snapshot;
        foreach (ModFile file in modsToDisable)
        {
            SetWanted(file, false);
        }
    }

    private bool WasOnBefore(string name)
    {
        return _previous != null && _previous.TryGetValue(name, out bool wasOn) && wasOn;
    }

    public void RestorePrevious(IEnumerable<ModFile> files)
    {
        ArgumentNullException.ThrowIfNull(files);
        if (_previous == null)
        {
            return;
        }

        foreach (ModFile file in files)
        {
            if (_previous.TryGetValue(file.Name, out bool isOn))
            {
                SetWanted(file, isOn);
            }
        }

        _previous = null;
    }

    /// <summary>Forgets the changes that are done. Failed and conflicting ones stay, to be retried and shown.</summary>
    public void RemoveFinished(IEnumerable<RenameResult> results)
    {
        ArgumentNullException.ThrowIfNull(results);
        foreach (RenameResult result in results)
        {
            if (result.Status is RenameStatus.Renamed or RenameStatus.AlreadyDone or RenameStatus.Missing)
            {
                _pending.Remove(result.Name);
            }
        }
    }

    private static Dictionary<string, bool> CopyIgnoringCase(IReadOnlyDictionary<string, bool> source)
    {
        var copy = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        foreach ((string name, bool isOn) in source)
        {
            // Assigning, unlike Add, accepts two names that differ only in case.
            copy[name] = isOn;
        }

        return copy;
    }
}
