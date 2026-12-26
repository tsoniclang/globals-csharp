namespace tsonic.globals_csharp;
using System;

internal static class IntlDisplayProbe
{
    internal static void Run()
    {
        using var names = intl_display.nativeNames(intl_icu.intl(), "en_US", "long", "dialect");
        if (string.IsNullOrEmpty(intl_display.nativeDisplay(names, "region", "code", "US")))
            throw new Exception("region name");
        if (string.IsNullOrEmpty(intl_display.nativeDisplay(names, "dateTimeField", "code", "year")))
            throw new Exception("date field name");
        try
        {
            intl_display.nativeDisplay(names, "region", "code", "0000");
            throw new Exception("invalid region accepted");
        }
        catch (ArgumentException)
        {
        }
    }
}
