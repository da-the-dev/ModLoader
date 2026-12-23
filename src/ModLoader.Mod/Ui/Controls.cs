using UnityEngine;

namespace ModLoader.Mod.Ui;

/// <summary>
/// The panel's basic drawing calls. GUILayout, GUI.TextField and GUI.BeginScrollView are missing from this game,
/// so everything here uses plain rectangles. See also <see cref="ScrollArea"/> and <see cref="TextBox"/>.
/// </summary>
internal static class Controls
{
    public const float RowHeight = 30;
    public const float Gap = 8;

    public static readonly Color PanelColor = new(0.09f, 0.10f, 0.11f, 0.97f);
    public static readonly Color RowColor = new(0.15f, 0.16f, 0.18f, 1);
    public static readonly Color ButtonColor = new(0.25f, 0.28f, 0.32f, 1);
    public static readonly Color ButtonHoverColor = new(0.34f, 0.38f, 0.43f, 1);
    public static readonly Color SelectedColor = new(0.55f, 0.38f, 0.14f, 1);
    public static readonly Color TextColor = new(0.92f, 0.91f, 0.88f, 1);
    public static readonly Color FaintColor = new(0.62f, 0.63f, 0.64f, 1);
    public static readonly Color GoodColor = new(0.55f, 0.82f, 0.50f, 1);
    public static readonly Color WarningColor = new(0.95f, 0.75f, 0.35f, 1);
    public static readonly Color ErrorColor = new(0.96f, 0.48f, 0.42f, 1);

    private static GUIStyle? _textStyle;
    private static GUIStyle? _wrappedTextStyle;
    private static GUIStyle? _titleStyle;
    private static GUIStyle? _buttonStyle;

    // The button the mouse went down on. The label is empty when there is none.
    private static Rect _pressedArea;
    private static string _pressedLabel = "";

    /// <summary>Called with the label and area of each button. The in-game tests use it to find buttons.</summary>
    public static Action<string, Rect>? ButtonDrawn { get; set; }

    public static void Fill(Rect area, Color color)
    {
        Color previousColor = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = previousColor;
    }

    public static void Text(Rect area, string text, Color color)
    {
        _textStyle ??= CreateStyle(fontSize: 15, TextAnchor.MiddleLeft);
        Draw(area, text, _textStyle, color);
    }

    public static void Title(Rect area, string text)
    {
        _titleStyle ??= CreateStyle(fontSize: 20, TextAnchor.MiddleLeft);
        Draw(area, text, _titleStyle, TextColor);
    }

    /// <summary>Draws text over as many lines as it needs. Get the height from <see cref="WrappedHeight"/>.</summary>
    public static void WrappedText(Rect area, string text, Color color)
    {
        Draw(area, text, WrappedTextStyle(), color);
    }

    public static float WrappedHeight(string text, float width)
    {
        GUIStyle style = WrappedTextStyle();
        style.font = PanelFont.Get();
        return style.CalcHeight(new GUIContent(text), width);
    }

    /// <summary>Returns true in the frame the player clicks it.</summary>
    public static bool Button(Rect area, string label, bool isEnabled = true, bool isSelected = false)
    {
        Fill(area, ButtonFill(area, isEnabled, isSelected));
        ButtonDrawn?.Invoke(label, area);

        _buttonStyle ??= CreateStyle(fontSize: 15, TextAnchor.MiddleCenter);
        Draw(area, label, _buttonStyle, isEnabled ? TextColor : FaintColor);
        return isEnabled && WasClicked(area, label);
    }

    // GUI.Button exists in this game, but with several buttons on screen it never reports a click.
    // A click is a press and a release on the same button, so sliding off a button cancels it.
    private static bool WasClicked(Rect area, string label)
    {
        Event current = Event.current;
        if (current.type == EventType.MouseDown && area.Contains(current.mousePosition))
        {
            _pressedArea = area;
            _pressedLabel = label;
            current.Use();
            return false;
        }

        bool isPressedButton = _pressedLabel == label && _pressedArea == area;
        if (current.type != EventType.MouseUp || !isPressedButton)
        {
            return false;
        }

        _pressedLabel = "";
        current.Use();
        return area.Contains(current.mousePosition);
    }

    private static Color ButtonFill(Rect area, bool isEnabled, bool isSelected)
    {
        if (isSelected)
        {
            return SelectedColor;
        }

        if (!isEnabled)
        {
            return RowColor;
        }

        return area.Contains(Event.current.mousePosition) ? ButtonHoverColor : ButtonColor;
    }

    private static void Draw(Rect area, string text, GUIStyle style, Color color)
    {
        style.normal.textColor = color;
        style.font = PanelFont.Get();
        GUI.Label(area, text, style);
    }

    private static GUIStyle WrappedTextStyle()
    {
        _wrappedTextStyle ??= CreateStyle(fontSize: 14, TextAnchor.UpperLeft);
        _wrappedTextStyle.wordWrap = true;
        return _wrappedTextStyle;
    }

    // GUIStyle's copy constructor is missing from the game build, so start from an empty style. Rich text stays off
    // because mod names and log lines may contain angle brackets.
    private static GUIStyle CreateStyle(int fontSize, TextAnchor alignment)
    {
        return new GUIStyle
        {
            fontSize = fontSize,
            alignment = alignment,
            clipping = TextClipping.Clip,
            richText = false,
        };
    }
}
