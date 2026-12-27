using Il2Cpp;
using Il2CppKamgam.UGUIComponentsForSettings;
using Il2CppTMPro;
using MelonLoader;
using MelonLoader.Utils;
using ModLoader.Core;
using ModLoader.Mod.Clipboard;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ModLoader.Mod.SelfTest;

/// <summary>
/// Tests the Mods tab inside the running game. Only builds made with -p:SelfTest=true contain it.
/// UserData/ModLoader/selftest.txt names the scenario, and adding
/// "real" after the name uses the real mouse and keyboard. Results go to the log as "SELFTEST PASS" or "SELFTEST FAIL",
/// and then the game quits.
/// </summary>
internal sealed class SelfTestRunner
{
    private const string Ballistics = "IronNestBallistics.dll";
    private const string CrashMod = "CrashTestMod.dll";

    private readonly ClipboardTabs _tabs;
    private readonly SavedChoices _savedChoices;
    private readonly ScoreBlock _scoreBlock;
    private readonly Player _player;
    private readonly MelonLogger.Instance _logger;
    private readonly string _dataFolder = Path.Combine(MelonEnvironment.UserDataDirectory, "ModLoader");

    private IEnumerator<float>? _steps;
    private float _resumeTime;

    private SelfTestRunner(ClipboardTabs tabs, SavedChoices savedChoices, ScoreBlock scoreBlock, Player player, MelonLogger.Instance logger)
    {
        _tabs = tabs;
        _player = player;
        _scoreBlock = scoreBlock;
        _savedChoices = savedChoices;
        _logger = logger;
    }

    public static void Start(ClipboardTabs tabs, SavedChoices savedChoices, ScoreBlock scoreBlock, MelonLogger.Instance logger)
    {
        string scenarioFile = Path.Combine(MelonEnvironment.UserDataDirectory, "ModLoader", "selftest.txt");
        if (!File.Exists(scenarioFile))
        {
            return;
        }

        string[] words = File.ReadAllText(scenarioFile).Trim().Split(' ');
        string scenario = words[0];
        var player = new Player(usesRealInput: words.Contains("real"));
        var runner = new SelfTestRunner(tabs, savedChoices, scoreBlock, player, logger);
        MelonEvents.OnSceneWasLoaded.Subscribe((_, sceneName) =>
        {
            if (sceneName == "Main Menu")
            {
                runner.Begin(scenario);
            }
        });
        MelonEvents.OnUpdate.Subscribe(runner.Continue);
    }

    private void Begin(string scenario)
    {
        _logger.Msg($"SELFTEST scenario {scenario}");
        _steps = scenario switch
        {
            "change" => ChangeScenario(),
            "settings" => SettingsScenario(),
            "disabled" => DisabledScenario(),
            "enabled" => EnabledScenario(),
            "recovered" => RecoveredScenario(),
            "scores" => ScoresScenario(),
            _ => throw new InvalidOperationException($"Unknown scenario '{scenario}'."),
        };
        _resumeTime = Time.realtimeSinceStartup + 3;
    }

    // Each scenario yields the number of seconds to wait before its next step. The loops of the form
    // "foreach (float wait in Click("Mods")) { yield return wait; }" are Python's "yield from click("Mods")".
    private void Continue()
    {
        _player.KeepGameRunning();
        if (_steps == null || Time.realtimeSinceStartup < _resumeTime)
        {
            return;
        }

        try
        {
            if (_steps.MoveNext())
            {
                _resumeTime = Time.realtimeSinceStartup + _steps.Current;
                return;
            }
        }
#pragma warning disable CA1031 // Any failure must end the test, or the game would stay open.
        catch (Exception error)
#pragma warning restore CA1031
        {
            Check("scenario ran to the end", false, error.ToString());
        }

        _steps = null;
        _logger.Msg("SELFTEST done");
        Application.Quit();
    }

