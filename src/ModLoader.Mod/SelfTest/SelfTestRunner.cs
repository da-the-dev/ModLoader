using MelonLoader;
using MelonLoader.Utils;
using ModLoader.Core;
using ModLoader.Mod.Ui;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ModLoader.Mod.SelfTest;

/// <summary>
/// Tests the panel inside the running game. Only builds made with -p:SelfTest=true contain it.
/// UserData/ModLoader/selftest.txt names the scenario. Results go to the log as "SELFTEST PASS" or "SELFTEST FAIL",
/// and then the game quits.
/// </summary>
internal sealed class SelfTestRunner
{
    private const string Ballistics = "IronNestBallistics.dll";
    private const string CrashMod = "CrashTestMod.dll";
    private const byte F8 = 0x77;
    private const byte Enter = 0x0D;
    private const byte Backspace = 0x08;

    private readonly Panel _panel;
    private readonly SavedChoices _savedChoices;
    private readonly MelonLogger.Instance _logger;
    private readonly string _dataFolder = Path.Combine(MelonEnvironment.UserDataDirectory, "ModLoader");

    // Where each button was last drawn, by label. Several buttons can share a label.
    private readonly Dictionary<string, List<Vector2>> _buttons = [];
    private int _buttonsFrame;
    private Vector2 _mouseOutsideGroups;

    private IEnumerator<float>? _steps;
    private float _resumeTime;

    private SelfTestRunner(Panel panel, SavedChoices savedChoices, MelonLogger.Instance logger)
    {
        _panel = panel;
        _savedChoices = savedChoices;
        _logger = logger;
    }

    public static void Start(Panel panel, SavedChoices savedChoices, MelonLogger.Instance logger)
    {
        var runner = new SelfTestRunner(panel, savedChoices, logger);
        string scenarioFile = Path.Combine(runner._dataFolder, "selftest.txt");
        if (!File.Exists(scenarioFile))
        {
            return;
        }

        string scenario = File.ReadAllText(scenarioFile).Trim();
        MelonEvents.OnSceneWasLoaded.Subscribe((_, sceneName) =>
        {
            if (sceneName == "Main Menu")
            {
                runner.Begin(scenario);
            }
        });
        MelonEvents.OnUpdate.Subscribe(runner.Continue);
        Controls.ButtonDrawn = runner.RememberButton;
    }

    private void Begin(string scenario)
    {
        _logger.Msg($"SELFTEST scenario {scenario}");
        _steps = scenario switch
        {
            "panel" => PanelScenario(),
            "disabled" => DisabledScenario(),
            "enabled" => EnabledScenario(),
            "recovered" => RecoveredScenario(),
            "many" => ManyModsScenario(),
            _ => throw new InvalidOperationException($"Unknown scenario '{scenario}'."),
        };

        // Give the menu time to finish its opening animation.
        _resumeTime = Time.realtimeSinceStartup + 8;
    }

