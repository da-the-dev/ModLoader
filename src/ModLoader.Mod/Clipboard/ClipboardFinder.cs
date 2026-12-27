using Il2Cpp;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace ModLoader.Mod.Clipboard;

/// <summary>
/// Finds the game's settings pages. There are two: on the clipboard in the main menu, and on the one that Esc opens.
/// </summary>
internal static class ClipboardFinder
{
    /// <summary>This searches everything in memory, so only call it after a scene loads.</summary>
    public static List<Transform> FindSettingsPages()
    {
        var pages = new List<Transform>();
        foreach (UnityEngine.Object found in Resources.FindObjectsOfTypeAll(Il2CppType.Of<SettingsExitHandler>()))
        {
            Transform page = found.Cast<SettingsExitHandler>().transform;

            // Prefabs are found too. They aren't in a scene.
            if (page.gameObject.scene.IsValid())
            {
                pages.Add(page);
            }
        }

        return pages;
    }
}
