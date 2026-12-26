namespace tsonic.globals_csharp;
using System;

internal static class IntlAllProbe
{
    public static void Main()
    {
        DateProbe.Run();
        IntlPartsProbe.Run();
        IntlLocaleProbe.Run();
        IntlTagsProbe.Run();
        IntlValuesProbe.Run();
        IntlCollatorProbe.Run();
        IntlSegmentProbe.Run();
        IntlListProbe.Run();
        IntlNumberProbe.Run();
        IntlPluralProbe.Run();
        IntlRelativeProbe.Run();
        IntlDisplayProbe.Run();
        IntlDateProbe.Run();
        Console.WriteLine("13 Intl and Date native probes passed");
    }
}
