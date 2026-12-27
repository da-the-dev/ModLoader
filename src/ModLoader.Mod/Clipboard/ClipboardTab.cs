using Il2Cpp;
using Il2CppInterop.Runtime;
using Il2CppKamgam.UGUIComponentsForSettings;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ModLoader.Mod.Clipboard;

/// <summary>The Mods tab on one of the game's settings pages.</summary>
internal sealed class ClipboardTab
{
    public const string PageName = "Content (Mods)";
    private const string TabName = "TabButtonUGUI (Mods)";
    private const float SecondsBetweenChecks = 0.5f;

    private readonly ModPage _page;
    private readonly List<IView> _views;
    private readonly List<GameObject> _gameButtons = [];
    private readonly List<Button> _viewButtons = [];

    private IView _currentView;
    private bool _wasVisible;
    private float _nextCheck;

    private ClipboardTab(Transform settingsPage, List<IView> views)
    {
        _views = views;
        _currentView = views[0];
        _page = new ModPage(settingsPage);
        AddViewButtons();
        AddTab(settingsPage);

        // They only work on the game's settings. A mod's settings are saved as soon as they change.
        Transform content = Parts.Find(settingsPage, "ContentCtn");
        _gameButtons.Add(Parts.Find(content, "ButtonSecondaryUGUI (reset all)").gameObject);
        _gameButtons.Add(Parts.Find(content, "SGButtonPrimaryUGUI (apply)").gameObject);
    }

    public IView CurrentView => _currentView;

    /// <summary>False once the game has removed the settings page, and the tab with it.</summary>
    public bool Exists => _page.Root != null;

    public bool IsVisible => Exists && _page.Root.activeInHierarchy;

    /// <summary>Adds the tab, or changes nothing and throws if the page isn't built as expected.</summary>
    public static ClipboardTab Add(Transform settingsPage, List<IView> views)
    {
        try
        {
            return new ClipboardTab(settingsPage, views);
        }
        catch
        {
            Remove(settingsPage.Find($"ContentCtn/{PageName}"));
            Remove(settingsPage.Find($"TabsCtn/{TabName}"));
            throw;
        }
    }

    public static bool HasTab(Transform settingsPage)
    {
        return settingsPage.Find($"ContentCtn/{PageName}") != null;
    }

    /// <summary>Call this every frame.</summary>
    public void Update()
    {
        // Our page stays selected while the clipboard is put away, so this doesn't look at IsVisible.
        foreach (GameObject button in _gameButtons)
        {
            bool shouldShow = !_page.Root.activeSelf;
            if (button.activeSelf != shouldShow)
            {
                button.SetActive(shouldShow);
            }
        }

        bool justOpened = IsVisible && !_wasVisible;
        _wasVisible = IsVisible;
        if (justOpened)
        {
            _page.ScrollToTop();
            Rebuild();
        }
        else if (IsVisible && Time.unscaledTime >= _nextCheck && !IsMousePressed())
        {
            _nextCheck = Time.unscaledTime + SecondsBetweenChecks;
            if (_currentView.IsOutOfDate())
            {
                Rebuild();
            }
        }
    }

    // Building the view again halfway through a click would remove the button under the mouse.
    private static bool IsMousePressed()
    {
        Mouse mouse = Mouse.current;
        return mouse != null && mouse.leftButton.isPressed;
    }

    private void Rebuild()
    {
        _page.Clear();
        _currentView.Build(_page);
    }

    private void Show(IView view)
    {
        _currentView = view;
        UnderlineCurrentView();
        _page.ScrollToTop();
        Rebuild();
    }

    private void AddViewButtons()
    {
        const float ButtonWidth = 150;
        float left = 0;
        foreach (IView view in _views)
        {
            var area = new Rect(left, 0, ButtonWidth, Parts.RowHeight);
            _viewButtons.Add(_page.Parts.Button(_page.Views, area, view.Name, () => Show(view)));
            left += ButtonWidth + 10;
        }

        UnderlineCurrentView();
    }

    private void UnderlineCurrentView()
    {
        for (int i = 0; i < _views.Count; i++)
        {
            TMP_Text label = _viewButtons[i].GetComponentInChildren<TMP_Text>(includeInactive: true);
            bool isCurrent = _views[i] == _currentView;
            label.fontStyle = isCurrent ? FontStyles.Bold | FontStyles.Underline : FontStyles.Normal;
        }
    }

    private void AddTab(Transform settingsPage)
    {
        Transform tabs = Parts.Find(settingsPage, "TabsCtn");
        GameObject source = Parts.Find(tabs, "TabButtonUGUI (Audio)").gameObject;
        GameObject copy = UnityEngine.Object.Instantiate(source, tabs, worldPositionStays: false);
        copy.name = TabName;
        Parts.RemoveComponents(copy, Il2CppType.Of<StaticLocalisedText>());

        TabButtonUGUI tab = copy.GetComponent<TabButtonUGUI>();
        tab.Content = _page.Root;
        tab.NormalTextTf.text = "Mods";
        tab.ActiveTextTf.text = "Mods";
        tab.setActiveInternal(false);

        Button button = copy.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener((Action)(() => Open(tab, tabs)));
    }

    private void Open(TabButtonUGUI tab, Transform tabs)
    {
        // This also closes the page of the tab that was open.
        tab.SetActive(true);

        // For gamepads: moving down from the tabs should reach this page.
        foreach (AutoNavigationOverrides navigation in tabs.GetComponentsInChildren<AutoNavigationOverrides>())
        {
            navigation.SetSelectableDown(_viewButtons[0]);
        }
    }

    private static void Remove(Transform item)
    {
        if (item != null)
        {
            UnityEngine.Object.DestroyImmediate(item.gameObject);
        }
    }
}
