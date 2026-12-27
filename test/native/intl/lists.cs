namespace tsonic.globals_csharp;
using System;

internal static class IntlListProbe
{
    internal static void Run()
    {
        var parts = intl_lists.nativeList(intl_icu.intl(), "en_US", "conjunction", "long", new string[] { "A", "B", "C" });
        if (intl_parts.nativePartsText(parts) != "A, B, and C")
            throw new Exception("formatted list");
        if (intl_parts.nativeType(parts, 0) != "element")
            throw new Exception("list part");
    }
}
