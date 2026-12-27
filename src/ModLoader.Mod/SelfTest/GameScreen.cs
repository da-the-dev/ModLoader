using Il2Cpp;
using Il2CppInterop.Runtime;
using Il2CppTMPro;
using ModLoader.Mod.Clipboard;
using UnityEngine;

namespace ModLoader.Mod.SelfTest;

/// <summary>Finds things on the game's screen for the self-test.</summary>
internal static class GameScreen
{
    /// <summary>The settings page that is open now, on either clipboard, or null.</summary>
    public static Transform? FindOpenSettingsPage()
    {
        return ClipboardFinder.FindSettingsPages().Find(page => page.gameObject.activeInHierarchy);
    }

    public static EscapeMenuToggleUnityEvent FindEscapeMenu()
    {
        return Resources.FindObjectsOfTypeAll(Il2CppType.Of<EscapeMenuToggleUnityEvent>())[0].Cast<EscapeMenuToggleUnityEvent>();
    }

    public static bool IsIntroPlaying()
    {
        // GameObject.Find only sees active objects.
        return GameObject.Find("intro cinamatic parent/Game Launch Cinamatic") != null;
    }

    /// <summary>Finds the visible texts that say exactly this, from top to bottom.</summary>
    public static List<Transform> FindTexts(string text)
    {
        var found = new List<Transform>();
        Transform? page = FindOpenSettingsPage();
        if (page != null)
        {
            foreach (TMP_Text label in page.GetComponentsInChildren<TMP_Text>())
            {
                if (label.text == text)
                {
                    found.Add(label.transform);
                }
            }
        }

        found.Sort((first, second) => PositionOf(first).y.CompareTo(PositionOf(second).y));
        return found;
    }

    /// <summary>The middle of an object, in pixels from the top left corner of the game.</summary>
    public static Vector2 PositionOf(Transform item)
    {
        Vector3 middle = item.position;
        RectTransform? rect = item.TryCast<RectTransform>();
        if (rect != null)
        {
            middle = rect.TransformPoint(rect.rect.center);
        }

        Vector3 pixel = Camera.main.WorldToScreenPoint(middle);
        return new Vector2(pixel.x, Screen.height - pixel.y);
    }
}
