namespace tsonic.globals_csharp;
using System;

internal static class IntlCollatorProbe
{
    internal static void Run()
    {
        try
        {
            _ = new IcuCloser("tsonic_missing_close");
            throw new Exception("missing close must fail at resolution");
        }
        catch (InvalidOperationException e) when (e.Message.Contains("tsonic_missing_close")) { }

        using var c = intl_collator.nativeCollator(intl_icu.intl(), "en-US", "sort", null);
        intl_collator.nativeAttributes(c, "variant", true, false, null);
        if (!intl_collator.nativeNumeric(c) || intl_collator.nativeCompare(c, "item2", "item10") >= 0)
            throw new Exception("numeric collation");
        c.Dispose();
        if (c.Handle != 0) throw new Exception("collator still open");
    }
}
