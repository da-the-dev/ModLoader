using Il2Cpp;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppKamgam.UGUIComponentsForSettings;
using Il2CppTMPro;
using ModLoader.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ModLoader.Mod.Clipboard;

/// <summary>
/// Makes labels, buttons, check boxes, arrow pickers and text boxes by copying the ones on the game's settings page, so
/// ours look the same. Areas are measured from the top left corner of the parent, with y pointing down.
/// </summary>
internal sealed class Parts
{
    public const float RowHeight = 40;
    public const float TextSize = 24;
    public const float SmallTextSize = 20;
    private const string NamePrefix = "ModLoader ";

    // An inactive object that holds one cleaned copy of each part. Unity doesn't run the scripts of inactive objects,
    // so the game's own code on the copies is removed before it can do anything.
    private readonly GameObject _templates;
    private readonly GameObject _button;
    private readonly GameObject _headline;
    private readonly GameObject _checkBox;
    private readonly GameObject _picker;
    private readonly GameObject _textBox;
    private readonly GameObject _label;
    private readonly GameObject _line;

    /// <param name="settingsPage">One of the pages from <see cref="ClipboardFinder"/>.</param>
    /// <param name="owner">The templates are kept here, and disappear with it.</param>
    public Parts(Transform settingsPage, Transform owner)
    {
        _templates = new GameObject("ModLoader templates");
        _templates.SetActive(false);
        _templates.transform.SetParent(owner, worldPositionStays: false);

        Transform content = Find(settingsPage, "ContentCtn");
        Transform options = Find(content, "Content (Game)/Scroll View/Viewport/Content/Layout");
        _button = CopyTemplate(Find(content, "ButtonSecondaryUGUI (close)"));
        _headline = CopyTemplate(Find(options, "HeadlineUGUI (Game)"));
        _checkBox = CopyTemplate(Find(options, "ToggleConsoleUGUI (Outline)"));
        _picker = CopyTemplate(Find(options, "OptionsButtonConsoleUGUI (PetType)"));
        _textBox = CopyTemplate(Find(options, "TextfieldConsoleUGUI (Username)"));
        _label = CopyTemplate(Find(options, "ToggleConsoleUGUI (Outline)/Label"));
        _line = CopyTemplate(Find(options, "HeadlineUGUI (Game)/RawImage"));
    }

    /// <summary>Like Transform.Find, but says what is missing. A game update can rename things.</summary>
    public static Transform Find(Transform parent, string path)
    {
        Transform found = parent.Find(path);
        if (found == null)
        {
            throw new InvalidOperationException($"The game's settings page has no '{path}' under '{parent.name}'.");
        }

        return found;
    }

    public TMP_Text Label(Transform parent, Rect area, string text, Tone tone = Tone.Normal, float size = TextSize)
    {
        TMP_Text label = Copy(_label, parent, area).GetComponent<TMP_Text>();
        label.enableAutoSizing = false;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Left;
        label.enableWordWrapping = false;
        label.overflowMode = TextOverflowModes.Ellipsis;

        // Otherwise a mod called "<b>" would change how the text looks.
        label.richText = false;
        SetText(label, text, tone);
        return label;
    }

    /// <summary>Text that continues on the next line when it is too long. Returns its height.</summary>
    public float Paragraph(Transform parent, Vector2 corner, float width, string text, Tone tone, float size)
    {
        TMP_Text label = Label(parent, new Rect(corner.x, corner.y, width, 0), text, tone, size);
        label.enableWordWrapping = true;
        label.overflowMode = TextOverflowModes.Overflow;
        float height = label.GetPreferredValues(text, width, float.PositiveInfinity).y;
        Place(label.transform, new Rect(corner.x, corner.y, width, height));
        return height;
    }

    public static void SetText(TMP_Text label, string text, Tone tone)
    {
        label.text = text;
        label.color = ColorOf(tone);

        // Thin colored letters are hard to read on the paper.
        bool isUrgent = tone is Tone.Warning or Tone.Error;
        label.fontStyle = isUrgent ? FontStyles.Bold : FontStyles.Normal;
    }

    public void Headline(Transform parent, Rect area, string text)
    {
        SetLabel(Copy(_headline, parent, area), text);
    }

    /// <summary>A thin line across the paper, fainter than the one under a headline.</summary>
    public void Line(Transform parent, Rect area)
    {
        RawImage line = Copy(_line, parent, area).GetComponent<RawImage>();
        Color color = line.color;
        color.a = 0.45f;
        line.color = color;
    }

    public Button Button(Transform parent, Rect area, string text, Action onClick)
    {
        GameObject copy = Copy(_button, parent, area);
        SetLabel(copy, text);

        // A new event, because the copied one still closes the settings page.
        Button button = copy.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(onClick);
        return button;
    }

    public Toggle CheckBox(Transform parent, Rect area, string text, bool isOn, Action<bool> onChange)
    {
        GameObject copy = Copy(_checkBox, parent, area);
        SetLabel(copy, text);

        Toggle toggle = copy.GetComponent<Toggle>();
        toggle.onValueChanged = new Toggle.ToggleEvent();
        toggle.SetIsOnWithoutNotify(isOn);

        // The value that arrives here is always true, whatever the box shows, so ask the box itself.
        Action<bool> onClick = _ => onChange(toggle.isOn);
        toggle.onValueChanged.AddListener(onClick);
        return toggle;
    }

