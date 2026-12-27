using MelonLoader;
using MelonLoader.Utils;
using ModLoader.Core;
using ModLoader.Mod.Clipboard;

[assembly: MelonInfo(typeof(ModLoader.Mod.ModLoaderMelon), "ModLoader", "1.4.0", "ModLoader contributors")]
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
    private ScoreBlock _scoreBlock = null!;

    // Set in OnInitializeMelon. Null if the game quits before that.
    private ClipboardTabs? _tabs;

    /// <summary>First of all, so the log tab also shows what happens while mods load.</summary>
    public override void OnEarlyInitializeMelon()
    {
        string dataFolder = Path.Combine(MelonEnvironment.UserDataDirectory, "ModLoader");
        _logBuffer = LogCapture.Start();
        _safeStart = new SafeStart(dataFolder, LoggerInstance);
        _savedChoices = new SavedChoices(dataFolder, LoggerInstance);
        _scoreBlock = new ScoreBlock(dataFolder, LoggerInstance);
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
        _scoreBlock.Start(HarmonyInstance);
        var updateCheck = new UpdateCheck(Info.Version, LoggerInstance);
        updateCheck.Start();
        _tabs = new ClipboardTabs(_savedChoices, _scoreBlock, updateCheck, _logBuffer, LoggerInstance);
        TextBoxKeys.Prepare(HarmonyInstance, LoggerInstance);
        MelonEvents.OnSceneWasLoaded.Subscribe(OnSceneLoaded);
#if SELF_TEST
        SelfTest.SelfTestRunner.Start(_tabs, _savedChoices, _scoreBlock, LoggerInstance);
#endif
        LoggerInstance.Msg($"{Info.Name} {Info.Version} started. Your mods are under Settings, on the Mods tab.");
    }

    public override void OnUpdate()
    {
        _scoreBlock.Update();
        _tabs?.Update();
    }

    public override void OnGUI()
    {
        TextBoxKeys.HandleEvent();
    }

    public override void OnApplicationQuit()
    {
        // Quitting during the loading screen isn't a crash.
        _safeStart.LaunchFinished();
    }

    private void OnSceneLoaded(int sceneNumber, string sceneName)
    {
        _tabs?.AddMissing();
        if (sceneName == MainMenuScene)
        {
            _safeStart.LaunchFinished();
        }
    }
}
