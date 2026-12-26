namespace tsonic.globals_csharp;
using System;

internal static class IntlNumberProbe
{
    internal static void Run()
    {
        var service = intl_icu.intl();
        using var format = intl_numbers.nativeNumber(service, "en_US", "precision-integer");
        if (intl_numbers.nativeFormatNumber(format, 1234.4) != "1,234")
            throw new Exception("number format");
        if (intl_parts.nativePartsText(intl_numbers.nativeRender(format, 1234.4, false)) != "1,234")
            throw new Exception("number parts");
        if (intl_numbers.nativeCurrencyDigits(service, "USD") != 2)
            throw new Exception("currency precision");
        var decimalParts = intl_numbers.nativeDecimal(service, "en_US", "precision-integer", "12345678901234567890");
        if (!intl_parts.nativePartsText(decimalParts).Contains("12,345"))
            throw new Exception("exact decimal");
    }
}