    /// <summary>A value between two arrows.</summary>
    /// <param name="startsAgain">True goes from the last choice to the first. False stops there.</param>
    public void Picker(
        Transform parent,
        Rect area,
        string text,
        List<string> choices,
        int selected,
        bool startsAgain,
        Action<int> onChange)
    {
        GameObject copy = Copy(_picker, parent, area);
        SetLabel(copy, text);

        var gameList = new Il2CppSystem.Collections.Generic.List<string>();
        foreach (string choice in choices)
        {
            gameList.Add(choice);
        }

        OptionsButtonUGUI picker = copy.GetComponent<OptionsButtonUGUI>();
        picker.SetOptions(gameList.Cast<Il2CppSystem.Collections.Generic.IList<string>>());
        picker.SelectedIndex = selected;
        picker.Loop = startsAgain;
        picker.OnValueChanged = onChange;
    }

    /// <param name="onFinish">Called after Enter or a click somewhere else. Esc brings back the old text first.</param>
    public TMP_InputField TextBox(Transform parent, Rect area, string text, string value, Action<string> onFinish)
    {
        GameObject copy = Copy(_textBox, parent, area);
        SetLabel(copy, text);

        TMP_InputField box = copy.GetComponentInChildren<TMP_InputField>(includeInactive: true);
        box.contentType = TMP_InputField.ContentType.Standard;
        box.characterLimit = 0;
        box.SetTextWithoutNotify(value);
        box.onEndEdit.AddListener(onFinish);
        return box;
    }

    public static bool IsOurTextBox(TMP_InputField box)
    {
        // The box is inside the row that also has the label, and the row carries our name.
        Transform row = box.transform.parent;
        return row != null && row.name.StartsWith(NamePrefix, StringComparison.Ordinal);
    }

    /// <summary>Puts an object at a place in its parent, measured from the parent's top left corner.</summary>
    public static void Place(Transform item, Rect area)
    {
        RectTransform rect = item.Cast<RectTransform>();
        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.sizeDelta = area.size;
        rect.anchoredPosition = new Vector2(area.x, -area.y);
    }

    /// <summary>Removes every component of these types, also from children.</summary>
    public static void RemoveComponents(GameObject item, params Il2CppSystem.Type[] types)
    {
        foreach (Il2CppSystem.Type type in types)
        {
            Il2CppReferenceArray<Component> components = item.GetComponentsInChildren(type, includeInactive: true);
            foreach (Component component in components)
            {
                // Not Destroy, which waits for the end of the frame. By then the component could have started.
                UnityEngine.Object.DestroyImmediate(component);
            }
        }
    }

    private static GameObject Copy(GameObject template, Transform parent, Rect area)
    {
        GameObject copy = UnityEngine.Object.Instantiate(template, parent, worldPositionStays: false);
        copy.name = template.name;
        copy.SetActive(true);
        Place(copy.transform, area);
        return copy;
    }

    private GameObject CopyTemplate(Transform source)
    {
        GameObject copy = UnityEngine.Object.Instantiate(source.gameObject, _templates.transform, worldPositionStays: false);
        copy.name = NamePrefix + source.name;

        // These connect the part to one of the game's own settings, or to the leaderboard name. The resolvers come
        // first because Unity won't remove a component that another one still needs.
        RemoveComponents(
            copy,
            Il2CppType.Of<StaticLocalisedText>(),
            Il2CppType.Of<Il2CppKamgam.SettingsGenerator.ToggleUGUIResolver>(),
            Il2CppType.Of<Il2CppKamgam.SettingsGenerator.OptionsButtonUGUIResolver>(),
            Il2CppType.Of<ToggleUGUI>(),
            Il2CppType.Of<InputFieldHelper>(),
            Il2CppType.Of<UILeaderboardUsernameSetting>(),
            Il2CppType.Of<UILeaderboardOptOutListener>(),
            Il2CppType.Of<TextfieldUGUI>(),
            Il2CppType.Of<AutoNavigationOverrides>());

        foreach (TMP_InputField box in copy.GetComponentsInChildren<TMP_InputField>(includeInactive: true))
        {
            box.onSelect = new TMP_InputField.SelectionEvent();
            box.onDeselect = new TMP_InputField.SelectionEvent();
            box.onValueChanged = new TMP_InputField.OnChangeEvent();
            box.onSubmit = new TMP_InputField.SubmitEvent();
            box.onEndEdit = new TMP_InputField.SubmitEvent();
        }

        return copy;
    }

    // Each part names its text differently. A picker or text box has a second text for the value.
    private static void SetLabel(GameObject part, string text)
    {
        foreach (string name in new[] { "Label", "TextTf", "Text (TMP)" })
        {
            Transform label = part.transform.Find(name);
            if (label != null)
            {
                TMP_Text labelText = label.GetComponent<TMP_Text>();
                labelText.richText = false;

                // Shrink a long name to fit on one line.
                labelText.enableWordWrapping = false;
                labelText.overflowMode = TextOverflowModes.Ellipsis;
                labelText.fontSizeMin = 14;
                labelText.fontSizeMax = labelText.fontSize;
                labelText.enableAutoSizing = true;

                // Lets a click on the text count as a click on the part.
                labelText.raycastTarget = true;
                labelText.text = text;
                return;
            }
        }
    }

    // Dark enough to read on paper.
    private static Color ColorOf(Tone tone)
    {
        return tone switch
        {
            Tone.Faint => new Color(0.25f, 0.21f, 0.19f),
            Tone.Good => new Color(0.03f, 0.22f, 0.05f),
            Tone.Warning => new Color(0.45f, 0.16f, 0.00f),
            Tone.Error => new Color(0.50f, 0.02f, 0.02f),
            _ => new Color(0.08f, 0.07f, 0.07f),
        };
    }
}
