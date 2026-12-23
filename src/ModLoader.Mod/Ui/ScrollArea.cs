using UnityEngine;

namespace ModLoader.Mod.Ui;

/// <summary>A scrolling region. Replaces GUI.BeginScrollView, which the game build leaves out.</summary>
internal sealed class ScrollArea
{
    public const float BarWidth = 12;

    private const float PixelsPerWheelStep = 20;
    private const float SmallestThumb = 24;

    private float _offset;
    private float _largestOffset;
    private bool _isDraggingBar;

    public bool IsAtBottom => _offset >= _largestOffset - 1;

    /// <summary>Starts the region. Draw the content from (0, 0), then call <see cref="End"/>.</summary>
    public void Begin(Rect area, float contentHeight)
    {
        _largestOffset = Mathf.Max(0, contentHeight - area.height);
        FollowMouse(area, contentHeight);
        _offset = Mathf.Clamp(_offset, 0, _largestOffset);

        if (_largestOffset > 0)
        {
            DrawBar(area, contentHeight);
        }

        // The outer group cuts off whatever is outside the area, and Unity ignores clicks there too. The inner group
        // moves the content.
        float contentWidth = area.width - BarWidth;
        GUI.BeginGroup(new Rect(area.x, area.y, contentWidth, area.height));
        GUI.BeginGroup(new Rect(0, -_offset, contentWidth, Mathf.Max(contentHeight, area.height)));
    }

    // Not static, so that callers read as list.Begin(...) and list.End().
#pragma warning disable CA1822
    public void End()
#pragma warning restore CA1822
    {
        GUI.EndGroup();
        GUI.EndGroup();
    }

    public void ScrollToTop()
    {
        _offset = 0;
    }

    /// <summary>Call this before <see cref="Begin"/>, which limits the position to the end of the content.</summary>
    public void ScrollToBottom()
    {
        _offset = float.MaxValue;
    }

    private void FollowMouse(Rect area, float contentHeight)
    {
        Event current = Event.current;
        if (current.type == EventType.ScrollWheel && area.Contains(current.mousePosition))
        {
            _offset += current.delta.y * PixelsPerWheelStep;
            current.Use();
            return;
        }

        var bar = new Rect(area.xMax - BarWidth, area.y, BarWidth, area.height);
        if (current.type == EventType.MouseDown && bar.Contains(current.mousePosition))
        {
            _isDraggingBar = true;
        }

        // The button may come up outside the panel, where we get the raw event only.
        if (current.rawType == EventType.MouseUp)
        {
            _isDraggingBar = false;
        }

        bool isMouseMoving = current.type is EventType.MouseDown or EventType.MouseDrag;
        if (_isDraggingBar && isMouseMoving)
        {
            // Puts the middle of the visible part where the mouse is.
            float fraction = (current.mousePosition.y - area.y) / area.height;
            _offset = (fraction * contentHeight) - (area.height / 2);
            current.Use();
        }
    }

    private void DrawBar(Rect area, float contentHeight)
    {
        float thumbHeight = Mathf.Max(SmallestThumb, area.height * area.height / contentHeight);
        float thumbTop = area.y + ((area.height - thumbHeight) * _offset / _largestOffset);

        Controls.Fill(new Rect(area.xMax - BarWidth + 4, area.y, BarWidth - 4, area.height), Controls.RowColor);
        Controls.Fill(
            new Rect(area.xMax - BarWidth + 4, thumbTop, BarWidth - 4, thumbHeight), Controls.ButtonHoverColor);
    }
}
