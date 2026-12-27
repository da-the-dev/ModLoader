using Il2CppTMPro;
using MelonLoader;
using MelonLoader.Preferences;
using ModLoader.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ModLoader.Mod.Clipboard;

/// <summary>Edits the settings that mods keep in MelonPreferences. Every change is saved at once.</summary>
internal sealed class SettingsView(MelonLogger.Instance logger) : IView
{
    private const float SpaceBetweenEntries = 14;
    private const float SpaceAboveDescription = 6;
    private const float SpaceAboveHeadline = 16;

    public string Name => "Settings";

    public void Build(ModPage page)
    {
        float top = 0;
        foreach (MelonPreferences_Category category in MelonPreferences.Categories)
        {
            List<MelonPreferences_Entry> entries = FindEntries(category);
            if (category.IsHidden || entries.Count == 0)
            {
                continue;
            }

            // Set the next mod's settings apart from the ones above.
            top += top > 0 ? SpaceAboveHeadline : 0;
            page.Parts.Headline(page.List, new Rect(0, top, ModPage.Width, Parts.RowHeight), NameOf(category));
            top += Parts.RowHeight + SpaceBetweenEntries;
            foreach (MelonPreferences_Entry entry in entries)
            {
                AddEntry(page, new Rect(0, top, ModPage.Width, Parts.RowHeight), entry);
                top += Parts.RowHeight;
                top += AddDescription(page, top, entry) + SpaceBetweenEntries;
            }
        }

        if (top == 0)
        {
            page.ShowMessage("None of your mods have settings here.", Tone.Faint);
        }

        page.SetListHeight(top);
    }

    // The parts show their own new value after a change, so the page never has to be built again.
    public bool IsOutOfDate() => false;

    private void AddEntry(ModPage page, Rect area, MelonPreferences_Entry entry)
    {
        Type type = entry.GetReflectedType();
        IReadOnlyList<object> numbers = NumbersToChoose(entry);
        if (type == typeof(bool))
        {
            AddCheckBox(page, area, entry);
        }
        else if (type.IsEnum && !type.IsDefined(typeof(FlagsAttribute), inherit: false))
        {
            // Some enums have two names for one value. Keeping both would show the same choice twice.
            List<object> values = Enum.GetValues(type).Cast<object>().Distinct().ToList();
            AddPicker(page, area, entry, values, startsAgain: true);
        }
        else if (numbers.Count > 0)
        {
            AddPicker(page, area, entry, numbers, startsAgain: false);
        }
        else
        {
            // Includes [Flags] enums, which are typed as "Read, Write".
            AddTextBox(page, area, entry, type);
        }
    }

    /// <summary>Returns the height of the description, or 0 if the setting has none.</summary>
    private static float AddDescription(ModPage page, float top, MelonPreferences_Entry entry)
    {
        string text = entry.Description ?? "";
        if (entry.Validator is IValueRange range && NumbersToChoose(entry).Count == 0)
        {
            text = $"{text} From {SettingText.Format(range.MinValue)} to {SettingText.Format(range.MaxValue)}.".TrimStart();
        }

        if (text.Length == 0)
        {
            return 0;
        }

        var corner = new Vector2(5, top + SpaceAboveDescription);
        return SpaceAboveDescription + page.Parts.Paragraph(page.List, corner, ModPage.Width - 5, text, Tone.Faint, Parts.SmallTextSize);
    }

    // Empty unless the mod limits the setting to a few whole numbers.
    private static IReadOnlyList<object> NumbersToChoose(MelonPreferences_Entry entry)
    {
        return entry.Validator is IValueRange range ? RangeChoices.List(range.MinValue, range.MaxValue) : [];
    }

    private void AddCheckBox(ModPage page, Rect area, MelonPreferences_Entry entry)
    {
        Toggle? checkBox = null;
        checkBox = page.Parts.CheckBox(page.List, area, NameOf(entry), entry.BoxedValue is true, isOn =>
        {
            Change(page, entry, isOn);
            checkBox!.SetIsOnWithoutNotify(entry.BoxedValue is true);
        });
    }

    private void AddPicker(
        ModPage page,
        Rect area,
        MelonPreferences_Entry entry,
        IReadOnlyList<object> values,
        bool startsAgain)
    {
        List<string> names = values.Select(SettingText.Format).ToList();
        int selected = Math.Max(0, names.IndexOf(TextOf(entry)));
        page.Parts.Picker(
            page.List,
            area,
            NameOf(entry),
            names,
            selected,
            startsAgain,
            index => Change(page, entry, values[index]));
    }

    private void AddTextBox(ModPage page, Rect area, MelonPreferences_Entry entry, Type type)
    {
        TMP_InputField? box = null;
        box = page.Parts.TextBox(page.List, area, NameOf(entry), TextOf(entry), text =>
        {
            // Also called when the player only clicked in and out again.
            if (text == TextOf(entry))
            {
                return;
            }

            if (SettingText.TryParse(type, text, out object? value))
            {
                Change(page, entry, value!);
            }
            else
            {
                page.ShowMessage($"'{text}' is not valid. {NameOf(entry)} is still {TextOf(entry)}.", Tone.Error);
            }

            box!.SetTextWithoutNotify(TextOf(entry));
        });
    }

    private void Change(ModPage page, MelonPreferences_Entry entry, object value)
    {
        try
        {
            // MelonLoader would quietly change the value to one that is allowed.
            if (entry.Validator != null && !entry.Validator.IsValid(value))
            {
                string text = SettingText.Format(value);
                page.ShowMessage($"{text} is not allowed. {NameOf(entry)} is still {TextOf(entry)}.", Tone.Error);
                return;
            }

            entry.BoxedValue = value;
            entry.Category.SaveToFile(printmsg: false);
            page.ShowMessage("");
        }
#pragma warning disable CA1031 // Changing a setting runs the mod's own code, which can throw anything.
        catch (Exception error)
#pragma warning restore CA1031
        {
            page.ShowMessage($"Changing {NameOf(entry)} failed. See the log.", Tone.Error);
            logger.Error($"Changing {NameOf(entry)} failed: {error}");
        }
    }

    // A text setting can be null.
    private static string TextOf(MelonPreferences_Entry entry) => SettingText.Format(entry.BoxedValue ?? "");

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

    private static string NameOf(MelonPreferences_Category category)
    {
        return string.IsNullOrEmpty(category.DisplayName) ? category.Identifier : category.DisplayName;
    }

    private static string NameOf(MelonPreferences_Entry entry)
    {
        return string.IsNullOrEmpty(entry.DisplayName) ? entry.Identifier : entry.DisplayName;
    }
}
