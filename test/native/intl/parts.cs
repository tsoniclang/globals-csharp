namespace tsonic.globals_csharp;
using System;

internal static class IntlPartsProbe
{
    internal static void Run()
    {
        using var fmt = intl_numbers.nativeNumber(intl_icu.intl(), "en_US", "precision-integer");
        var parts = intl_numbers.nativeRange(fmt, 1, 2, false);
        uint count = intl_parts.nativePartsCount(parts);
        if (count < 3 || intl_parts.nativeType(parts, 0) != "integer" ||
            intl_parts.nativeSource(parts, 0) != "startRange" || intl_parts.nativeSource(parts, 1) != "shared" ||
            intl_parts.nativeSource(parts, count - 1) != "endRange")
            throw new Exception("parts");
        try
        {
            intl_parts.nativeValue(parts, count);
            throw new Exception("missing bounds error");
        }
        catch (ArgumentException e) when (e.Message == "ERR_INVALID_ARG_VALUE: Formatted part index")
        {
        }
    }
}
