using System.Globalization;

namespace ModLoader.Core;

/// <summary>Turns the limits of a setting into choices, so the player can step through them instead of typing.</summary>
public static class RangeChoices
{
    private const int MostChoices = 20;

    /// <summary>
    /// Lists every whole number from the smallest to the largest, in the setting's own type. Empty if the setting can
    /// have decimals, or if stepping through all of them would take too long.
    /// </summary>
    public static IReadOnlyList<object> List(object smallest, object largest)
    {
        ArgumentNullException.ThrowIfNull(smallest);
        ArgumentNullException.ThrowIfNull(largest);

        // The type codes from SByte to UInt64 are exactly the whole-number types.
        Type type = smallest.GetType();
        TypeCode code = Type.GetTypeCode(type);
        bool isWholeNumber = !type.IsEnum && code >= TypeCode.SByte && code <= TypeCode.UInt64;
        if (!isWholeNumber)
        {
            return [];
        }

        // Decimal holds every whole number of every type exactly.
        decimal first = Convert.ToDecimal(smallest, CultureInfo.InvariantCulture);
        decimal last = Convert.ToDecimal(largest, CultureInfo.InvariantCulture);
        if (last - first >= MostChoices)
        {
            return [];
        }

        var choices = new List<object>();
        for (decimal number = first; number <= last; number++)
        {
            choices.Add(Convert.ChangeType(number, type, CultureInfo.InvariantCulture));
        }

        return choices;
    }
}
