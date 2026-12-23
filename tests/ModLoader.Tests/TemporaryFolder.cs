namespace ModLoader.Tests;

/// <summary>A new empty folder that is removed when the test ends.</summary>
public sealed class TemporaryFolder : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("modloader-tests-").FullName;

    public string File(string name)
    {
        return System.IO.Path.Combine(Path, name);
    }

    public void CreateFiles(params string[] names)
    {
        foreach (string name in names)
        {
            System.IO.File.WriteAllText(File(name), name);
        }
    }

    public string[] FileNames()
    {
        return Directory.GetFiles(Path)
            .Select(filePath => System.IO.Path.GetFileName(filePath))
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    public void Dispose()
    {
        Directory.Delete(Path, recursive: true);
    }
}
