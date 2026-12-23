using MelonLoader;
using ModLoader.Core;
using UnityEngine;

namespace ModLoader.Mod.Ui;

/// <summary>Edits the settings that mods keep in MelonPreferences.</summary>
internal sealed class SettingsTab(MelonLogger.Instance logger)
{
    private const float LineHeight = Controls.RowHeight + 6;

    private readonly ScrollArea _list = new();

    // The setting being typed into, if any. Its text only reaches the setting when the player is done.
    private MelonPreferences_Entry? _editedEntry;
    private TextBox? _textBox;
    private Rect _textBoxArea;

    private MelonPreferences_Entry? _rejectedEntry;
    private string _rejection = "";

    public bool IsTyping => _textBox != null;

    /// <summary>Why the last change was refused, or empty.</summary>
    public string Rejection => _rejectedEntry == null ? "" : _rejection;

    /// <summary>Saves what the player has typed so far, if they are typing.</summary>
    public void FinishTyping()
    {
        if (_editedEntry == null || _textBox == null)
        {
            return;
        }

        MelonPreferences_Entry entry = _editedEntry;
        string text = _textBox.Text;
        _editedEntry = null;
        _textBox = null;
        ChangeFromText(entry, entry.GetReflectedType(), text);
    }

    public void Draw(Rect area)
    {
        List<MelonPreferences_Category> categories = FindCategories();
        if (categories.Count == 0)
        {
            Controls.Text(new Rect(area.x, area.y, area.width, Controls.RowHeight), "No settings.", Controls.FaintColor);
            return;
        }

        float width = area.width - ScrollArea.BarWidth;
        _list.Begin(area, CountLines(categories) * LineHeight);

        // Before any button gets the click, or the button would keep it and the typed text would be lost.
        Event current = Event.current;
        if (current.type == EventType.MouseDown && !_textBoxArea.Contains(current.mousePosition))
        {
            FinishTyping();
        }

        float top = 0;
        foreach (MelonPreferences_Category category in categories)
        {
            Controls.Title(new Rect(0, top, width, Controls.RowHeight), NameOf(category));
            top += LineHeight;

            foreach (MelonPreferences_Entry entry in FindEntries(category))
            {
                DrawEntry(new Rect(0, top, width, Controls.RowHeight), entry);
                top += LineHeight;
            }
        }

        _list.End();
    }

    private void DrawEntry(Rect area, MelonPreferences_Entry entry)
    {
        Controls.Fill(area, Controls.RowColor);

        float half = area.width / 2;
        var labelArea = new Rect(area.x + Controls.Gap, area.y, half - Controls.Gap, area.height);
        var valueArea = new Rect(area.x + half, area.y, half / 2, area.height);
        var messageArea = new Rect(valueArea.xMax + Controls.Gap, area.y, (half / 2) - Controls.Gap, area.height);

        Controls.Text(labelArea, NameOf(entry), Controls.TextColor);
        DrawValue(valueArea, entry);
        if (_rejectedEntry == entry)
        {
            Controls.Text(messageArea, _rejection, Controls.ErrorColor);
        }
    }

    private void DrawValue(Rect area, MelonPreferences_Entry entry)
    {
        Type type = entry.GetReflectedType();
        if (type == typeof(bool))
        {
            DrawBool(area, entry);
        }
        else if (type.IsEnum && !type.IsDefined(typeof(FlagsAttribute), inherit: false))
        {
            DrawEnum(area, entry, type);
        }
        else
        {
            // Includes [Flags] enums, which are typed as "Read, Write".
            DrawTyped(area, entry);
        }
    }

    private void DrawBool(Rect area, MelonPreferences_Entry entry)
    {
        bool isOn = entry.BoxedValue is true;
        if (Controls.Button(area, isOn ? "on" : "off", isSelected: isOn))
        {
            Change(entry, !isOn);
        }
    }

    private void DrawEnum(Rect area, MelonPreferences_Entry entry, Type type)
    {
        const float ArrowWidth = 30;

        // Some enums have two names for one value. Keeping both would make the arrows stop there.
        List<object> choices = Enum.GetValues(type).Cast<object>().Distinct().ToList();
        int index = choices.IndexOf(entry.BoxedValue);

        if (Controls.Button(new Rect(area.x, area.y, ArrowWidth, area.height), "<", index > 0))
        {
            Change(entry, choices[index - 1]);
        }

        var nameArea = new Rect(area.x + ArrowWidth + Controls.Gap, area.y, area.width - (2 * ArrowWidth), area.height);
        Controls.Text(nameArea, SettingText.Format(entry.BoxedValue), Controls.TextColor);

        var nextArea = new Rect(area.xMax - ArrowWidth, area.y, ArrowWidth, area.height);
        if (Controls.Button(nextArea, ">", index < choices.Count - 1))
        {
            Change(entry, choices[index + 1]);
        }
    }

    private void DrawTyped(Rect area, MelonPreferences_Entry entry)
    {
        if (_editedEntry == entry && _textBox != null)
        {
            _textBoxArea = area;
            if (_textBox.Draw(area))
            {
                FinishTyping();
            }

            return;
        }

        // A string setting can be null.
        string current = SettingText.Format(entry.BoxedValue ?? "");
        if (Controls.Button(area, current))
        {
            _editedEntry = entry;
            _textBox = new TextBox(current);
            _textBoxArea = area;
        }
    }

    private void ChangeFromText(MelonPreferences_Entry entry, Type type, string text)
    {
        if (!SettingText.TryParse(type, text, out object? value))
        {
            Reject(entry, $"'{text}' is not valid");
            return;
        }

        Change(entry, value!);
    }

    private void Change(MelonPreferences_Entry entry, object value)
    {
        _rejectedEntry = null;
        try
        {
            entry.BoxedValue = value;
            entry.Category.SaveToFile(printmsg: false);
        }
#pragma warning disable CA1031 // Changing a setting runs the mod's own code, which can throw anything.
        catch (Exception error)
#pragma warning restore CA1031
        {
            Reject(entry, "Failed. See the Log tab.");
            logger.Error($"Changing {NameOf(entry)} failed: {error}");
        }
    }

    private void Reject(MelonPreferences_Entry entry, string reason)
    {
        _rejectedEntry = entry;
        _rejection = reason;
    }

    private static List<MelonPreferences_Category> FindCategories()
    {
        var categories = new List<MelonPreferences_Category>();
        foreach (MelonPreferences_Category category in MelonPreferences.Categories)
        {
            if (!category.IsHidden && FindEntries(category).Count > 0)
            {
                categories.Add(category);
            }
        }

        return categories;
    }

    private static List<MelonPreferences_Entry> FindEntries(MelonPreferences_Category category)
    {
        var entries = new List<MelonPreferences_Entry>();
        foreach (MelonPreferences_Entry entry in category.Entries)
        {
            if (!entry.IsHidden && SettingText.IsSupported(entry.GetReflectedType()))
            {
                entries.Add(entry);
            }
        }

        return entries;
    }

    private static int CountLines(List<MelonPreferences_Category> categories)
    {
        int lines = 0;
        foreach (MelonPreferences_Category category in categories)
        {
            lines += 1 + FindEntries(category).Count;
        }

        return lines;
    }

    private static string NameOf(MelonPreferences_Category category)
    {
        return string.IsNullOrEmpty(category.DisplayName) ? category.Identifier : category.DisplayName;
    }

    private static string NameOf(MelonPreferences_Entry entry)
    {
        return string.IsNullOrEmpty(entry.DisplayName) ? entry.Identifier : entry.DisplayName;
    }
}
