namespace tsonic.globals_csharp;
using System;

internal static class IntlLocaleProbe
{
    internal static void Run()
    {
        var service = intl_icu.intl();
        string locale = intl_locale.nativeLocale(service, "en-us-u-ca-gregory");
        if (intl_locale.nativeLocaleTag(service, locale) != "en-US-u-ca-gregory")
            throw new Exception("canonical locale");
        if (intl_locale.nativeLanguage(service, locale) != "en" || intl_locale.nativeRegion(service, locale) != "US")
            throw new Exception("locale fields");
        if (intl_locale.nativeKeyword(service, locale, "ca") != "gregory")
            throw new Exception("calendar");
    }
}
