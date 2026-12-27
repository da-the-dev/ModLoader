using Il2CppInterop.Runtime;
using Il2CppKamgam.SettingsGenerator;
using Il2CppTMPro;
using ModLoader.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ModLoader.Mod.Clipboard;

/// <summary>
/// The paper under the Mods tab. From the top: the buttons for the views, a row for the current view's own buttons, a
/// line for messages, and the list, which scrolls.
/// </summary>
internal sealed class ModPage
{
    public const float Width = 742;

    private const float Left = 47;
    private const float ToolsTop = 46;
    private const float MessageTop = 90;
    private const float ListTop = 124;

    private readonly ScrollRect _scroll;
    private readonly TMP_Text _message;

    /// <param name="settingsPage">One of the pages from <see cref="ClipboardFinder"/>.</param>
    public ModPage(Transform settingsPage)
    {
        Transform content = Parts.Find(settingsPage, "ContentCtn");
        Root = CopyEmptyPage(Parts.Find(content, "Content (Audio)").gameObject, content);
        _scroll = Root.GetComponentInChildren<ScrollRect>(includeInactive: true);

        // Make room above the list.
        RectTransform scrollArea = _scroll.transform.Cast<RectTransform>();
        scrollArea.offsetMax = new Vector2(scrollArea.offsetMax.x, -ListTop);

        Parts = new Parts(settingsPage, Root.transform);
        Views = NewArea("Views", Root.transform, top: 0);
        Notice = NewArea("Notice", Root.transform, top: 0);
        Tools = NewArea("Tools", Root.transform, ToolsTop);
        List = NewArea("List", _scroll.content, top: 0);
        _message = Parts.Label(Root.transform, new Rect(Left, MessageTop, Width, 30), "", size: Parts.SmallTextSize);
    }

    public GameObject Root { get; }

    public Parts Parts { get; }

    public Transform Views { get; }

    /// <summary>Beside the buttons for the views, for something the current view wants to point out.</summary>
    public Transform Notice { get; }

    public Transform Tools { get; }

    /// <summary>The scrolling part. Call <see cref="SetListHeight"/> after filling it.</summary>
    public Transform List { get; }

    private float ViewHeight => _scroll.transform.Cast<RectTransform>().rect.height;

    public bool IsAtBottom => _scroll.content.anchoredPosition.y + ViewHeight >= _scroll.content.rect.height - 5;

    public void ShowMessage(string text, Tone tone = Tone.Normal)
    {
        Parts.SetText(_message, text, tone);
    }

    public void SetListHeight(float height)
    {
        _scroll.content.sizeDelta = new Vector2(0, height);
    }

    public void ScrollToTop()
    {
        _scroll.StopMovement();
        _scroll.content.anchoredPosition = Vector2.zero;
    }

    public void ScrollToBottom()
    {
        _scroll.StopMovement();
        float hidden = _scroll.content.rect.height - ViewHeight;
        _scroll.content.anchoredPosition = new Vector2(0, Mathf.Max(0, hidden));
    }

    /// <summary>Removes what the last view made. The list keeps its scroll position.</summary>
    public void Clear()
    {
        ShowMessage("");
        RemoveChildren(Notice);
        RemoveChildren(Tools);
        RemoveChildren(List);
    }

    private static GameObject CopyEmptyPage(GameObject source, Transform parent)
    {
        // The copy has to start inactive, or the game's settings in it would run before they are removed.
        bool wasActive = source.activeSelf;
        source.SetActive(false);
        GameObject page = UnityEngine.Object.Instantiate(source, parent, worldPositionStays: false);
        source.SetActive(wasActive);
        page.name = ClipboardTab.PageName;

        Transform content = page.GetComponentInChildren<ScrollRect>(includeInactive: true).content;
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            UnityEngine.Object.DestroyImmediate(content.GetChild(i).gameObject);
        }

        // It would set the height from the children it knew.
        Parts.RemoveComponents(content.gameObject, Il2CppType.Of<ContentSizeFitterForChildren>());
        return page;
    }

    private static Transform NewArea(string name, Transform parent, float top)
    {
        var area = new GameObject(name);
        area.AddComponent<RectTransform>();
        area.transform.SetParent(parent, worldPositionStays: false);
        Parts.Place(area.transform, new Rect(Left, top, Width, Parts.RowHeight));
        return area.transform;
    }

    private static void RemoveChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            // Destroy waits for the end of the frame, so hide the old parts until then.
            GameObject child = parent.GetChild(i).gameObject;
            child.SetActive(false);
            UnityEngine.Object.Destroy(child);
        }
    }
}
