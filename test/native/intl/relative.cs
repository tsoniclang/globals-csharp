namespace tsonic.globals_csharp;
using System;

internal static class IntlRelativeProbe
{
    internal static void Run()
    {
        using var relative = intl_relative.nativeRelative(intl_icu.intl(), "en_US", "long");
        var result = intl_relative.nativeRender(relative, "always", -2, "day");
        if (intl_parts.nativePartsText(result) != "2 days ago")
            throw new Exception("relative time");
    }
}
