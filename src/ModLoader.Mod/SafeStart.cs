using System.Runtime.InteropServices;
using MelonLoader;
using ModLoader.Core;

namespace ModLoader.Mod;

/// <summary>
/// Notices when the previous launch never reached the main menu and offers to start with all mods off.
/// </summary>
internal sealed class SafeStart(string dataFolder, MelonLogger.Instance logger)
{
    private const uint AnswerTimeoutInMilliseconds = 20_000;
    private const int AnswerNo = 7;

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

        return MessageBoxTimeout(
            IntPtr.Zero,
            "The game closed before reaching the main menu last time. A mod may have caused it.\n\n"
                + "Start with all mods off? You can bring them back with \"Restore previous\" in the mod panel.\n\n"
                + "With no answer in 20 seconds, mods will be off.",
            "ModLoader",
            YesNoButtons | WarningIcon | BringToFront,
            languageId: 0,
            AnswerTimeoutInMilliseconds);
    }

    [DllImport("user32.dll", EntryPoint = "MessageBoxTimeoutW", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int MessageBoxTimeout(
        IntPtr owner, string text, string caption, uint type, ushort languageId, uint timeoutInMilliseconds);
}
