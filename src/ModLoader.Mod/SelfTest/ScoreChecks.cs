using System.Runtime.InteropServices;
using HarmonyLib;
using Il2Cpp;
using Il2CppInterop.Runtime;

namespace ModLoader.Mod.SelfTest;

/// <summary>
/// Ends a run the way the game does and looks at whether the score would be sent. A guard behind every other patch
/// stops it in any case, so a test never puts a score on a leaderboard.
/// </summary>
internal static class ScoreChecks
{
    private static int _timesSent;
    private static int _timesFinished;

    public static void Run(ScoreBlock scoreBlock, HarmonyLib.Harmony harmony, Action<string, bool, string> check)
    {
        AddGuard(harmony, typeof(LeaderboardManager), nameof(LeaderboardManager.Leaderboard_CompleteRun));
        AddGuard(harmony, typeof(SteamLeaderboardScoreController), nameof(SteamLeaderboardScoreController.SubmitScoreInternal));
        check("The score patches are in place", scoreBlock.Works, "");

        LeaderboardManager manager = LeaderboardManager.Instance;
        LeaderboardRunData before = manager.CurrentRun;
        try
        {
            manager.CurrentRun = new LeaderboardRunData();
            check("A run without an ID is recognized", RunId.Read(manager.CurrentRun) == null, "");
            var newRun = Guid.NewGuid();
            WriteRunId(manager.CurrentRun, newRun);
            check("The game's run ID is read correctly", RunId.Read(manager.CurrentRun) == newRun.ToString(), "");
            if (ScoreBlock.AreModsRunning)
            {
                CheckWithMods(scoreBlock, manager, check);
            }
            else
            {
                CheckWithoutMods(scoreBlock, manager, check);
            }
        }
        finally
        {
            manager.CurrentRun = before;
        }
    }

    private static void CheckWithMods(ScoreBlock scoreBlock, LeaderboardManager manager, Action<string, bool, string> check)
    {
        FinishRun(manager);
        check("With mods, no score is sent", _timesSent == 0, $"{_timesSent}");
        check("The game is told once that the run is finished", _timesFinished == 1, $"{_timesFinished}");
        SubmitToSteam();
        check("With mods, no Steam score is sent", _timesSent == 0, $"{_timesSent}");

        scoreBlock.MarkRun();
        check("The run is remembered", scoreBlock.IsRunModded, "");

        // The launch without mods looks for this run.
        File.WriteAllText(RunFile, RunId.Read(manager.CurrentRun));
    }

    private static void CheckWithoutMods(ScoreBlock scoreBlock, LeaderboardManager manager, Action<string, bool, string> check)
    {
        check("A new run is not marked", !scoreBlock.IsRunModded, "");
        FinishRun(manager);
        check("Without mods, the score would be sent", _timesSent == 1, $"{_timesSent}");
        SubmitToSteam();
        check("Without mods, the Steam score would be sent", _timesSent == 2, $"{_timesSent}");

        WriteRunId(manager.CurrentRun, Guid.Parse(File.ReadAllText(RunFile)));
        check("The run from the launch with mods is still marked", scoreBlock.IsRunModded, "");
        FinishRun(manager);
        check("Its score is not sent", _timesSent == 2, $"{_timesSent}");
    }

    private static string RunFile =>
        Path.Combine(MelonLoader.Utils.MelonEnvironment.UserDataDirectory, "ModLoader", "selftest-run.txt");

    private static void FinishRun(LeaderboardManager manager)
    {
        Action onCompleted = () => _timesFinished++;
        manager.Leaderboard_CompleteRun(onCompleted);
    }

    private static void WriteRunId(LeaderboardRunData run, Guid id)
    {
        IntPtr address = RunId.AddressOf(run);
        Marshal.WriteByte(address + OffsetInNullable("hasValue"), 1);
        Marshal.StructureToPtr(id, address + OffsetInNullable("value"), fDeleteOld: false);
    }

    private static int OffsetInNullable(string field)
    {
        // The game counts from the start of an object, which has two pointers in front of its fields.
        int header = 2 * IntPtr.Size;
        IntPtr nullableGuid = Il2CppClassPointerStore<Il2CppSystem.Nullable<Il2CppSystem.Guid>>.NativeClassPtr;
        return (int)IL2CPP.il2cpp_field_get_offset(IL2CPP.GetIl2CppField(nullableGuid, field)) - header;
    }

    // Not through the component the game uses, because the main menu may not have one.
    private static void SubmitToSteam()
    {
        var item = new UnityEngine.GameObject("ModLoader score test");
        item.SetActive(false);
        item.AddComponent<SteamLeaderboardScoreController>().SubmitScoreInternal(forceUpdate: false);
        UnityEngine.Object.Destroy(item);
    }

    private static void AddGuard(HarmonyLib.Harmony harmony, Type type, string method)
    {
        var guard = new HarmonyMethod(typeof(ScoreChecks), nameof(StopAndCount)) { priority = Priority.Last };
        harmony.Patch(AccessTools.Method(type, method), prefix: guard);
    }

    private static bool StopAndCount(bool __runOriginal)
    {
        if (__runOriginal)
        {
            _timesSent++;
        }

        return false;
    }
}
