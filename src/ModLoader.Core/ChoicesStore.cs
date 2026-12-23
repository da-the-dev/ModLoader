using System.Text.Json;

namespace ModLoader.Core;

/// <summary>Reads and writes <see cref="ModChoices"/> as a JSON file.</summary>
public sealed class ChoicesStore(string path)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    /// <summary>
    /// Returns the saved choices, or empty ones if there are none. A file that can't be read is moved aside and
    /// <paramref name="problem"/> says what happened.
    /// </summary>
    public ModChoices Load(out string? problem)
    {
        problem = null;
        if (!File.Exists(path))
        {
            return new ModChoices();
        }

        try
        {
            SavedChoices? saved = JsonSerializer.Deserialize<SavedChoices>(File.ReadAllText(path), JsonOptions);
            if (saved == null)
            {
                // The file holds only the word "null".
                problem = MoveAside("the file holds no choices");
                return new ModChoices();
            }

            return new ModChoices(saved.Pending, saved.Previous);
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
        {
            problem = MoveAside(error.Message);
            return new ModChoices();
        }
    }

    public void Save(ModChoices choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        string fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        var saved = new SavedChoices { Pending = choices.Pending, Previous = choices.Previous };
        string temporaryPath = fullPath + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(saved, JsonOptions));

        // Replacing in one step means a crash leaves either the old file or the new one, never half of one.
        File.Move(temporaryPath, fullPath, overwrite: true);
    }

    // Keeps the bad file for the user to look at and returns the message to show.
    private string MoveAside(string reason)
    {
        string start = $"Could not read the saved mod choices in '{path}' ({reason}). Starting with none.";

        string asidePath = path + ".broken";
        int number = 2;
        while (File.Exists(asidePath) || Directory.Exists(asidePath))
        {
            asidePath = $"{path}.broken{number}";
            number++;
        }

        try
        {
            File.Move(path, asidePath);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return $"{start} The file could not be renamed either ({error.Message}), so it is still there.";
        }

        return $"{start} The file was renamed to '{asidePath}'.";
    }

    // The layout of the JSON file.
    private sealed class SavedChoices
    {
        public IReadOnlyDictionary<string, bool>? Pending { get; set; }

        public IReadOnlyDictionary<string, bool>? Previous { get; set; }
    }
}
