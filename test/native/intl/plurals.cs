namespace tsonic.globals_csharp;
using System;

internal static class IntlPluralProbe
{
    internal static void Run()
    {
        var service = intl_icu.intl();
        using var plural = intl_plurals.nativePlural(service, "en_US", "cardinal", "precision-integer");
        if (intl_plurals.nativeSelect(plural, 1) != "one" || intl_plurals.nativeSelect(plural, 2) != "other")
            throw new Exception("plural rules");
        if (string.IsNullOrEmpty(intl_plurals.nativePluralLocale(service, "en-US")))
            throw new Exception("plural locale");
    }
}
