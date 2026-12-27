using Il2Cpp;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ModLoader.Mod.SelfTest;

/// <summary>
/// Clicks, scrolls and types for the self-test. Normally it hands these to the game's UI directly, so the test runs
/// behind other windows and leaves the mouse alone. With real input it uses Windows' mouse and keyboard, which needs the
/// game in front and nobody else at the computer.
/// The methods yield the number of seconds to wait before the next step.
/// </summary>
internal sealed class Player(bool usesRealInput)
{
    public const byte Escape = 0x1B;
    private const byte Enter = 0x0D;
    private const byte End = 0x23;

    public bool UsesRealInput => usesRealInput;

    /// <summary>Call this every frame. Without it the game pauses when another window comes to the front.</summary>
    public void KeepGameRunning()
    {
        if (!usesRealInput)
        {
            Application.runInBackground = true;
            Time.timeScale = Mathf.Max(Time.timeScale, 1);
        }
    }

    /// <param name="place">Pixels from the top left corner of the game.</param>
    public IEnumerable<float> Click(Vector2 place)
    {
        if (usesRealInput)
        {
            WindowsInput.MoveMouse(place);
            yield return 0.2f;
            WindowsInput.MouseButton(isDown: true);
            yield return 0.1f;
            WindowsInput.MouseButton(isDown: false);
        }
        else
        {
            PointerEventData pointer = PointAt(place);
            GameObject? hit = FindTopItem(pointer);
            if (hit != null)
            {
                ClickItem(hit.transform, pointer);
            }
        }

        // Longer than the time a view takes to notice a change.
        yield return 0.6f;
    }

    public IEnumerable<float> ScrollUp(Vector2 place) => Scroll(place, isUp: true);

    public IEnumerable<float> ScrollDown(Vector2 place) => Scroll(place, isUp: false);

    private IEnumerable<float> Scroll(Vector2 place, bool isUp)
    {
        if (usesRealInput)
        {
            WindowsInput.MoveMouse(place);
            yield return 0.2f;
            WindowsInput.Scroll(isUp);
        }
        else
        {
            PointerEventData pointer = PointAt(place);
            pointer.scrollDelta = isUp ? Vector2.up : Vector2.down;
            GameObject? hit = FindTopItem(pointer);
            ScrollRect? list = hit == null ? null : hit.GetComponentInParent<ScrollRect>();
            if (list != null)
            {
                list.OnScroll(pointer);
            }
        }

        yield return 0.05f;
    }

    /// <summary>Types at the end of the text box that was clicked. Only small letters and digits.</summary>
    public IEnumerable<float> Type(TMP_InputField box, string text)
    {
        if (usesRealInput)
        {
            foreach (float wait in Press(End)) { yield return wait; }
            foreach (char letter in text.ToUpperInvariant())
            {
                foreach (float wait in Press((byte)letter)) { yield return wait; }
            }
        }
        else
        {
            box.MoveTextEnd(shift: false);
            foreach (char letter in text)
            {
                box.ProcessEvent(new Event { type = EventType.KeyDown, character = letter });
            }

            box.ForceLabelUpdate();
        }

        yield return 0.2f;
    }

    public IEnumerable<float> PressEnter(TMP_InputField box)
    {
        if (usesRealInput)
        {
            return Press(Enter);
        }

        box.DeactivateInputField();
        return [0.2f];
    }

    public static IEnumerable<float> Press(byte key)
    {
        WindowsInput.Key(key, isDown: true);
        yield return 0.1f;
        WindowsInput.Key(key, isDown: false);
        yield return 0.2f;
    }

    private static PointerEventData PointAt(Vector2 place)
    {
        return new PointerEventData(EventSystem.current)
        {
            // Unity counts pixels from the bottom.
            position = new Vector2(place.x, Screen.height - place.y),
            button = PointerEventData.InputButton.Left,
        };
    }

    // Uses the game's own hit test, so covered and scrolled-away parts can't be clicked.
    private static GameObject? FindTopItem(PointerEventData pointer)
    {
        var hits = new Il2CppSystem.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        if (hits.Count == 0)
        {
            return null;
        }

        pointer.pointerPressRaycast = hits[0];
        pointer.pointerCurrentRaycast = hits[0];
        return hits[0].gameObject;
    }

    // Like Unity, gives the click to the first item that takes clicks, going up from the one that was hit.
    private static void ClickItem(Transform hit, PointerEventData pointer)
    {
        for (Transform item = hit; item != null; item = item.parent)
        {
            if (item.TryGetComponent(out ClickEvent clickEvent))
            {
                EventSystem.current.SetSelectedGameObject(null);
                clickEvent.OnPointerClick(pointer);
                return;
            }

            if (item.TryGetComponent(out Selectable selectable))
            {
                // This also ends typing in the text box that was selected before.
                EventSystem.current.SetSelectedGameObject(item.gameObject, pointer);
                selectable.TryCast<Button>()?.OnPointerClick(pointer);
                selectable.TryCast<Toggle>()?.OnPointerClick(pointer);
                selectable.TryCast<TMP_InputField>()?.OnPointerClick(pointer);
                return;
            }
        }
    }
}