    // On the clipboard that Esc opens.
    private IEnumerator<float> ChangeScenario()
    {
        foreach (float wait in OpenEscapeSettings()) { yield return wait; }
        foreach (float wait in Click("Mods")) { yield return wait; }
        Check("The Mods tab opens on the Esc clipboard", _tabs.FindVisible()?.CurrentView is ModsView);
        Check("The game's Apply button is hidden", !FindOnPage("ContentCtn/SGButtonPrimaryUGUI (apply)").gameObject.activeSelf);
        foreach (float wait in Screenshot("mods")) { yield return wait; }

        LiveToggle toggle = FindRow("ToggleTestMod.dll").LiveToggle!;
        Check("The live mod starts on", toggle.IsOn());
        foreach (float wait in Click("Now")) { yield return wait; }
        Check("A click turns the live mod off", !toggle.IsOn());
        foreach (float wait in Click("Now")) { yield return wait; }
        Check("A click turns the live mod on", toggle.IsOn());
        SetTestSetting("Locked", true);
        yield return 1;
        foreach (float wait in Click("Now")) { yield return wait; }
        Check("A locked mod can't be switched", toggle.IsOn());
        CheckText("A locked mod says why", "Running. Can't be switched now. The test has locked it, and this text is long enough to wrap.");
        foreach (float wait in Screenshot("locked")) { yield return wait; }
        SetTestSetting("Locked", false);
        SetTestSetting("Inactive", true);
        yield return 1;
        CheckText("A mod that keeps itself off says why", "Not active. The test told it to rest.");
        SetTestSetting("Inactive", false);
        yield return 1;
        CheckText("The reason goes away", "Running, can be switched live");
        MelonBase testMod = FindRow("ToggleTestMod.dll").Melon!;
        System.Reflection.PropertyInfo isBroken = testMod.GetType().GetProperty("IsBroken")!;
        isBroken.SetValue(testMod, true);
        yield return 1;
        CheckText("A mod whose code fails is reported", "The mod reported an error: broken on purpose");
        isBroken.SetValue(testMod, false);
        yield return 1.5f;
        CheckText("The error goes away when the mod works again", "Running, can be switched live");

        foreach (float wait in Click("Next launch")) { yield return wait; }
        bool isPending = _savedChoices.Choices.Pending.TryGetValue(Ballistics, out bool isWantedOn) && !isWantedOn;
        Check("A click plans to turn Ballistics off", isPending);
        foreach (float wait in Screenshot("needs-restart")) { yield return wait; }

        foreach (float wait in CheckGameTabs()) { yield return wait; }
        foreach (float wait in ClickClose()) { yield return wait; }
        Check("Close closes the settings", GameScreen.FindOpenSettingsPage() == null);
        GameScreen.FindEscapeMenu().ForceClose();
        yield return 1;
    }

    private IEnumerator<float> SettingsScenario()
    {
        foreach (float wait in OpenEscapeSettings()) { yield return wait; }
        foreach (float wait in Click("Mods")) { yield return wait; }
        foreach (float wait in ChangeSettings()) { yield return wait; }
        foreach (float wait in ReadLog()) { yield return wait; }
    }

