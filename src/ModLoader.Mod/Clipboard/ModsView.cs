using ModLoader.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ModLoader.Mod.Clipboard;

/// <summary>Lists the mods, with a check box for right now and one for the next launch.</summary>
internal sealed class ModsView(SavedChoices savedChoices, ScoreBlock scoreBlock, UpdateCheck updateCheck) : IView
{
    private const float SmallestModHeight = 88;
    private const float SpaceBetweenMods = 36;
    private const float SwitchWidth = 260;
    private const float TextWidth = ModPage.Width - SwitchWidth - 10;

    private List<ModRow> _rows = [];
    private string _shownState = "";
    private bool _hasChanged;

    public string Name => "Mods";

    public void Build(ModPage page)
    {
        // This opens every mod file, which is why it isn't done in IsOutOfDate.
        _rows = savedChoices.ReadCatalog();
        _hasChanged = false;

        AddButtons(page);
        AddUpdateNotice(page);
        float top = 0;
        foreach (ModRow row in _rows)
        {
            if (top > 0)
            {
                page.Parts.Line(page.List, new Rect(0, top - (SpaceBetweenMods / 2), ModPage.Width, 2));
            }

            top += AddMod(page, row, top) + SpaceBetweenMods;
        }

        page.SetListHeight(top);

        // Last, because reading a broken mod's switch above can set an error.
        _shownState = DescribeAll();
    }

    public bool IsOutOfDate()
    {
        // Mods can also switch or lock themselves, for example while a shell is in flight.
        return _hasChanged || DescribeAll() != _shownState;
    }

    private void AddButtons(ModPage page)
    {
        const float ButtonWidth = 270;
        page.Parts.Button(page.Tools, new Rect(0, 0, ButtonWidth, Parts.RowHeight), "Disable all", () =>
        {
            savedChoices.DisableAll();
            _hasChanged = true;
        });

        var restoreArea = new Rect(ButtonWidth + 10, 0, ButtonWidth, Parts.RowHeight);
        Button restore = page.Parts.Button(page.Tools, restoreArea, "Restore previous", () =>
        {
            savedChoices.RestorePrevious();
            _hasChanged = true;
        });
        restore.interactable = savedChoices.Choices.Previous != null;

        (string message, Tone tone) = ScoreText.Describe(
            scoreBlock.Works,
            ScoreBlock.AreModsRunning,
            scoreBlock.IsRunModded,
            needsRestart: savedChoices.Choices.Pending.Count > 0);
        page.ShowMessage(message, tone);
    }

    // At the top, because ModLoader itself is at the end of the list.
    private void AddUpdateNotice(ModPage page)
    {
        if (updateCheck.NewerVersion != null)
        {
            const float Left = 490;
            var area = new Rect(Left, 0, ModPage.Width - Left, Parts.RowHeight);
            page.Parts.Label(page.Notice, area, $"Update to {updateCheck.NewerVersion}", Tone.Warning, Parts.SmallTextSize);
        }
    }

    /// <summary>Returns the height of the mod's part of the list. A long status takes more lines.</summary>
    private float AddMod(ModPage page, ModRow row, float top)
    {
        const float LineHeight = 26;
        (string status, Tone tone) = ModStatusText.Describe(StateOf(row));

        var titleArea = new Rect(0, top, TextWidth, 32);
        var authorArea = new Rect(0, top + 30, TextWidth, LineHeight);
        const float StatusTop = 30 + LineHeight;
        page.Parts.Label(page.List, titleArea, $"{row.Info.Name} {row.Info.Version}");
        page.Parts.Label(page.List, authorArea, $"by {row.Info.Author}", Tone.Faint, Parts.SmallTextSize);
        var statusCorner = new Vector2(0, top + StatusTop);
        float statusHeight = page.Parts.Paragraph(page.List, statusCorner, TextWidth, status, tone, Parts.SmallTextSize);

        const float SwitchLeft = ModPage.Width - SwitchWidth;
        AddNextLaunchSwitch(page, new Rect(SwitchLeft, top, SwitchWidth, Parts.RowHeight), row.File);
        AddLiveSwitch(page, new Rect(SwitchLeft, top + Parts.RowHeight, SwitchWidth, Parts.RowHeight), row.LiveToggle);
        return Mathf.Max(SmallestModHeight, StatusTop + statusHeight);
    }

    private void AddNextLaunchSwitch(ModPage page, Rect area, ModFile? file)
    {
        if (file == null || file.State == ModFileState.Conflict)
        {
            return;
        }

        page.Parts.CheckBox(page.List, area, "Next launch", savedChoices.Choices.IsWantedOn(file), isOn =>
        {
            savedChoices.SetWanted(file, isOn);
            _hasChanged = true;
        });
    }

    private void AddLiveSwitch(ModPage page, Rect area, LiveToggle? liveToggle)
    {
        if (liveToggle == null)
        {
            return;
        }

        Toggle checkBox = page.Parts.CheckBox(page.List, area, "Now", liveToggle.IsOn(), isOn =>
        {
            // The mod can refuse, so build the list again to show what really happened.
            liveToggle.Set(isOn);
            _hasChanged = true;
        });
        checkBox.interactable = liveToggle.CanToggleNow();
    }

    private ModState StateOf(ModRow row)
    {
        string? renameError = null;
        bool isPending = false;
        if (row.File != null)
        {
            savedChoices.RenameErrors.TryGetValue(row.File.Name, out renameError);
            isPending = savedChoices.Choices.Pending.ContainsKey(row.File.Name);
        }

        return new ModState(
            row.Status,
            CanSwitchNextLaunch: row.File != null,
            CanSwitchLive: row.LiveToggle != null,
            isPending,
            IsLocked: row.LiveToggle != null && !row.LiveToggle.CanToggleNow(),
            ModReason.CannotToggle(row.Melon),
            ModReason.Inactive(row.Melon),
            row.LiveToggle?.Error,
            renameError,
            row.Melon is ModLoaderMelon ? updateCheck.NewerVersion : null);
    }

    // Everything on the page that can change by itself, as one text that is easy to compare.
    private string DescribeAll()
    {
        var states = new List<string> { $"{scoreBlock.IsRunModded}" };
        foreach (ModRow row in _rows)
        {
            states.Add($"{StateOf(row)} {row.LiveToggle?.IsOn()} {row.LiveToggle?.CanToggleNow()}");
        }

        return string.Join('\n', states);
    }
}
