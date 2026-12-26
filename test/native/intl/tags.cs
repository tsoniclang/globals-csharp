namespace tsonic.globals_csharp;
using System;

internal static class IntlTagsProbe
{
    internal static void Run()
    {
        var service = intl_icu.intl();
        string id = intl_tags.nativeOptions(service, "en-US", "gregory", "latn", null);
        if (intl_locale.nativeKeyword(service, id, "ca") != "gregory" || intl_locale.nativeKeyword(service, id, "nu") != "latn")
            throw new Exception("locale overrides");
        if (intl_tags.nativeSystem(service, id) != "latn")
            throw new Exception("numbering system");
    }
}