    private IEnumerable<float> ChangeSettings()
    {
        // The first "Settings" is the title of the page.
        foreach (float wait in Click("Settings", index: 1)) { yield return wait; }
        Check("The settings open", _tabs.FindVisible()?.CurrentView is SettingsView);

        foreach (float wait in TypeAndEnter("Number", "7")) { yield return wait; }
        CheckSetting("Typing changes a number", "Number", "57");
        foreach (float wait in TypeAndEnter("Number", "x")) { yield return wait; }
        CheckSetting("Bad input keeps the old value", "Number", "57");
        Check("Bad input is explained", GameScreen.FindTexts("'57x' is not valid. Number is still 57.").Count == 1);
        foreach (float wait in Screenshot("settings")) { yield return wait; }

        foreach (float wait in Type("Number", "8")) { yield return wait; }
        foreach (float wait in Click("Switch")) { yield return wait; }
        CheckSetting("Clicking something else saves the text", "Number", "578");
        CheckSetting("That click also counts", "Switch", "False");

        // E and W do things in the game.
        foreach (float wait in Type("Words", "ew")) { yield return wait; }
        if (_player.UsesRealInput)
        {
            // So do Tab and Caps Lock, which can't be typed.
            const byte Tab = 0x09;
            const byte CapsLock = 0x14;
            foreach (float wait in Player.Press(Tab)) { yield return wait; }
            foreach (float wait in Player.Press(CapsLock)) { yield return wait; }
            foreach (float wait in Player.Press(CapsLock)) { yield return wait; }
        }

        Check("Typing leaves the clipboard open", _tabs.FindVisible()?.CurrentView is SettingsView);
        foreach (float wait in _player.PressEnter(FindTextBox("Words"))) { yield return wait; }
        Check("Letters are saved", $"{TestSetting("Words")}".StartsWith("helloew", StringComparison.Ordinal), $"{TestSetting("Words")}");

        foreach (float wait in TypeAndEnter("Share", "9")) { yield return wait; }
        CheckSetting("A decimal inside the limits is saved", "Share", "0.59");

        // 0.59e1 is another way to write 5.9.
        foreach (float wait in TypeAndEnter("Share", "e1")) { yield return wait; }
        CheckSetting("A number outside the limits keeps the old value", "Share", "0.59");
        CheckText("The limits are explained", "5.9 is not allowed. Share is still 0.59.");
        foreach (float wait in ChooseNext("Level", isNext: true)) { yield return wait; }
        CheckSetting("The arrow steps a limited number", "Level", "5");
        foreach (float wait in ChooseNext("Level", isNext: true)) { yield return wait; }
        CheckSetting("It stops at the largest", "Level", "5");
        foreach (float wait in ChooseNext("Level", isNext: false)) { yield return wait; }
        CheckSetting("The other arrow goes back", "Level", "4");

        Transform picker = GameScreen.FindTexts("Season")[0].parent;
        foreach (float wait in _player.Click(GameScreen.PositionOf(picker.Find("NextOnPointerClick")))) { yield return wait; }
        CheckSetting("An arrow picks the next choice", "Season", "Summer");
        foreach (float wait in _player.Click(GameScreen.PositionOf(picker.Find("NextOnPointerClick")))) { yield return wait; }
        CheckSetting("The choices start again after the last", "Season", "Winter");
    }

    private IEnumerable<float> ReadLog()
    {
        foreach (float wait in Click("Log")) { yield return wait; }
        Check("The log opens", _tabs.FindVisible()?.CurrentView is LogView);
        foreach (float wait in Screenshot("log")) { yield return wait; }

        ScrollRect scroll = FindOnPage($"ContentCtn/{ClipboardTab.PageName}").GetComponentInChildren<ScrollRect>();
        float before = scroll.content.anchoredPosition.y;
        for (int i = 0; i < 5; i++)
        {
            foreach (float wait in _player.ScrollUp(GameScreen.PositionOf(scroll.viewport))) { yield return wait; }
        }

        float after = scroll.content.anchoredPosition.y;
        Check("The mouse wheel scrolls the log", after < before, $"{before} to {after}");

        Transform lines = scroll.content.Find("List");
        int linesBefore = lines.childCount;
        Transform picker = GameScreen.FindTexts("Show lines from")[0].parent;
        foreach (float wait in _player.Click(GameScreen.PositionOf(picker.Find("NextOnPointerClick")))) { yield return wait; }
        foreach (float wait in Screenshot("log-filtered")) { yield return wait; }
        int linesAfter = lines.childCount;
        Check("The log shows one source", linesAfter < linesBefore, $"{linesBefore} to {linesAfter} lines");
    }

    private IEnumerable<float> CheckGameTabs()
    {
        foreach (TabButtonUGUI tab in FindOnPage("TabsCtn").GetComponentsInChildren<TabButtonUGUI>())
        {
            bool isOurs = tab.Content.name == ClipboardTab.PageName;
            if (isOurs)
            {
                continue;
            }

            foreach (float wait in _player.Click(GameScreen.PositionOf(tab.transform))) { yield return wait; }
            Check($"The game's own tab '{tab.Text}' works", tab.Content.activeInHierarchy && _tabs.FindVisible() == null);
        }

        Check("The game's Apply button is back", FindOnPage("ContentCtn/SGButtonPrimaryUGUI (apply)").gameObject.activeSelf);
    }

