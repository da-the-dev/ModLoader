using System.Diagnostics;
using MelonLoader;

[assembly: MelonInfo(typeof(CrashTestMod.CrashTestMelon), "CrashTestMod", "1.0.0", "ModLoader contributors")]
[assembly: MelonGame("Iron Nest", "Iron Nest Heavy Turret Simulator")]

namespace CrashTestMod;

/// <summary>Kills the game while it starts, to test how ModLoader recovers.</summary>
public sealed class CrashTestMelon : MelonMod
{
    public override void OnInitializeMelon()
    {
        LoggerInstance.Msg("CrashTestMod is about to kill the game.");
        Process.GetCurrentProcess().Kill();
    }
}
