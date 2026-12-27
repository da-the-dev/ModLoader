using MelonLoader;
using MelonLoader.Utils;
using ModLoader.Core;

namespace ModLoader.Mod;

/// <summary>One line in the mod list.</summary>
/// <param name="File">The file to switch at the next launch. Null means the mod list can't change this mod.</param>
/// <param name="LiveToggle">Null if the mod can only change at the next launch.</param>
/// <param name="Melon">The loaded mod, or null if it isn't running.</param>
/// <param name="ReadProblem">Why the file can't be read, or null.</param>
internal sealed record ModRow(
    MelonMetadata Info,
    ModStatus Status,
    ModFile? File,
    LiveToggle? LiveToggle,
    MelonBase? Melon,
    string? ReadProblem = null);

/// <summary>Combines the files in the Mods folder with what MelonLoader actually loaded.</summary>
internal static class ModCatalog
{
    public static List<ModRow> Read(ModFolder modFolder)
    {
        var rows = new List<ModRow>();
        foreach (ModFile file in modFolder.Scan())
        {
            // Files without MelonInfo are helper libraries, not mods.
            MelonMetadata? info = MelonMetadata.Read(PathOnDisk(file), out string? problem);
            if (problem != null)
            {
                info = new MelonMetadata(file.Name, "", "unknown");
                rows.Add(new ModRow(info, StatusOfUnreadable(file), file, LiveToggle: null, Melon: null, problem));
            }
            else if (info != null)
            {
                rows.Add(DescribeFile(file, info));
            }
        }

        AddReadOnlyMelons(rows);
        return rows;
    }

    private static ModRow DescribeFile(ModFile file, MelonMetadata info)
    {
        MelonBase? melon = FindRunning(PathOnDisk(file));
        LiveToggle? liveToggle = melon == null ? null : LiveToggle.Find(melon);
        return new ModRow(info, StatusOf(file, melon), file, liveToggle, melon);
    }

    private static ModStatus StatusOfUnreadable(ModFile file)
    {
        return file.State == ModFileState.Conflict ? ModStatus.Conflict : ModStatus.Unreadable;
    }

    private static ModStatus StatusOf(ModFile file, MelonBase? melon)
    {
        if (file.State == ModFileState.Conflict)
        {
            return ModStatus.Conflict;
        }

        if (file.State == ModFileState.Disabled)
        {
            return ModStatus.Off;
        }

        // MelonLoader tried to load this file at startup, so a missing melon means it failed.
        return melon == null ? ModStatus.FailedToLoad : ModStatus.Running;
    }

    // Plugins, ModLoader included, and mods in subfolders. They are listed so the player sees everything that runs.
    private static void AddReadOnlyMelons(List<ModRow> rows)
    {
        foreach (MelonBase melon in MelonBase.RegisteredMelons)
        {
            string? folder = Path.GetDirectoryName(melon.MelonAssembly.Location);
            bool isInModsFolder = SamePath(folder, MelonEnvironment.ModsDirectory);
            if (!isInModsFolder)
            {
                var info = new MelonMetadata(melon.Info.Name, melon.Info.Version, melon.Info.Author);
                rows.Add(new ModRow(info, ModStatus.Running, File: null, LiveToggle.Find(melon), melon));
            }
        }
    }

    private static MelonBase? FindRunning(string filePath)
    {
        foreach (MelonBase melon in MelonBase.RegisteredMelons)
        {
            if (SamePath(melon.MelonAssembly.Location, filePath))
            {
                return melon;
            }
        }

        return null;
    }

    private static string PathOnDisk(ModFile file)
    {
        string fileName = file.State == ModFileState.Disabled ? ModFileName.ToDisabled(file.Name) : file.Name;
        return Path.Combine(MelonEnvironment.ModsDirectory, fileName);
    }

    private static bool SamePath(string? first, string? second)
    {
        if (string.IsNullOrEmpty(first) || string.IsNullOrEmpty(second))
        {
            return false;
        }

        return string.Equals(Path.GetFullPath(first), Path.GetFullPath(second), StringComparison.OrdinalIgnoreCase);
    }
}
