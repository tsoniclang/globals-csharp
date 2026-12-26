namespace tsonic.globals_csharp;
using System;

internal static class IntlDateProbe
{
    internal static void Run()
    {
        try
        {
            using var bad = intl_dates.nativeStyle(intl_icu.intl(), "en_US", "Not/AZone", "short", "");
            throw new Exception("invalid zone accepted");
        }
        catch (ArgumentException error) when (error.Message.StartsWith("ERR_INVALID_ARG_VALUE:", StringComparison.Ordinal)) { }
        using var format = intl_dates.nativeStyle(intl_icu.intl(), "en_US", "UTC", "short", "");
        string text = intl_parts.nativePartsText(intl_dates.nativeFormat(format, 0));
        if (text != "1/1/70")
            throw new Exception("date format " + text);
        if (intl_dates.nativeZone(format) != "UTC" || intl_dates.nativeCalendar(format) != "gregory")
            throw new Exception("date defaults");
        if (intl_parts.nativePartsCount(intl_dates.nativeRange(format, 0, 86400000)) == 0)
            throw new Exception("date range");
        try { intl_dates.nativeFormat(format, 8640000000000001L); throw new Exception("accepted invalid dates input"); }
        catch (ArgumentException e) when (e.Message == "ERR_INVALID_ARG_VALUE: Date is outside its supported range") { }
    }
}
