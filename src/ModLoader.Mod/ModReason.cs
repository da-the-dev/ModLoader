using System.Reflection;
using MelonLoader;

namespace ModLoader.Mod;

/// <summary>
/// Reads the explanations a mod can give about itself. They are public string properties on the mod's main class, found
/// by name like those of <see cref="LiveToggle"/>. All of them are optional.
/// </summary>
internal static class ModReason
{
    /// <summary>Why the mod can't be switched right now, or null.</summary>
    public static string? CannotToggle(MelonBase? melon) => Read(melon, "CannotToggleReason");

    /// <summary>Why the mod loaded but keeps itself off, or null.</summary>
    public static string? Inactive(MelonBase? melon) => Read(melon, "InactiveReason");

    private static string? Read(MelonBase? melon, string name)
    {
        PropertyInfo? property = melon?.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        if (property?.PropertyType != typeof(string) || property.GetGetMethod() == null)
        {
            return null;
        }

        try
        {
            string? reason = property.GetValue(melon) as string;
            return string.IsNullOrWhiteSpace(reason) ? null : reason;
        }
        catch (TargetInvocationException)
        {
            // The mod's own code failed. The list can do without an explanation.
            return null;
        }
    }
}
