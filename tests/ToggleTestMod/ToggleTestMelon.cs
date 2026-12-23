using MelonLoader;

[assembly: MelonInfo(typeof(ToggleTestMod.ToggleTestMelon), "ToggleTestMod", "1.0.0", "ModLoader contributors")]
[assembly: MelonGame("Iron Nest", "Iron Nest Heavy Turret Simulator")]

namespace ToggleTestMod;

public enum Season
{
    Winter,
    Spring,
    Summer,
}

/// <summary>Supports live toggling and has one setting of each kind the panel can edit.</summary>
public sealed class ToggleTestMelon : MelonMod
{
    private bool _modEnabled = true;

    public bool ModEnabled
    {
        get => _modEnabled;
        set
        {
            _modEnabled = value;
            LoggerInstance.Msg($"Turned {(value ? "on" : "off")} live.");
        }
    }

    public override void OnInitializeMelon()
    {
        MelonPreferences_Category settings = MelonPreferences.CreateCategory("ToggleTestMod");
        settings.CreateEntry("Switch", true);
        settings.CreateEntry("Number", 5);
        settings.CreateEntry("Words", "hello");
        settings.CreateEntry("Season", Season.Spring);
        LoggerInstance.Msg("ToggleTestMod started.");
    }
}
