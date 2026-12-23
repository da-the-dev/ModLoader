namespace ModLoader.Core;

/// <summary>
/// A file of our own that exists while the game is starting. If it is still there at the next launch,
/// the last one never reached the main menu.
/// </summary>
public sealed class LaunchMarker(string path)
{
    public bool Exists => File.Exists(path);

    public void Write()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, "The game is starting.\n");
    }

    public void Delete()
    {
        // File.Delete throws if the folder is missing, so check first.
        if (Exists)
        {
            File.Delete(path);
        }
    }
}
