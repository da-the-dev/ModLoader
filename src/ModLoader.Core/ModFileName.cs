namespace ModLoader.Core;

/// <summary>
/// MelonLoader loads every .dll in the Mods folder. Adding ".disabled" to the name makes it skip the file.
/// </summary>
public static class ModFileName
{
    private const string EnabledEnding = ".dll";
    private const string DisabledEnding = ".dll.disabled";

    public static bool IsEnabled(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        return fileName.EndsWith(EnabledEnding, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsDisabled(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        return fileName.EndsWith(DisabledEnding, StringComparison.OrdinalIgnoreCase);
    }

    public static string ToDisabled(string fileName)
    {
        if (!IsEnabled(fileName))
        {
            throw new ArgumentException($"'{fileName}' is not an enabled mod file.", nameof(fileName));
        }

        return fileName + ".disabled";
    }

    public static string ToEnabled(string fileName)
    {
        if (!IsDisabled(fileName))
        {
            throw new ArgumentException($"'{fileName}' is not a disabled mod file.", nameof(fileName));
        }

        return fileName[..^".disabled".Length];
    }

    /// <summary>
    /// Returns the enabled names whose disabled twin is also present. Renaming either file would overwrite the other.
    /// </summary>
    public static IReadOnlyList<string> FindConflicts(IEnumerable<string> fileNames)
    {
        // Windows file names ignore case, so "Mod.dll" and "MOD.DLL.disabled" conflict.
        var allNames = new HashSet<string>(fileNames, StringComparer.OrdinalIgnoreCase);
        var conflicts = new List<string>();

        foreach (string name in allNames)
        {
            if (IsEnabled(name) && allNames.Contains(ToDisabled(name)))
            {
                conflicts.Add(name);
            }
        }

        return conflicts;
    }
}
