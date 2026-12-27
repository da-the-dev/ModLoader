using System.Runtime.InteropServices;
using MelonLoader;
using ModLoader.Core;

namespace ModLoader.Mod;

/// <summary>
/// Notices when the previous launch never reached the main menu and offers to start with all mods off.
/// </summary>
internal sealed class SafeStart(string dataFolder, MelonLogger.Instance logger)
{
    private const string BoxTitle = "ModLoader: the last launch failed";
    private const int AnswerNo = 7;

    private static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(20);

    private readonly LaunchMarker _marker = new(Path.Combine(dataFolder, "launch-in-progress"));

    /// <summary>True if the mods should be turned off. May wait for the player to answer.</summary>
    public bool ShouldDisableMods()
    {
        if (!_marker.Exists)
        {
            return false;
        }

        logger.Warning("The previous launch did not reach the main menu.");
        bool startWithModsOff = AskPlayer() != AnswerNo;
        logger.Msg(startWithModsOff ? "Starting with all mods off." : "Starting with mods as they are.");
        return startWithModsOff;
    }

    public void LaunchStarted()
    {
        TryFile(_marker.Write);
    }

    /// <summary>Call this when the main menu is up or the player quits normally.</summary>
    public void LaunchFinished()
    {
        TryFile(_marker.Delete);
    }

    // Without a marker we only lose the offer at the next launch, so the game should carry on.
    private void TryFile(Action action)
    {
        try
        {
            action();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.Warning($"Crash detection won't work this time: {error.Message}");
        }
    }

    // The game can't draw anything yet, so this uses a Windows message box. No answer counts as yes: the player may
    // be looking at a black screen with the box hidden behind it.
    private static int AskPlayer()
    {
        const uint YesNoButtons = 0x4;
        const uint WarningIcon = 0x30;
        const uint BringToFront = 0x10000;

        // Windows has MessageBoxTimeout, but Wine ignores its time limit and waits forever.
        using var timer = new Timer(_ => AnswerYes(), null, AnswerTimeout, Timeout.InfiniteTimeSpan);
        return MessageBox(
            IntPtr.Zero,
            "The game closed before reaching the main menu last time. A mod may have caused it.\n\n"
                + "Start with all mods off? You can bring them back with \"Restore previous\" on the Mods tab in the game's settings. "
                + "Mods in subfolders stay on.\n\n"
                + $"With no answer in {AnswerTimeout.TotalSeconds} seconds, mods will be off.",
            BoxTitle,
            YesNoButtons | WarningIcon | BringToFront);
    }

    // Does what clicking the Yes button does. If the player has already answered, there is no box to find.
    private static void AnswerYes()
    {
        const string MessageBoxClass = "#32770";
        const uint ButtonPressed = 0x0111;
        const nint YesButton = 6;

        IntPtr box = FindWindow(MessageBoxClass, BoxTitle);
        if (box != IntPtr.Zero)
        {
            PostMessage(box, ButtonPressed, YesButton, 0);
        }
    }

    [DllImport("user32.dll", EntryPoint = "MessageBoxW", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int MessageBox(IntPtr owner, string text, string caption, uint type);

    [DllImport("user32.dll", EntryPoint = "FindWindowW", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern IntPtr FindWindow(string className, string title);

    [DllImport("user32.dll", EntryPoint = "PostMessageW")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool PostMessage(IntPtr window, uint message, nint wordParameter, nint longParameter);
}
