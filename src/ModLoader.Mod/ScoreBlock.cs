using HarmonyLib;
using Il2Cpp;
using MelonLoader;
using ModLoader.Core;
using UnityEngine;

namespace ModLoader.Mod;

/// <summary>
/// Keeps scores off the leaderboards while any mod is loaded, and for the rest of a run that was started with mods.
/// The game sends scores to a leaderboard of its own and to Steam's.
/// </summary>
internal sealed class ScoreBlock
{
    private const float SecondsBetweenChecks = 1;

    // Harmony patches have to be static, so they need a way to reach the one block there is.
    private static ScoreBlock? _current;

    private readonly MelonLogger.Instance _logger;
    private readonly ModdedRuns _moddedRuns;
    private float _nextCheck;
    private bool _hasReportedSaveError;

    public ScoreBlock(string dataFolder, MelonLogger.Instance logger)
    {
        _logger = logger;
        _moddedRuns = new ModdedRuns(Path.Combine(dataFolder, "modded-runs.json"), out string? problem);
        if (problem != null)
        {
            logger.Warning(problem);
        }
    }

    /// <summary>False if the game has changed so much that scores can't be stopped.</summary>
    public bool Works { get; private set; }

    /// <summary>Counts every loaded mod, even one that is switched off live, because it could be switched back on.</summary>
    public static bool AreModsRunning => MelonBase.RegisteredMelons.Any(melon => melon is not ModLoaderMelon);

    public bool IsRunModded => _moddedRuns.Contains(CurrentRun());

    private bool ShouldBlock => AreModsRunning || IsRunModded;

    public void Start(HarmonyLib.Harmony harmony)
    {
        _current = this;
        try
        {
            Patch(harmony, typeof(LeaderboardManager), nameof(LeaderboardManager.Leaderboard_CompleteRun), nameof(BeforeCompleteRun));
            Patch(
                harmony,
                typeof(SteamLeaderboardScoreController),
                nameof(SteamLeaderboardScoreController.SubmitScoreInternal),
                nameof(BeforeSteamScore));
            Works = true;
        }
#pragma warning disable CA1031 // After a game update anything could be missing. The rest of ModLoader must still work.
        catch (Exception error)
#pragma warning restore CA1031
        {
            _logger.Error($"Scores can't be kept off the leaderboards. The game may have changed: {error}");
        }
    }

    /// <summary>Call this every frame. The game gives a run its ID a moment after it starts.</summary>
    public void Update()
    {
        if (Time.unscaledTime < _nextCheck)
        {
            return;
        }

        _nextCheck = Time.unscaledTime + SecondsBetweenChecks;
        MarkRun();
    }

    /// <summary>Remembers the current run if mods are running.</summary>
    public void MarkRun()
    {
        string? run = CurrentRun();
        if (run == null || !AreModsRunning || _moddedRuns.Contains(run))
        {
            return;
        }

        try
        {
            _moddedRuns.Add(run);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // This is tried again every second, and one line in the log is enough.
            if (!_hasReportedSaveError)
            {
                _hasReportedSaveError = true;
                _logger.Error($"Could not save that this run was played with mods. Trying again: {error.Message}");
            }
        }
    }

    private static string? CurrentRun()
    {
        LeaderboardManager manager = LeaderboardManager.Instance;
        if (manager == null || manager.CurrentRun == null)
        {
            return null;
        }

        return RunId.Read(manager.CurrentRun);
    }

    // Late, so that a mod with its own block goes first. Then __runOriginal says that the score is stopped already.
    private static void Patch(HarmonyLib.Harmony harmony, Type type, string method, string prefix)
    {
        var patch = new HarmonyMethod(typeof(ScoreBlock), prefix) { priority = Priority.VeryLow };
        harmony.Patch(AccessTools.Method(type, method), prefix: patch);
    }

    // Harmony skips the game's method when this returns false.
    private static bool BeforeCompleteRun(Il2CppSystem.Action onCompleted, bool __runOriginal)
    {
        if (!__runOriginal || _current is not { ShouldBlock: true })
        {
            return __runOriginal;
        }

        _current._logger.Msg("This run's score was not sent, because it was played with mods.");

        // The game waits for this before it carries on.
        onCompleted?.Invoke();
        return false;
    }

    private static bool BeforeSteamScore(bool __runOriginal)
    {
        if (!__runOriginal || _current is not { ShouldBlock: true })
        {
            return __runOriginal;
        }

        _current._logger.Msg("The score was not sent to Steam, because mods are running.");
        return false;
    }
}
