namespace tsonic.globals_csharp;
using System;

internal static class IntlSegmentProbe
{
    internal static void Run()
    {
        var segments = intl_segmenter.nativeSegments(intl_icu.intl(), "en_US", "word", "A 😀 cat");
        if (intl_segmenter.nativeSegmentCount(segments) < 3 || intl_segmenter.nativeSegmentText(segments, 0) != "A" || intl_segmenter.nativeSegmentWord(segments, 0) != true)
            throw new Exception("word segment");
        var graphemes = intl_segmenter.nativeSegments(intl_icu.intl(), "en_US", "grapheme", "😀x");
        if (intl_segmenter.nativeSegmentStart(graphemes, 1) != 2 || intl_segmenter.nativeSegmentWord(graphemes, 0) != null)
            throw new Exception("UTF-16 offset");
        try { intl_segmenter.nativeSegmentStart(graphemes, 2); throw new Exception("accepted invalid segmenter input"); }
        catch (ArgumentException e) when (e.Message == "ERR_INVALID_ARG_VALUE: Invalid segment index") { }
    }
}
