namespace tsonic.globals_csharp;
using System;

internal static class IntlValuesProbe
{
    internal static void Run()
    {
        var service = intl_icu.intl();
        try { intl_values.nativeSelected(service, ["en_US"]); throw new Exception("bad tag selected"); }
        catch (ArgumentException error) when (error.Message == "Invalid language tag") { }
        try { intl_values.nativeGetCanonicalLocales(service, ["fr", "en_US"]); throw new Exception("bad tag accepted"); }
        catch (ArgumentException error) when (error.Message == "Invalid language tag") { }
        try { intl_tags.nativeOverride(service, "en", "Language", "!"); throw new Exception("bad option accepted"); }
        catch (ArgumentException error) when (error.Message.StartsWith("ERR_INVALID_ARG_VALUE: ")) { }
        string[] tags = intl_values.nativeGetCanonicalLocales(service, new string[] { "en-us", "en-US", "fr" });
        if (tags.Length != 2 || tags[0] != "en-US")
            throw new Exception("canonical locales");
        if (Array.IndexOf(intl_values.nativeSupportedValuesOf(service, "unit"), "kilometer") < 0)
            throw new Exception("units");
        if (string.IsNullOrEmpty(intl_values.nativeSelected(service, new string[] { "en-US" })))
            throw new Exception("selected locale");
    }
}
