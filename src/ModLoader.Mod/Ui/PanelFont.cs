using Il2CppInterop.Runtime;
using UnityEngine;

namespace ModLoader.Mod.Ui;

/// <summary>
/// Finds a font for the panel. Unity's default font has no data in this game, so text drawn with it is invisible.
/// The game's own fonts work.
/// </summary>
internal static class PanelFont
{
    private const string PreferredFont = "LiberationSans";
    private const string BrokenDefaultFont = "LegacyRuntime";

    private static Font? _font;

    public static Font? Get()
    {
        // A scene change can unload the font, and then this is null again.
        if (_font == null)
        {
            _font = Find();
        }

        return _font;
    }

    private static Font? Find()
    {
        Font? anyFont = null;
        foreach (UnityEngine.Object item in Resources.FindObjectsOfTypeAll(Il2CppType.Of<Font>()))
        {
            Font font = item.Cast<Font>();
            if (font.name == PreferredFont)
            {
                return font;
            }

            if (font.name != BrokenDefaultFont)
            {
                anyFont = font;
            }
        }

        return anyFont;
    }
}
