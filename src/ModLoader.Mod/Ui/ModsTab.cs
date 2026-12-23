using ModLoader.Core;
using UnityEngine;

namespace ModLoader.Mod.Ui;

/// <summary>Lists the mods, with a switch for right now and one for the next launch.</summary>
internal sealed class ModsTab(SavedChoices savedChoices)
{
    private const float ModHeight = 64;
    private const float SwitchWidth = 150;

    private readonly ScrollArea _list = new();
    private List<ModRow> _rows = [];

    /// <summary>Reads the mods again. This opens files, so don't call it every frame.</summary>
    public void Refresh()
    {
        _rows = savedChoices.ReadCatalog();
    }

    public void Draw(Rect area)
    {
        DrawButtons(new Rect(area.x, area.y, area.width, Controls.RowHeight));

        float listTop = area.y + Controls.RowHeight + Controls.Gap;
        var listArea = new Rect(area.x, listTop, area.width, area.yMax - listTop);
        float rowWidth = area.width - ScrollArea.BarWidth;

        _list.Begin(listArea, _rows.Count * (ModHeight + Controls.Gap));
        float top = 0;
        foreach (ModRow row in _rows)
        {
            DrawMod(new Rect(0, top, rowWidth, ModHeight), row);
            top += ModHeight + Controls.Gap;
        }

        _list.End();
    }

    private void DrawButtons(Rect area)
    {
        const float ButtonWidth = 160;
        if (Controls.Button(new Rect(area.x, area.y, ButtonWidth, area.height), "Disable all"))
        {
            savedChoices.DisableAll();
        }

        var restoreArea = new Rect(area.x + ButtonWidth + Controls.Gap, area.y, ButtonWidth, area.height);
        bool canRestore = savedChoices.Choices.Previous != null;
        if (Controls.Button(restoreArea, "Restore previous", canRestore))
        {
            savedChoices.RestorePrevious();
        }

        if (savedChoices.Choices.Pending.Count > 0)
        {
            float textLeft = restoreArea.xMax + (2 * Controls.Gap);
            var textArea = new Rect(textLeft, area.y, area.xMax - textLeft, area.height);
            Controls.Text(textArea, "Restart the game to apply your changes.", Controls.WarningColor);
        }
    }

    private void DrawMod(Rect area, ModRow row)
    {
        Controls.Fill(area, Controls.RowColor);

        float switchesLeft = area.xMax - (2 * (SwitchWidth + Controls.Gap));
        float textWidth = switchesLeft - area.x - (2 * Controls.Gap);
        string title = $"{row.Info.Name} {row.Info.Version}  by {row.Info.Author}";
        (string status, Color statusColor) = DescribeStatus(row);

        Controls.Text(new Rect(area.x + Controls.Gap, area.y + 6, textWidth, 24), title, Controls.TextColor);
        Controls.Text(new Rect(area.x + Controls.Gap, area.y + 32, textWidth, 24), status, statusColor);

        float switchTop = area.y + ((area.height - Controls.RowHeight) / 2);
        DrawLiveSwitch(new Rect(switchesLeft, switchTop, SwitchWidth, Controls.RowHeight), row.LiveToggle);

        float nextLaunchLeft = switchesLeft + SwitchWidth + Controls.Gap;
        DrawNextLaunchSwitch(new Rect(nextLaunchLeft, switchTop, SwitchWidth, Controls.RowHeight), row.File);
    }

    private static void DrawLiveSwitch(Rect area, LiveToggle? toggle)
    {
        if (toggle == null)
        {
            return;
        }

        bool isOn = toggle.IsOn();
        if (Controls.Button(area, $"Now: {OnOrOff(isOn)}", toggle.CanToggleNow(), isOn))
        {
            toggle.Set(!isOn);
        }
    }

    private void DrawNextLaunchSwitch(Rect area, ModFile? file)
    {
        if (file == null || file.State == ModFileState.Conflict)
        {
            return;
        }

        bool isOn = savedChoices.Choices.IsWantedOn(file);
        if (Controls.Button(area, $"Next launch: {OnOrOff(isOn)}", isSelected: isOn))
        {
            savedChoices.SetWanted(file, !isOn);
        }
    }

    private (string Text, Color Color) DescribeStatus(ModRow row)
    {
        if (row.LiveToggle?.Error != null)
        {
            return ($"The mod reported an error: {row.LiveToggle.Error}", Controls.ErrorColor);
        }

        // Before the pending check, because the player has to fix these before a restart can help.
        if (row.Status == ModStatus.Conflict)
        {
            return ("Both .dll and .dll.disabled exist. Remove one.", Controls.ErrorColor);
        }

        if (row.File != null && savedChoices.RenameErrors.TryGetValue(row.File.Name, out string? renameError))
        {
            return ($"Could not rename the file: {renameError}", Controls.ErrorColor);
        }

        if (row.File != null && savedChoices.Choices.Pending.ContainsKey(row.File.Name))
        {
            return ("Needs restart", Controls.WarningColor);
        }

        return row.Status switch
        {
            ModStatus.Off => ("Off", Controls.FaintColor),
            ModStatus.FailedToLoad => ("Failed to load. See the Log tab.", Controls.ErrorColor),
            _ => (DescribeRunning(row), Controls.GoodColor),
        };
    }

    private static string DescribeRunning(ModRow row)
    {
        if (row.File == null)
        {
            return "Running. Can't be turned off here.";
        }

        return row.LiveToggle == null ? "Running" : "Running, can be switched live";
    }

    private static string OnOrOff(bool isOn)
    {
        return isOn ? "on" : "off";
    }
}
