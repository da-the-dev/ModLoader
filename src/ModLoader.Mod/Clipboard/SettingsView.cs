using Il2CppTMPro;
using MelonLoader;
using ModLoader.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ModLoader.Mod.Clipboard;

/// <summary>Edits the settings that mods keep in MelonPreferences. Every change is saved at once.</summary>
internal sealed class SettingsView(MelonLogger.Instance logger) : IView
{
    private const float LineHeight = Parts.RowHeight + 10;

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

            page.Parts.Headline(page.List, new Rect(0, top, ModPage.Width, Parts.RowHeight), NameOf(category));
            top += LineHeight;
            foreach (MelonPreferences_Entry entry in entries)
            {
                AddEntry(page, new Rect(0, top, ModPage.Width, Parts.RowHeight), entry);
                top += LineHeight;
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
        if (type == typeof(bool))
        {
            AddCheckBox(page, area, entry);
        }
        else if (type.IsEnum && !type.IsDefined(typeof(FlagsAttribute), inherit: false))
        {
            AddPicker(page, area, entry, type);
        }
        else
        {
            // Includes [Flags] enums, which are typed as "Read, Write".
            AddTextBox(page, area, entry, type);
        }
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

    private void AddPicker(ModPage page, Rect area, MelonPreferences_Entry entry, Type type)
    {
        // Some enums have two names for one value. Keeping both would show the same choice twice.
        List<object> values = Enum.GetValues(type).Cast<object>().Distinct().ToList();
        List<string> names = values.ConvertAll(SettingText.Format);
        int selected = Math.Max(0, values.IndexOf(entry.BoxedValue));
        page.Parts.Picker(page.List, area, NameOf(entry), names, selected, index => Change(page, entry, values[index]));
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