    // On the clipboard in the main menu.
    private IEnumerator<float> DisabledScenario()
    {
        Check("Ballistics is off", FindRow(Ballistics).Status == ModStatus.Off, $"{FindRow(Ballistics).Status}");
        Check("Ballistics did not load", MelonBase.FindMelon("IronNest Ballistics", FindRow(Ballistics).Info.Author) == null);
        CheckSetting("The changed setting was kept", "Number", "578");

        int actionsBefore = CountEnabledActions();
        foreach (float wait in OpenMenuSettings()) { yield return wait; }
        foreach (float wait in Click("Mods")) { yield return wait; }
        Check("The Mods tab opens in the main menu", _tabs.FindVisible()?.CurrentView is ModsView);
        foreach (float wait in Screenshot("menu")) { yield return wait; }
        foreach (float wait in Click("Next launch")) { yield return wait; }
        Check("A click plans to turn Ballistics on", _savedChoices.Choices.IsWantedOn(FindRow(Ballistics).File!));

        foreach (float wait in Click("Settings", index: 1)) { yield return wait; }
        if (_player.UsesRealInput)
        {
            foreach (float wait in Type("Number", "9")) { yield return wait; }
            foreach (float wait in Player.Press(Player.Escape)) { yield return wait; }
            CheckSetting("Esc forgets the typed text", "Number", "578");
            foreach (float wait in Screenshot("after-esc")) { yield return wait; }
        }

        if (GameScreen.FindOpenSettingsPage() != null)
        {
            foreach (float wait in CheckGameTabs()) { yield return wait; }
            foreach (float wait in ClickClose()) { yield return wait; }
        }

        yield return 1.5f;
        Check("The settings are closed", GameScreen.FindOpenSettingsPage() == null);
        Check("Game input is as it was", CountEnabledActions() == actionsBefore, $"{actionsBefore} before, {CountEnabledActions()} now");
    }

    // Needs so many files in the Mods folder that the list scrolls.
    private IEnumerator<float> EnabledScenario()
    {
        int modCount = _savedChoices.ReadCatalog().FindAll(row => row.File?.State == ModFileState.Enabled).Count;
        Check("Ballistics is running again", FindRow(Ballistics).Status == ModStatus.Running, $"{FindRow(Ballistics).Status}");
        foreach (float wait in OpenEscapeSettings()) { yield return wait; }
        foreach (float wait in Click("Mods")) { yield return wait; }
        foreach (float wait in Screenshot("many")) { yield return wait; }
        Check("A damaged file is listed", FindRow("ADamaged.dll").Status == ModStatus.Unreadable);
        CheckText("It says that it can't be read", "The file can't be read. It may be damaged.");
        Check("An ordinary Windows library is not listed", !_savedChoices.ReadCatalog().Exists(row => row.File?.Name == "ANative.dll"));

        // Just below the list, about where the Close button is. Further down would be off the screen.
        float closeButton = GameScreen.PositionOf(FindOnPage("ContentCtn/ButtonSecondaryUGUI (close)")).y;
        Vector2 hiddenSwitch = GameScreen.FindTexts("Next launch").ConvertAll(GameScreen.PositionOf).Find(place => place.y > closeButton - 20);
        Check("A switch is hidden below the list", hiddenSwitch.y > 0 && hiddenSwitch.y < Screen.height, $"{hiddenSwitch}, {Screen.height} high");
        foreach (float wait in _player.Click(hiddenSwitch)) { yield return wait; }
        Check("A hidden switch ignores clicks", _savedChoices.Choices.Pending.Count == 0);

        ScrollRect scroll = FindOnPage($"ContentCtn/{ClipboardTab.PageName}").GetComponentInChildren<ScrollRect>();
        for (int i = 0; i < 40; i++)
        {
            foreach (float wait in _player.ScrollDown(GameScreen.PositionOf(scroll.viewport))) { yield return wait; }
        }

        // The game blurs what has just moved.
        yield return 1.5f;
        foreach (float wait in Screenshot("many-bottom")) { yield return wait; }
        Vector2 lastSwitch = GameScreen.PositionOf(GameScreen.FindTexts("Next launch")[^1]);
        foreach (float wait in _player.Click(lastSwitch)) { yield return wait; }
        ModFile lastMod = _savedChoices.ReadCatalog().FindLast(row => row.File != null)!.File!;
        Check("The last mod can be reached by scrolling", !_savedChoices.Choices.IsWantedOn(lastMod), lastMod.Name);
        foreach (float wait in _player.Click(lastSwitch)) { yield return wait; }

        // The first click can land beside the clipboard, which may close it.
        Check("The settings are still open", _tabs.FindVisible() != null);
        foreach (float wait in Click("Disable all")) { yield return wait; }
        int pending = _savedChoices.Choices.Pending.Count;
        Check("Disable all plans every mod off", pending == modCount, $"{pending} of {modCount}");
        foreach (float wait in Click("Restore previous")) { yield return wait; }
        Check("Restore previous undoes it", _savedChoices.Choices.Pending.Count == 0);
    }

