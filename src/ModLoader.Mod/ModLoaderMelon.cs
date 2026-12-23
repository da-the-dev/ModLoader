using MelonLoader;
using MelonLoader.Utils;
using ModLoader.Core;
using ModLoader.Mod.Ui;
using UnityEngine.InputSystem;

[assembly: MelonInfo(typeof(ModLoader.Mod.ModLoaderMelon), "ModLoader", "1.0.0", "ModLoader contributors")]
// The names MelonLoader prints in Latest.log: developer first, then game.
[assembly: MelonGame("Iron Nest", "Iron Nest Heavy Turret Simulator")]

namespace ModLoader.Mod;

/// <summary>
/// MelonLoader creates this class at startup and calls its On... methods, in the order they appear here.
/// It is a plugin because plugins load before the Mods folder is scanned.
/// </summary>
public sealed class ModLoaderMelon : MelonPlugin
{
    private const string MainMenuScene = "Main Menu";

    // Set in OnEarlyInitializeMelon, which runs before anything else.
    private LogBuffer _logBuffer = null!;
    private SafeStart _safeStart = null!;
    private SavedChoices _savedChoices = null!;

    // Set in OnInitializeMelon. Null if the game quits before that.
    private MelonPreferences_Entry<Key>? _panelKey;
    private Panel? _panel;

    /// <summary>First of all, so the log tab also shows what happens while mods load.</summary>
    public override void OnEarlyInitializeMelon()
    {
        string dataFolder = Path.Combine(MelonEnvironment.UserDataDirectory, "ModLoader");
        _logBuffer = LogCapture.Start();
        _safeStart = new SafeStart(dataFolder, LoggerInstance);
        _savedChoices = new SavedChoices(dataFolder, LoggerInstance);
    }

    /// <summary>The last moment before MelonLoader lists the files in the Mods folder.</summary>
    public override void OnPreModsLoaded()
    {
        if (_safeStart.ShouldDisableMods())
        {
            _savedChoices.DisableAll();
        }

        _savedChoices.Apply();
        _safeStart.LaunchStarted();
    }

    /// <summary>Unity is ready and the other mods have loaded.</summary>
    public override void OnInitializeMelon()
    {
        MelonPreferences_Category settings = MelonPreferences.CreateCategory("ModLoader");
        _panelKey = settings.CreateEntry("PanelKey", Key.F8, "Key that opens the panel");
        _panel = new Panel(_savedChoices, _logBuffer, LoggerInstance);
        MelonEvents.OnSceneWasLoaded.Subscribe(OnSceneLoaded);
#if SELF_TEST
        SelfTest.SelfTestRunner.Start(_panel, _savedChoices, LoggerInstance);
#endif
        LoggerInstance.Msg($"{Info.Name} {Info.Version} started. Press {PanelKey()} to open the panel.");
    }

    public override void OnUpdate()
    {
        if (_panel == null)
        {
            return;
        }

        // The game uses Unity's newer Input System, so the older Input.GetKeyDown throws an exception here.
        Keyboard keyboard = Keyboard.current;
        bool wasKeyPressed = keyboard != null && keyboard[PanelKey()].wasPressedThisFrame;
        if (wasKeyPressed && !_panel.IsTyping)
        {
            _panel.Toggle();
        }

        _panel.Update();
    }

    public override void OnGUI()
    {
        _panel?.Draw();
    }

    public override void OnApplicationQuit()
    {
        _panel?.Close();

        // Quitting during the loading screen isn't a crash.
        _safeStart.LaunchFinished();
    }

    // The Key enum has values that aren't real keys, and asking the keyboard for one throws an exception. Without this
    // check, choosing one in the settings would leave no way to open the panel and choose another.
    private Key PanelKey()
    {
        Key key = _panelKey?.Value ?? Key.None;
        bool isRealKey = key != Key.None && key != Key.IMESelected && key <= Key.F24;
        return isRealKey ? key : Key.F8;
    }

    private void OnSceneLoaded(int sceneNumber, string sceneName)
    {
        // The lock and the paused input belong to the old scene, so give them back now.
        _panel?.Close();

        if (sceneName == MainMenuScene)
        {
            _safeStart.LaunchFinished();
        }
    }
}
