namespace tsonic.globals_csharp;
using System;
using System.Globalization;

public static class @number
{
    public static long? nativeParseInteger(string text) => nativeParseRadix(text, 10);

    public static long? nativeParseRadix(string text, int radix)
    {
        if (radix is < 2 or > 36) return null;
        var digits = text.AsSpan().Trim();
        bool negative = digits.StartsWith("-");
        if (negative || digits.StartsWith("+")) digits = digits[1..];
        if (digits.IsEmpty) return null;
        ulong limit = negative ? 1UL << 63 : long.MaxValue;
        ulong value = 0;
        foreach (char c in digits)
        {
            uint d = c switch
            {
                >= '0' and <= '9' => (uint)(c - '0'),
                >= 'A' and <= 'Z' => (uint)(c - 'A' + 10),
                >= 'a' and <= 'z' => (uint)(c - 'a' + 10),
                _ => 36
            };
            if (d >= radix || value > (limit - d) / (uint)radix) return null;
            value = value * (uint)radix + d;
        }
        return negative ? unchecked(-(long)value) : (long)value;
    }

    public static double? nativeParseFloat(string text)
    {
        var input = text.AsSpan().Trim();
        if (input is "Infinity" or "+Infinity") return double.PositiveInfinity;
        if (input is "-Infinity") return double.NegativeInfinity;
        if (input.ContainsAnyExcept("0123456789+-.eE")) return null;
        return double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value : null;
    }

    public static bool nativeIsFinite(double value) => double.IsFinite(value);
    public static bool nativeIsNaN(double value) => double.IsNaN(value);
}
