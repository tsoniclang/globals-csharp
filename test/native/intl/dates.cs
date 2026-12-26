using System;

internal static class IntlDateProbe
{
    internal static void Run()
    {
        using var format = intl_dates.nativeStyle(intl_icu.intl(), "en_US", "UTC", "short", "");
        string text = intl_parts.nativePartsText(intl_dates.nativeFormat(format, 0));
        if (text != "1/1/70")
            throw new Exception("date format " + text);
        if (intl_dates.nativeZone(format) != "UTC" || intl_dates.nativeCalendar(format) != "gregory")
            throw new Exception("date defaults");
        if (intl_parts.nativePartsCount(intl_dates.nativeRange(format, 0, 86400000)) == 0)
            throw new Exception("date range");
    }
}
