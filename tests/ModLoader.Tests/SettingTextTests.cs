using System.Globalization;
using ModLoader.Core;

namespace ModLoader.Tests;

public class SettingTextTests
{
    private enum Color
    {
        Red,
        Green,
    }

    [Flags]
    private enum Access
    {
        None = 0,
        Read = 1,
        Write = 2,
    }

    [Fact]
    public void Formatted_values_parse_back_in_any_culture()
    {
        object[] values =
        [
            true, "a, b", "", Color.Green, Access.None, Access.Read | Access.Write,
            (sbyte)-1, (byte)255, (short)-2, (ushort)2, -3, 3u, long.MinValue, ulong.MaxValue,
            0.1f, float.MaxValue, 1.5, double.MinValue, 12345.6789m,
        ];
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            // German writes 1.5 as "1,5".
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            foreach (object value in values)
            {
                Assert.True(SettingText.IsSupported(value.GetType()));
                Assert.True(SettingText.TryParse(value.GetType(), SettingText.Format(value), out object? parsed));
                Assert.Equal(value, parsed);
            }

            Assert.Equal("1.5", SettingText.Format(1.5));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Theory]
    [InlineData(typeof(bool), "yes")]
    [InlineData(typeof(int), "")]
    [InlineData(typeof(int), "1.5")]
    [InlineData(typeof(int), "2147483648")]
    [InlineData(typeof(byte), "-1")]
    [InlineData(typeof(float), "1e39")]
    [InlineData(typeof(float), "NaN")]
    [InlineData(typeof(double), "Infinity")]
    [InlineData(typeof(double), "-1e400")]
    [InlineData(typeof(double), "1,5")]
    [InlineData(typeof(decimal), "1,5")]
    [InlineData(typeof(Color), "Blue")]
    [InlineData(typeof(Color), "1")]
    [InlineData(typeof(Color), "Red, Green")]
    [InlineData(typeof(Color), "")]
    [InlineData(typeof(Access), "3")]
    [InlineData(typeof(Access), "Read, Delete")]
    [InlineData(typeof(DateTime), "2026-01-01")]
    public void Bad_text_is_rejected(Type type, string text)
    {
        Assert.False(SettingText.TryParse(type, text, out object? value));
        Assert.Null(value);
    }

    [Theory]
    [InlineData(typeof(char))]
    [InlineData(typeof(DateTime))]
    [InlineData(typeof(int?))]
    [InlineData(typeof(int[]))]
    public void Other_types_are_not_supported(Type type)
    {
        Assert.False(SettingText.IsSupported(type));
    }
}
