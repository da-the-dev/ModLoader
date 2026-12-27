using HarmonyLib;
using Il2CppTMPro;
using MelonLoader;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ModLoader.Mod.Clipboard;

/// <summary>
/// Passes the keyboard to our text boxes. The game's text boxes ignore every key while MelonLoader runs, even though
/// mods still see the keys in OnGUI.
/// </summary>
internal static class TextBoxKeys
{
    /// <summary>
    /// Stops our boxes from reading keys themselves. If they start working some day, letters would appear twice
    /// without this.
    /// </summary>
    public static void Prepare(HarmonyLib.Harmony harmony, MelonLogger.Instance logger)
    {
        try
        {
            harmony.Patch(
                AccessTools.Method(typeof(TMP_InputField), nameof(TMP_InputField.OnUpdateSelected)),
                prefix: new HarmonyMethod(typeof(TextBoxKeys), nameof(ShouldReadKeysItself)));
        }
#pragma warning disable CA1031 // After a game update anything could be missing. The rest of the Mods tab must still work.
        catch (Exception error)
#pragma warning restore CA1031
        {
            logger.Error($"Typing in the mod settings may not work right. The game may have changed: {error}");
        }
    }

    /// <summary>Call this from OnGUI.</summary>
    public static void HandleEvent()
    {
        Event current = Event.current;
        if (current.type != EventType.KeyDown)
        {
            return;
        }

        TMP_InputField? box = FindFocusedBox();
        if (box == null)
        {
            return;
        }

        // Enter and Esc finish the typing. Esc also brings back the old text.
        TMP_InputField.EditState state = box.KeyPressed(current);
        if (state == TMP_InputField.EditState.Finish)
        {
            box.DeactivateInputField();
        }

        box.ForceLabelUpdate();
        current.Use();
    }

    // Harmony skips the original method when this returns false. It passes the text box in because the parameter is called
    // __instance.
    private static bool ShouldReadKeysItself(TMP_InputField __instance)
    {
        return !Parts.IsOurTextBox(__instance);
    }

    private static TMP_InputField? FindFocusedBox()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null || eventSystem.currentSelectedGameObject == null)
        {
            return null;
        }

        TMP_InputField box = eventSystem.currentSelectedGameObject.GetComponent<TMP_InputField>();
        return box != null && box.isFocused && Parts.IsOurTextBox(box) ? box : null;
    }
}
