using System.Globalization;

namespace ModLoader.Core;

/// <summary>
/// Turns a setting's value into text for the settings editor and back. Uses the invariant culture, so the
/// decimal separator is always a point.
/// </summary>
public static class SettingText
{
    public static bool IsSupported(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        return type == typeof(bool) || type == typeof(string) || type.IsEnum || IsNumber(type);
    }

    /// <summary>Returns false, with a null value, if the text isn't a valid value of the type.</summary>
    public static bool TryParse(Type type, string text, out object? value)
    {
        value = null;
        if (text == null || !IsSupported(type))
        {
            return false;
        }

        if (type.IsEnum)
        {
            return TryParseEnum(type, text, out value);
        }

        // Without this, "1,5" would be read as 15 because a comma can separate thousands.
        if (IsNumber(type) && text.Contains(','))
        {
            return false;
        }

        object parsed;
        try
        {
            parsed = Convert.ChangeType(text, type, CultureInfo.InvariantCulture);
        }
        catch (Exception error) when (error is FormatException or OverflowException)
        {
            return false;
        }

        // Too large a float or double becomes infinity instead of raising OverflowException.
        if (parsed is float single && !float.IsFinite(single))
        {
            return false;
        }

        if (parsed is double number && !double.IsFinite(number))
        {
            return false;
        }

        value = parsed;
        return true;
    }

    public static string Format(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
    }

    private static bool IsNumber(Type type)
    {
        // An enum reports the type code of the integer behind it, but it isn't a number here.
        if (type.IsEnum)
        {
            return false;
        }

        // The type codes from SByte to Decimal are exactly the built-in number types.
        TypeCode code = Type.GetTypeCode(type);
        return code >= TypeCode.SByte && code <= TypeCode.Decimal;
    }

    private static bool TryParseEnum(Type type, string text, out object? value)
    {
        value = null;
        string[] names = [text];

        // A [Flags] enum can hold several names at once, written as "Read, Write".
        if (type.IsDefined(typeof(FlagsAttribute), inherit: false))
        {
            names = text.Split(", ");
        }

        foreach (string name in names)
        {
            // Only exact names pass. Enum.Parse alone would also accept numbers.
            if (!Enum.IsDefined(type, name))
            {
                return false;
            }
        }

        value = Enum.Parse(type, string.Join(',', names));
        return true;
    }
}