    private IEnumerator<float> RecoveredScenario()
    {
        Check("The crashing mod is off", FindRow(CrashMod).Status == ModStatus.Off, $"{FindRow(CrashMod).Status}");
        Check("The other mods are off too", FindRow(Ballistics).Status == ModStatus.Off);
        foreach (float wait in OpenEscapeSettings()) { yield return wait; }
        foreach (float wait in Click("Mods")) { yield return wait; }
        foreach (float wait in Click("Restore previous")) { yield return wait; }
        Check("Restore previous brings Ballistics back", _savedChoices.Choices.IsWantedOn(FindRow(Ballistics).File!));

        // Sorted by file name, so the crashing mod comes first.
        foreach (float wait in Click("Next launch")) { yield return wait; }
        Check("The crashing mod can stay off", !_savedChoices.Choices.IsWantedOn(FindRow(CrashMod).File!));
        foreach (float wait in Screenshot("recovered")) { yield return wait; }
    }

    // Run it twice: first with mods, then with an empty Mods folder.
    private IEnumerator<float> ScoresScenario()
    {
        ScoreChecks.Run(_scoreBlock, new HarmonyLib.Harmony("ModLoader.SelfTest"), Check);
        foreach (float wait in OpenEscapeSettings()) { yield return wait; }
        foreach (float wait in Click("Mods")) { yield return wait; }
        int notices = GameScreen.FindTexts("Leaderboard scores are off while mods are running.").Count;
        Check("The Mods tab says whether scores are off", notices == (ScoreBlock.AreModsRunning ? 1 : 0));
        foreach (float wait in Screenshot("scores")) { yield return wait; }
    }

    private IEnumerable<float> OpenEscapeSettings()
    {
        foreach (float wait in SkipIntro()) { yield return wait; }

        // The main menu blocks the Esc key, so open that clipboard from code.
        EscapeMenuToggleUnityEvent escapeMenu = GameScreen.FindEscapeMenu();
        escapeMenu.ForceOpen();
        yield return 1.5f;
        Transform button = escapeMenu.transform.Find("Clipboard Main Menu/Canvas/ESC Menu Buttons/OpenSettingsBtn");
        foreach (float wait in _player.Click(GameScreen.PositionOf(button))) { yield return wait; }
        Check("The settings open from the Esc menu", GameScreen.FindOpenSettingsPage() != null);
    }

    private IEnumerable<float> OpenMenuSettings()
    {
        foreach (float wait in SkipIntro()) { yield return wait; }
        Transform page = ClipboardFinder.FindSettingsPages().Find(found => found.root.name == "Barbet")!;
        Transform button = page.parent.parent.Find("Main Menu Cover/Settings Button");
        if (_player.UsesRealInput)
        {
            foreach (float wait in _player.Click(GameScreen.PositionOf(button))) { yield return wait; }
        }
        else
        {
            // That button is an object on the desk, not part of the UI, so only the real mouse can click it.
            page.GetComponentInParent<PickUpZoomTarget>().PickUp();
            page.gameObject.SetActive(true);
        }

        yield return 1.5f;
        Check("The settings open in the main menu", GameScreen.FindOpenSettingsPage() != null);
    }

