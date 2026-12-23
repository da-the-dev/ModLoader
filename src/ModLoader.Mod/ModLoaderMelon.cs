using MelonLoader;
using MelonLoader.Utils;
using ModLoader.Core;

[assembly: MelonInfo(typeof(ModLoader.Mod.ModLoaderMelon), "ModLoader", "0.1.0", "ModLoader contributors")]
// The names MelonLoader prints in Latest.log: developer first, then game.
[assembly: MelonGame("Iron Nest", "Iron Nest Heavy Turret Simulator")]

namespace ModLoader.Mod;

/// <summary>
/// MelonLoader creates this class at startup and calls its On... methods.
/// It is a plugin because plugins start before the Mods folder is scanned.
/// </summary>
public sealed class ModLoaderMelon : MelonPlugin
{
    public override void OnInitializeMelon()
    {
        int enabledCount = 0;
        int disabledCount = 0;

        foreach (string path in Directory.GetFiles(MelonEnvironment.ModsDirectory))
        {
            if (ModFileName.IsEnabled(path))
            {
                enabledCount++;
            }
            else if (ModFileName.IsDisabled(path))
            {
                disabledCount++;
            }
        }

        LoggerInstance.Msg(
            $"{Info.Name} {Info.Version} started. Mod files: {enabledCount} enabled, {disabledCount} disabled.");
    }
}
