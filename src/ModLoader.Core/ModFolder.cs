namespace ModLoader.Core;

public enum ModFileState
{
    Enabled,
    Disabled,
    Conflict,
}

/// <summary>One mod in the folder. Name is always the enabled name, such as "X.dll".</summary>
public sealed record ModFile(string Name, ModFileState State);

public enum RenameStatus
{
    Renamed,
    AlreadyDone,
    Missing,
    Conflict,
    Failed,
}

public sealed record RenameResult(string Name, RenameStatus Status, string? Error);

/// <summary>Lists the mod files in one folder and turns them on or off by renaming them.</summary>
public sealed class ModFolder(string path)
{
    /// <summary>Returns the mods directly inside the folder, sorted by name.</summary>
    public IReadOnlyList<ModFile> Scan()
    {
        List<string> fileNames = ReadFileNames();
        var conflicts = new HashSet<string>(ModFileName.FindConflicts(fileNames), StringComparer.OrdinalIgnoreCase);
        var mods = new List<ModFile>();

        foreach (string fileName in fileNames)
        {
            if (ModFileName.IsEnabled(fileName))
            {
                ModFileState state = conflicts.Contains(fileName) ? ModFileState.Conflict : ModFileState.Enabled;
                mods.Add(new ModFile(fileName, state));
            }
            else if (ModFileName.IsDisabled(fileName))
            {
                string enabledName = ModFileName.ToEnabled(fileName);

                // A conflict was already added under its enabled name.
                if (!conflicts.Contains(enabledName))
                {
                    mods.Add(new ModFile(enabledName, ModFileState.Disabled));
                }
            }
        }

        mods.Sort((first, second) => StringComparer.OrdinalIgnoreCase.Compare(first.Name, second.Name));
        return mods;
    }

    /// <summary>
    /// Renames files to match the wanted states. The key is the enabled name and true means enabled.
    /// A file that can't be renamed doesn't stop the others.
    /// </summary>
    public IReadOnlyList<RenameResult> Apply(IReadOnlyDictionary<string, bool> wanted)
    {
        ArgumentNullException.ThrowIfNull(wanted);
        var results = new List<RenameResult>();

        foreach ((string name, bool isOn) in wanted)
        {
            results.Add(ApplyOne(name, isOn));
        }

        return results;
    }

    private RenameResult ApplyOne(string name, bool isOn)
    {
        // The names come from a JSON file on disk, so they must not reach outside the folder.
        // A colon is rejected because Windows reads "C:X.dll" as a path on drive C.
        if (name.IndexOfAny(['/', '\\', ':']) >= 0 || !ModFileName.IsEnabled(name))
        {
            return new RenameResult(name, RenameStatus.Failed, $"'{name}' is not a plain mod file name.");
        }

        try
        {
            // Take the names from the disk, so that a rename keeps their upper and lower case.
            List<string> fileNames = ReadFileNames();
            string? enabledName = Find(fileNames, name);
            string? disabledName = Find(fileNames, ModFileName.ToDisabled(name));

            if (enabledName != null && disabledName != null)
            {
                return new RenameResult(name, RenameStatus.Conflict, null);
            }

            if (enabledName == null && disabledName == null)
            {
                return new RenameResult(name, RenameStatus.Missing, null);
            }

            if (isOn && disabledName != null)
            {
                Rename(disabledName, ModFileName.ToEnabled(disabledName));
                return new RenameResult(name, RenameStatus.Renamed, null);
            }

            if (!isOn && enabledName != null)
            {
                Rename(enabledName, ModFileName.ToDisabled(enabledName));
                return new RenameResult(name, RenameStatus.Renamed, null);
            }

            return new RenameResult(name, RenameStatus.AlreadyDone, null);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return new RenameResult(name, RenameStatus.Failed, error.Message);
        }
    }

    private List<string> ReadFileNames()
    {
        var fileNames = new List<string>();
        if (!Directory.Exists(path))
        {
            return fileNames;
        }

        foreach (string filePath in Directory.GetFiles(path))
        {
            fileNames.Add(Path.GetFileName(filePath));
        }

        return fileNames;
    }

    private static string? Find(List<string> fileNames, string wantedName)
    {
        return fileNames.Find(fileName => string.Equals(fileName, wantedName, StringComparison.OrdinalIgnoreCase));
    }

    // File.Move never overwrites an existing file unless asked to.
    private void Rename(string oldName, string newName)
    {
        File.Move(Path.Combine(path, oldName), Path.Combine(path, newName));
    }
}
