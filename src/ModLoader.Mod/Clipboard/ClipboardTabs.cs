using MelonLoader;
using ModLoader.Core;
using UnityEngine;

namespace ModLoader.Mod.Clipboard;

/// <summary>Keeps a Mods tab on each of the game's settings pages.</summary>
internal sealed class ClipboardTabs(
    SavedChoices savedChoices,
    ScoreBlock scoreBlock,
    UpdateCheck updateCheck,
    LogBuffer logBuffer,
    MelonLogger.Instance logger)
{
    private readonly List<ClipboardTab> _tabs = [];

    /// <summary>Call this after a scene loads, because that can bring new settings pages or remove old ones.</summary>
    public void AddMissing()
    {
        _tabs.RemoveAll(tab => !tab.Exists);
        foreach (Transform settingsPage in ClipboardFinder.FindSettingsPages())
        {
            if (!ClipboardTab.HasTab(settingsPage))
            {
                Add(settingsPage);
            }
        }
    }

    /// <summary>Call this every frame.</summary>
    public void Update()
    {
        foreach (ClipboardTab tab in _tabs)
        {
            if (tab.Exists)
            {
                tab.Update();
            }
        }
    }

    /// <summary>The tab the player is looking at, or null.</summary>
    public ClipboardTab? FindVisible()
    {
        return _tabs.Find(tab => tab.IsVisible);
    }

    private void Add(Transform settingsPage)
    {
        List<IView> views = [new ModsView(savedChoices, scoreBlock, updateCheck), new SettingsView(logger), new LogView(logBuffer)];
        try
        {
            _tabs.Add(ClipboardTab.Add(settingsPage, views));
        }
#pragma warning disable CA1031 // After a game update anything could be missing. The game's own settings must still work.
        catch (Exception error)
#pragma warning restore CA1031
        {
            logger.Error($"Could not add the Mods tab to a settings page. The game may have changed: {error}");
        }
    }
}
