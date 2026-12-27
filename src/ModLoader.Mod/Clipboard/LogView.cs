using Il2CppTMPro;
using ModLoader.Core;
using UnityEngine;

namespace ModLoader.Mod.Clipboard;

/// <summary>Shows the newest log lines, for every mod or just one.</summary>
internal sealed class LogView(LogBuffer buffer) : IView
{
    private const float LetterSize = 16;

    // Unity can't draw a text with more than about 16,000 letters.
    private const int LongestLine = 2000;

    // Null shows every source.
    private string? _source;
    private bool _hasNewSource = true;
    private long _shownChangeCount;

    public string Name => "Log";

    public void Build(ModPage page)
    {
        // Keep following new lines, unless the player scrolled up to read.
        bool shouldFollow = _hasNewSource || _shownChangeCount == 0 || page.IsAtBottom;
        _shownChangeCount = buffer.ChangeCount;
        _hasNewSource = false;

        AddSourcePicker(page);
        float top = 0;
        foreach (LogLine line in buffer.GetLines(_source))
        {
            top += AddLine(page, line, top);
        }

        page.SetListHeight(top);
        if (shouldFollow)
        {
            page.ScrollToBottom();
        }
    }

    public bool IsOutOfDate() => _hasNewSource || buffer.ChangeCount != _shownChangeCount;

    private void AddSourcePicker(ModPage page)
    {
        IReadOnlyList<string> sources = buffer.GetSources();
        var choices = new List<string> { "Everything" };
        choices.AddRange(sources);

        // A source disappears when its last line drops out of the buffer. Then this goes back to "Everything".
        int selected = _source == null ? 0 : Math.Max(0, choices.IndexOf(_source));
        _source = selected == 0 ? null : _source;

        var area = new Rect(0, 0, ModPage.Width, Parts.RowHeight);
        page.Parts.Picker(page.Tools, area, "Show lines from", choices, selected, index =>
        {
            _source = index == 0 ? null : choices[index];
            _hasNewSource = true;
        });
    }

    /// <summary>Returns the height of the line, which is more than one row if it wraps.</summary>
    private static float AddLine(ModPage page, LogLine line, float top)
    {
        string text = $"{line.Time:HH:mm:ss} [{line.Source}] {line.Text}";
        if (text.Length > LongestLine)
        {
            text = text[..LongestLine] + "...";
        }

        TMP_Text label = page.Parts.Label(page.List, new Rect(0, top, ModPage.Width, 0), text, ToneOf(line.Level), LetterSize);
        label.enableWordWrapping = true;
        label.overflowMode = TextOverflowModes.Overflow;
        float height = label.GetPreferredValues(text, ModPage.Width, float.PositiveInfinity).y;
        Parts.Place(label.transform, new Rect(0, top, ModPage.Width, height));
        return height + 2;
    }

    private static Tone ToneOf(LogLevel level)
    {
        return level switch
        {
            LogLevel.Error => Tone.Error,
            LogLevel.Warning => Tone.Warning,
            _ => Tone.Normal,
        };
    }
}
