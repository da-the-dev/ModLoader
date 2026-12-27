using MelonLoader;
using MelonLoader.Preferences;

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
    private MelonPreferences_Entry<bool>? _isLocked;
    private MelonPreferences_Entry<bool>? _isInactive;

    public bool IsBroken { get; set; }

    public bool CanToggleNow => IsBroken ? throw new InvalidOperationException("broken on purpose") : _isLocked?.Value != true;

    public string CannotToggleReason => _isLocked?.Value != true ? "" : "The test has locked it, and this text is long enough to wrap.";

    public string InactiveReason => _isInactive?.Value == true ? "The test told it to rest." : "";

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
        _isLocked = settings.CreateEntry("Locked", false);
        _isInactive = settings.CreateEntry("Inactive", false);
        settings.CreateEntry("Number", 5, description: "Any whole number. This text explains the setting, and it is long enough to need two lines.");
        settings.CreateEntry("Level", 4, validator: new ValueRange<int>(1, 5));
        settings.CreateEntry("Share", 0.5, validator: new ValueRange<double>(0, 1));
        settings.CreateEntry("Words", "hello");
        settings.CreateEntry("Season", Season.Spring);
        LoggerInstance.Msg("ToggleTestMod started.");
    }
}
