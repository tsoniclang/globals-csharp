namespace tsonic.globals_csharp;
using System;
using System.Collections.Generic;

internal static class IntlPartsProbe
{
    internal static void Run()
    {
        var parts = new intl_parts.NativeParts(new List<intl_parts.Part> { new("integer", "1", null, "startRange"), new("literal", ",", null, "shared") });
        if (intl_parts.nativePartsCount(parts) != 2 || intl_parts.nativePartsText(parts) != "1," || intl_parts.nativeType(parts, 0) != "integer" || intl_parts.nativeSource(parts, 1) != "shared")
            throw new Exception("parts");
        try
        {
            intl_parts.nativeValue(parts, 2);
            throw new Exception("missing bounds error");
        }
        catch (ArgumentOutOfRangeException)
        {
        }
    }
}
