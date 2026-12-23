using UnityEngine;

namespace ModLoader.Mod.Ui;

/// <summary>
/// A one-line text box that types at the end of the text. Replaces GUI.TextField, which the game build leaves out.
/// </summary>
internal sealed class TextBox(string startText)
{
    public string Text { get; private set; } = startText;

    /// <summary>Returns true when the player finishes with Enter or by clicking somewhere else.</summary>
    public bool Draw(Rect area)
    {
        bool isFinished = HandleEvent(area);
        Controls.Fill(area, Color.black);
        Controls.Text(new Rect(area.x + 6, area.y, area.width - 12, area.height), Text + "_", Controls.TextColor);
        return isFinished;
    }

    private bool HandleEvent(Rect area)
    {
        Event current = Event.current;
        if (current.type == EventType.MouseDown)
        {
            return !area.Contains(current.mousePosition);
        }

        if (current.type != EventType.KeyDown)
        {
            return false;
        }

        if (current.keyCode is KeyCode.Return or KeyCode.KeypadEnter)
        {
            current.Use();
            return true;
        }

        if (current.keyCode == KeyCode.Backspace)
        {
            Text = Text.Length > 0 ? Text[..^1] : Text;
        }
        else if (!char.IsControl(current.character))
        {
            // Unity sends the key and the typed character as two events. Only the second has a character.
            Text += current.character;
        }

        current.Use();
        return false;
    }
}