    private IEnumerable<float> SkipIntro()
    {
        // First comes a page of legal text, then the intro, which only a
        // real Esc skips. Then the camera flies to the desk.
        bool hasSeenIntro = false;
        bool isReady = false;
        Vector3 lastPosition = Vector3.zero;
        for (int attempt = 0; attempt < 100 && !isReady; attempt++)
        {
            bool isIntroPlaying = GameScreen.IsIntroPlaying();
            hasSeenIntro |= isIntroPlaying;
            if (!_player.UsesRealInput)
            {
                // Nobody is watching, so play it faster.
                Time.timeScale = 5;
            }
            else if (isIntroPlaying)
            {
                foreach (float wait in Player.Press(Player.Escape)) { yield return wait; }
            }

            Vector3 position = Camera.main.transform.position;
            bool isCameraStill = Vector3.Distance(position, lastPosition) < 0.002f;
            isReady = hasSeenIntro && !isIntroPlaying && isCameraStill;
            lastPosition = position;
            yield return 0.5f;
        }

        Time.timeScale = 1;
        Check("The main menu is ready", isReady);
        foreach (float wait in Screenshot("start")) { yield return wait; }
    }

    private IEnumerable<float> Click(string text, int index = 0)
    {
        List<Transform> places = GameScreen.FindTexts(text);
        if (places.Count <= index)
        {
            Check($"'{text}' is on the screen", false);
            yield break;
        }

        foreach (float wait in _player.Click(GameScreen.PositionOf(places[index]))) { yield return wait; }
    }

    private IEnumerable<float> ClickClose()
    {
        return _player.Click(GameScreen.PositionOf(FindOnPage("ContentCtn/ButtonSecondaryUGUI (close)")));
    }

    private IEnumerable<float> Type(string settingName, string text)
    {
        TMP_InputField box = FindTextBox(settingName);
        foreach (float wait in _player.Click(GameScreen.PositionOf(box.transform))) { yield return wait; }
        Check($"A click selects the '{settingName}' box", box.isFocused);
        string before = box.text;
        foreach (float wait in _player.Type(box, text)) { yield return wait; }
        Check($"Typing reaches the '{settingName}' box", box.text == before + text, box.text);
    }

    private IEnumerable<float> TypeAndEnter(string settingName, string text)
    {
        foreach (float wait in Type(settingName, text)) { yield return wait; }
        foreach (float wait in _player.PressEnter(FindTextBox(settingName))) { yield return wait; }
    }

    private IEnumerable<float> ChooseNext(string settingName, bool isNext)
    {
        Transform arrow = GameScreen.FindTexts(settingName)[0].parent.Find(isNext ? "NextOnPointerClick" : "PreviousOnPointerClick");
        return _player.Click(GameScreen.PositionOf(arrow));
    }

    private void CheckText(string name, string text)
    {
        Check(name, GameScreen.FindTexts(text).Count == 1);
    }

    private static TMP_InputField FindTextBox(string settingName)
    {
        return GameScreen.FindTexts(settingName)[0].parent.GetComponentInChildren<TMP_InputField>();
    }

    private IEnumerable<float> Screenshot(string name)
    {
        ScreenCapture.CaptureScreenshot(Path.Combine(_dataFolder, $"selftest-{name}.png"));
        yield return 0.6f;
    }

    private static Transform FindOnPage(string path) => Parts.Find(GameScreen.FindOpenSettingsPage()!, path);

    private ModRow FindRow(string fileName)
    {
        return _savedChoices.ReadCatalog().Find(row => row.File?.Name == fileName)
            ?? throw new InvalidOperationException($"{fileName} is not in the mod list.");
    }

    private static object? TestSetting(string name)
    {
        return MelonPreferences.GetEntry("ToggleTestMod", name)?.BoxedValue;
    }

    private static void SetTestSetting(string name, object value)
    {
        MelonPreferences.GetEntry("ToggleTestMod", name).BoxedValue = value;
    }

    private static int CountEnabledActions()
    {
        return InputSystem.ListEnabledActions().Count;
    }

    private void CheckSetting(string name, string setting, string expected)
    {
        string value = SettingText.Format(TestSetting(setting) ?? "");
        Check(name, value == expected, value);
    }

    private void Check(string name, bool isOk, string details = "")
    {

        // Real input goes to whatever window is in front, so these results mean nothing if that isn't the game.
        string result = isOk ? "PASS" : "FAIL";
        if (_player.UsesRealInput && !Application.isFocused)
        {
            result = "INTERRUPTED";
        }

        _logger.Msg($"SELFTEST {result} {name}{(details.Length > 0 ? $" ({details})" : "")}");
    }
}
