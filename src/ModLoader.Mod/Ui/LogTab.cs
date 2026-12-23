using ModLoader.Core;
using UnityEngine;

namespace ModLoader.Mod.Ui;

/// <summary>Shows the newest log lines, for every mod or just one.</summary>
internal sealed class LogTab(LogBuffer buffer)
{
    private const float ArrowWidth = 30;

    private readonly ScrollArea _list = new();
    private readonly List<DrawnLine> _lines = [];

    // Null shows every source.
    private string? _source;
    private float _contentHeight;

    // What _lines was made from. Measuring text is slow, so it's only done again when one of these changes.
    private long _shownChangeCount = -1;
    private float _shownWidth;

    public void Draw(Rect area)
    {
        DrawFilter(new Rect(area.x, area.y, area.width, Controls.RowHeight));

        float listTop = area.y + Controls.RowHeight + Controls.Gap;
        var listArea = new Rect(area.x, listTop, area.width, area.yMax - listTop);
        RefreshIfChanged(area.width - ScrollArea.BarWidth);

        _list.Begin(listArea, _contentHeight);
        foreach (DrawnLine line in _lines)
        {
            Controls.WrappedText(line.Area, line.Text, line.Color);
        }

        _list.End();
    }

    private void DrawFilter(Rect area)
    {
        if (Controls.Button(new Rect(area.x, area.y, ArrowWidth, area.height), "<"))
        {
            SelectSource(step: -1);
        }

        if (Controls.Button(new Rect(area.x + ArrowWidth + Controls.Gap, area.y, ArrowWidth, area.height), ">"))
        {
            SelectSource(step: 1);
        }

        float nameLeft = area.x + (2 * (ArrowWidth + Controls.Gap));
        var nameArea = new Rect(nameLeft, area.y, area.xMax - nameLeft, area.height);
        Controls.Text(nameArea, _source ?? "Everything", Controls.TextColor);
    }

    private void SelectSource(int step)
    {
        // Position 0 is "Everything", and the sources follow it.
        var choices = new List<string?> { null };
        choices.AddRange(buffer.GetSources());

        // A source disappears when its last line drops out of the buffer. Then this starts from "Everything".
        int current = Math.Max(0, choices.IndexOf(_source));
        int next = (current + step + choices.Count) % choices.Count;

        _source = choices[next];
        _shownChangeCount = -1;
        _list.ScrollToBottom();
    }

    private void RefreshIfChanged(float width)
    {
        long changeCount = buffer.ChangeCount;

        // Unity asks for the layout first and draws in a second pass, so changing lines only here is safe.
        bool isUpToDate = changeCount == _shownChangeCount && Mathf.Approximately(width, _shownWidth);
        if (isUpToDate || Event.current.type != EventType.Layout)
        {
            return;
        }

        // Keep following new lines, unless the player scrolled up to read.
        if (_list.IsAtBottom)
        {
            _list.ScrollToBottom();
        }

        _shownChangeCount = changeCount;
        _shownWidth = width;
        _lines.Clear();
        _contentHeight = 0;

        foreach (LogLine line in buffer.GetLines(_source))
        {
            string text = $"{line.Time:HH:mm:ss}  [{line.Source}]  {line.Text}";
            float height = Controls.WrappedHeight(text, width);
            _lines.Add(new DrawnLine(new Rect(0, _contentHeight, width, height), text, ColorOf(line.Level)));
            _contentHeight += height;
        }
    }

    private static Color ColorOf(LogLevel level)
    {
        return level switch
        {
            LogLevel.Error => Controls.ErrorColor,
            LogLevel.Warning => Controls.WarningColor,
            _ => Controls.TextColor,
        };
    }

    private sealed record DrawnLine(Rect Area, string Text, Color Color);
}
