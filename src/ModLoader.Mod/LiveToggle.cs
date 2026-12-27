using System.Reflection;
using MelonLoader;

namespace ModLoader.Mod;

/// <summary>
/// Turns a running mod on or off without a restart. A mod supports this by having a public
/// "bool ModEnabled { get; set; }" on its main class, and optionally "bool CanToggleNow { get; }".
/// They are found by name, so mods don't need a reference to ModLoader.
/// </summary>
internal sealed class LiveToggle
{
    private readonly MelonBase _melon;
    private readonly PropertyInfo _modEnabled;
    private readonly PropertyInfo? _canToggleNow;

    // Kept apart, so that a read that works again doesn't hide a switch that failed.
    private readonly Dictionary<string, string> _readErrors = [];
    private string? _switchError;

    private LiveToggle(MelonBase melon, PropertyInfo modEnabled, PropertyInfo? canToggleNow)
    {
        _melon = melon;
        _modEnabled = modEnabled;
        _canToggleNow = canToggleNow;
    }

    /// <summary>What is going wrong in the mod's own code, or null.</summary>
    public string? Error => _switchError ?? _readErrors.Values.FirstOrDefault();

    /// <summary>Returns null if the mod doesn't support live toggling.</summary>
    public static LiveToggle? Find(MelonBase melon)
    {
        PropertyInfo? modEnabled = FindBool(melon, "ModEnabled");
        if (modEnabled?.GetGetMethod() == null || modEnabled.GetSetMethod() == null)
        {
            return null;
        }

        return new LiveToggle(melon, modEnabled, FindBool(melon, "CanToggleNow"));
    }

    public bool IsOn()
    {
        return Read(_modEnabled);
    }

    public bool CanToggleNow()
    {
        return _canToggleNow == null || Read(_canToggleNow);
    }

    public void Set(bool isOn)
    {
        // The mod may have locked itself since the button was drawn, for example because a shell was fired.
        if (!CanToggleNow())
        {
            return;
        }

        try
        {
            _modEnabled.SetValue(_melon, isOn);
            _switchError = null;
        }
        catch (TargetInvocationException error)
        {
            _switchError = Describe(error);
            _melon.LoggerInstance.Error($"Could not turn the mod {(isOn ? "on" : "off")}: {error.InnerException}");
        }
    }

    // A getter that fails counts as false, so a broken CanToggleNow locks the switch.
    private bool Read(PropertyInfo property)
    {
        try
        {
            bool value = property.GetValue(_melon) is true;
            _readErrors.Remove(property.Name);
            return value;
        }
        catch (TargetInvocationException error)
        {
            _readErrors[property.Name] = Describe(error);
            return false;
        }
    }

    private static string Describe(TargetInvocationException error)
    {
        return error.InnerException?.Message ?? error.Message;
    }

    private static PropertyInfo? FindBool(MelonBase melon, string name)
    {
        PropertyInfo? property = melon.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        return property?.PropertyType == typeof(bool) ? property : null;
    }
}