    // Each scenario yields the number of seconds to wait before its next step. The loops of the form
    // "foreach (float wait in Press(F8)) { yield return wait; }" are Python's "yield from press(F8)".
    private void Continue()
    {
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

    private IEnumerator<float> PanelScenario()
    {
        ModRow ballistics = FindRow(Ballistics);
        Check("Ballistics is listed", ballistics.Info is { Name: "IronNest Ballistics", Version: "1.1.3" }, $"{ballistics.Info}");
        Check("Ballistics is running", ballistics.Status == ModStatus.Running, $"{ballistics.Status}");

        Check("The game has focus", Application.isFocused);

        int actionsBefore = CountEnabledActions();
        bool cursorBefore = Cursor.visible;
        foreach (float wait in Press(F8)) { yield return wait; }
        Check("F8 opens the panel", _panel.IsOpen);
        Check("Game input is paused", CountEnabledActions() == 0, $"{actionsBefore} before, {CountEnabledActions()} now");
        Check("Cursor is free", Cursor.visible && Cursor.lockState == CursorLockMode.None);
        foreach (float wait in Screenshot("mods")) { yield return wait; }

        LiveToggle toggle = FindRow("ToggleTestMod.dll").LiveToggle!;
        Check("Live mod starts on", toggle.IsOn());
        foreach (float wait in Click("Now: on")) { yield return wait; }
        Check("Click turns the live mod off", !toggle.IsOn());
        foreach (float wait in Click("Now: off")) { yield return wait; }
        Check("Click turns the live mod on", toggle.IsOn());

        foreach (float wait in Click("Settings")) { yield return wait; }
        Check("Settings tab opens", _panel.CurrentTab == PanelTab.Settings);
        foreach (float wait in Click("5")) { yield return wait; }
        foreach (float wait in Press(Backspace)) { yield return wait; }
        foreach (float wait in Press((byte)'7')) { yield return wait; }
        foreach (float wait in Press(Enter)) { yield return wait; }
        Check("Typing changes a number", $"{TestSetting("Number")}" == "7", $"{TestSetting("Number")}");
        foreach (float wait in Click("7")) { yield return wait; }
        foreach (float wait in Press((byte)'X')) { yield return wait; }
        foreach (float wait in Press(Enter)) { yield return wait; }
        Check("Bad input keeps the old value", $"{TestSetting("Number")}" == "7", $"{TestSetting("Number")}");
        Check("Bad input is explained", _panel.SettingsRejection.Contains("7x", StringComparison.Ordinal), _panel.SettingsRejection);
        foreach (float wait in Screenshot("settings")) { yield return wait; }

        foreach (float wait in Click("7")) { yield return wait; }
        foreach (float wait in Press((byte)'8')) { yield return wait; }
        foreach (float wait in Click("on")) { yield return wait; }
        Check("Clicking another setting saves the text", $"{TestSetting("Number")}" == "78", $"{TestSetting("Number")}");

        MelonPreferences.GetEntry("ToggleTestMod", "Locked").BoxedValue = true;
        foreach (float wait in Click("Mods")) { yield return wait; }
        foreach (float wait in Click("Now: on")) { yield return wait; }
        Check("A locked mod can't be switched", toggle.IsOn());
        MelonPreferences.GetEntry("ToggleTestMod", "Locked").BoxedValue = false;

        foreach (float wait in Click("Log")) { yield return wait; }
        Check("Log tab opens", _panel.CurrentTab == PanelTab.Log);
        foreach (float wait in Screenshot("log-bottom")) { yield return wait; }
        WindowsInput.MoveMouse(new Vector2(Screen.width / 2f, Screen.height / 2f));
        for (int i = 0; i < 5; i++)
        {
            WindowsInput.ScrollUp();
            yield return 0.1f;
        }

        foreach (float wait in Screenshot("log-scrolled")) { yield return wait; }
        foreach (float wait in Click(">")) { yield return wait; }
        foreach (float wait in Screenshot("log-filtered")) { yield return wait; }

        foreach (float wait in Click("Mods")) { yield return wait; }
        foreach (float wait in Click("Next launch: on")) { yield return wait; }
        bool isPending = _savedChoices.Choices.Pending.TryGetValue(Ballistics, out bool isWantedOn) && !isWantedOn;
        Check("Click plans to turn Ballistics off", isPending);
        foreach (float wait in Screenshot("needs-restart")) { yield return wait; }

        foreach (float wait in Press(F8)) { yield return wait; }
        Check("F8 closes the panel", !_panel.IsOpen);
        Check("Game input is back", CountEnabledActions() == actionsBefore, $"{actionsBefore} before, {CountEnabledActions()} now");
        Check("Cursor is as it was", Cursor.visible == cursorBefore);
    }

    private IEnumerator<float> DisabledScenario()
    {
        Check("Ballistics is off", FindRow(Ballistics).Status == ModStatus.Off, $"{FindRow(Ballistics).Status}");
        Check("Ballistics did not load", MelonBase.FindMelon("IronNest Ballistics", FindRow(Ballistics).Info.Author) == null);
        Check("The changed setting was kept", $"{TestSetting("Number")}" == "78", $"{TestSetting("Number")}");
        foreach (float wait in Press(F8)) { yield return wait; }
        foreach (float wait in Click("Next launch: off")) { yield return wait; }
        Check("Click plans to turn Ballistics on", _savedChoices.Choices.IsWantedOn(FindRow(Ballistics).File!));
    }

    private IEnumerator<float> EnabledScenario()
    {
        Check("Ballistics is running again", FindRow(Ballistics).Status == ModStatus.Running, $"{FindRow(Ballistics).Status}");
        foreach (float wait in Press(F8)) { yield return wait; }
        foreach (float wait in Click("Disable all")) { yield return wait; }
        Check("Disable all plans every mod off", _savedChoices.Choices.Pending.Count == 2, $"{_savedChoices.Choices.Pending.Count}");
        foreach (float wait in Click("Restore previous")) { yield return wait; }
        Check("Restore previous undoes it", _savedChoices.Choices.Pending.Count == 0);
    }

    private IEnumerator<float> RecoveredScenario()
    {
        Check("The crashing mod is off", FindRow(CrashMod).Status == ModStatus.Off, $"{FindRow(CrashMod).Status}");
        Check("The other mods are off too", FindRow(Ballistics).Status == ModStatus.Off);
        foreach (float wait in Press(F8)) { yield return wait; }
        foreach (float wait in Click("Restore previous")) { yield return wait; }
        Check("Restore previous brings Ballistics back", _savedChoices.Choices.IsWantedOn(FindRow(Ballistics).File!));

        // Sorted by file name, so the crashing mod comes first.
        foreach (float wait in Click("Next launch: on")) { yield return wait; }
        Check("The crashing mod can stay off", !_savedChoices.Choices.IsWantedOn(FindRow(CrashMod).File!));
        foreach (float wait in Screenshot("recovered")) { yield return wait; }
    }

    // Needs so many files in the Mods folder that the list scrolls.
    private IEnumerator<float> ManyModsScenario()
    {
        foreach (float wait in Press(F8)) { yield return wait; }
        foreach (float wait in Screenshot("many")) { yield return wait; }

        // Below the panel but still on the screen, so that the click can reach it.
        Vector2 hiddenSwitch = _buttons["Next launch: on"].Find(place => place.y > Screen.height * 0.85f);
        Check("A switch is hidden below the panel", hiddenSwitch.y > 0 && hiddenSwitch.y < Screen.height, $"{hiddenSwitch.y}");

        int pendingBefore = _savedChoices.Choices.Pending.Count;
        foreach (float wait in ClickAt(hiddenSwitch)) { yield return wait; }
        Check("A hidden switch ignores clicks", _savedChoices.Choices.Pending.Count == pendingBefore);
        foreach (float wait in Press(F8)) { yield return wait; }
    }

    private static IEnumerable<float> Press(byte key)
    {
        WindowsInput.Key(key, isDown: true);
        yield return 0.15f;
        WindowsInput.Key(key, isDown: false);
        yield return 0.3f;
    }

    private IEnumerable<float> Click(string label)
    {
        if (!_buttons.TryGetValue(label, out List<Vector2>? places))
        {
            Check($"Button '{label}' is on the screen", false, string.Join(", ", _buttons.Keys));
            yield break;
        }

        foreach (float wait in ClickAt(places[0])) { yield return wait; }
    }

    private static IEnumerable<float> ClickAt(Vector2 place)
    {
        WindowsInput.MoveMouse(place);
        yield return 0.2f;
        WindowsInput.MouseButton(isDown: true);
        yield return 0.15f;
        WindowsInput.MouseButton(isDown: false);
        yield return 0.3f;
    }

    private IEnumerable<float> Screenshot(string name)
    {
        ScreenCapture.CaptureScreenshot(Path.Combine(_dataFolder, $"selftest-{name}.png"));
        yield return 1;
    }

    private void RememberButton(string label, Rect area)
    {
        if (Event.current.type != EventType.Repaint)
        {
            return;
        }

        if (_buttonsFrame != Time.frameCount)
        {
            _buttonsFrame = Time.frameCount;
            _buttons.Clear();

            // The first button of a frame is a tab, which is outside every group.
            _mouseOutsideGroups = Event.current.mousePosition;
        }

        if (!_buttons.TryGetValue(label, out List<Vector2>? places))
        {
            places = [];
            _buttons[label] = places;
        }

        // Positions inside a group are relative to it, and so is the mouse position. The difference tells how far the
        // group is from the corner of the screen. GUIToScreenPoint should do this but ignores the panel's scale.
        Vector2 groupOffset = _mouseOutsideGroups - Event.current.mousePosition;
        places.Add((area.center + groupOffset) * GUI.matrix.m00);
    }

    private ModRow FindRow(string fileName)
    {
        return _savedChoices.ReadCatalog().Find(row => row.File?.Name == fileName)
            ?? throw new InvalidOperationException($"{fileName} is not in the mod list.");
    }

    private static object? TestSetting(string name)
    {
        return MelonPreferences.GetEntry("ToggleTestMod", name)?.BoxedValue;
    }

    private static int CountEnabledActions()
    {
        return InputSystem.ListEnabledActions().Count;
    }

    private void Check(string name, bool isOk, string details = "")
    {
        _logger.Msg($"SELFTEST {(isOk ? "PASS" : "FAIL")} {name}{(details.Length > 0 ? $" ({details})" : "")}");
    }
}
