using MelonLoader;
using ModLoader.Core;
using UnityEngine;

namespace ModLoader.Mod.Ui;

internal enum PanelTab
{
    Mods,
    Settings,
    Log,
}

/// <summary>The window with the three tabs.</summary>
internal sealed class Panel(SavedChoices savedChoices, LogBuffer logBuffer, MelonLogger.Instance logger)
{
    // Everything is laid out for a screen this tall, then scaled to the real one.
    private const float DesignHeight = 1080;
    private const float Width = 1000;
    private const float Height = 720;
    private const float Margin = 20;

    private readonly InputGuard _inputGuard = new();
    private readonly ModsTab _modsTab = new(savedChoices);
    private readonly SettingsTab _settingsTab = new(logger);
    private readonly LogTab _logTab = new(logBuffer);

    public bool IsOpen { get; private set; }

    public PanelTab CurrentTab { get; private set; }

    public bool IsTyping => _settingsTab.IsTyping;

    /// <summary>Why the last settings change was refused, or empty.</summary>
    public string SettingsRejection => _settingsTab.Rejection;

    public void Toggle()
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    public void Open()
    {
        _modsTab.Refresh();
        _inputGuard.Activate();
        IsOpen = true;
    }

    public void Close()
    {
        IsOpen = false;
        _settingsTab.FinishTyping();
        _inputGuard.Release();
    }

    /// <summary>Call this once per frame.</summary>
    public void Update()
    {
        if (IsOpen)
        {
            _inputGuard.KeepActive();
        }
    }

    /// <summary>Call this from OnGUI, which Unity runs several times per frame.</summary>
    public void Draw()
    {
        if (!IsOpen)
        {
            return;
        }

        try
        {
            DrawWindow();
        }
#pragma warning disable CA1031 // Whatever went wrong, the player must get the mouse and keyboard back.
        catch (Exception error)
#pragma warning restore CA1031
        {
            logger.Error($"The panel closed because drawing it failed: {error}");
            Close();
        }
    }

    private void DrawWindow()
    {
        float scale = Screen.height / DesignHeight;
        Matrix4x4 previousMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));

        // Lower numbers are drawn on top.
        GUI.depth = -1000;

        float left = ((Screen.width / scale) - Width) / 2;
        float top = (DesignHeight - Height) / 2;
        Controls.Fill(new Rect(left, top, Width, Height), Controls.PanelColor);
        DrawContent(new Rect(left + Margin, top + Margin, Width - (2 * Margin), Height - (2 * Margin)));

        GUI.matrix = previousMatrix;
    }

    private void DrawContent(Rect area)
    {
        DrawHeader(new Rect(area.x, area.y, area.width, Controls.RowHeight));

        float tabTop = area.y + Controls.RowHeight + (2 * Controls.Gap);
        var tabArea = new Rect(area.x, tabTop, area.width, area.yMax - tabTop);
        switch (CurrentTab)
        {
            case PanelTab.Settings:
                _settingsTab.Draw(tabArea);
                break;
            case PanelTab.Log:
                _logTab.Draw(tabArea);
                break;
            case PanelTab.Mods:
            default:
                _modsTab.Draw(tabArea);
                break;
        }
    }

    private void DrawHeader(Rect area)
    {
        const float TitleWidth = 160;
        const float TabWidth = 120;
        const float CloseWidth = 90;

        Controls.Title(new Rect(area.x, area.y, TitleWidth, area.height), "ModLoader");

        float left = area.x + TitleWidth;
        foreach (PanelTab tab in Enum.GetValues<PanelTab>())
        {
            if (Controls.Button(new Rect(left, area.y, TabWidth, area.height), $"{tab}", isSelected: tab == CurrentTab))
            {
                _settingsTab.FinishTyping();
                CurrentTab = tab;
            }

            left += TabWidth + Controls.Gap;
        }

        if (Controls.Button(new Rect(area.xMax - CloseWidth, area.y, CloseWidth, area.height), "Close"))
        {
            Close();
        }
    }
}
