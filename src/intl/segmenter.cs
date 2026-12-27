namespace tsonic.globals_csharp;
using System;
using System.Collections.Generic;

public static class intl_segmenter
{
    private unsafe static readonly delegate* unmanaged[Cdecl]<int, byte*, char*, int, int*, nint> ubrk_open = (delegate* unmanaged[Cdecl]<int, byte*, char*, int, int*, nint> )HostIcu.Symbol("ubrk_open");
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, void> ubrk_close = (delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("ubrk_close");
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, int> ubrk_next = (delegate* unmanaged[Cdecl]<nint, int> )HostIcu.Symbol("ubrk_next");
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, int> ubrk_getRuleStatus = (delegate* unmanaged[Cdecl]<nint, int> )HostIcu.Symbol("ubrk_getRuleStatus");

    internal sealed record Segment(string Text, uint Start, bool? Word);
    public sealed class NativeSegments
    {
        internal readonly List<Segment> Entries;
        internal NativeSegments(List<Segment> entries)
        {
            Entries = entries;
        }
    }

    public static NativeSegments nativeSegments(intl_icu.NativeIntl service, string locale, string granularity, string text)
    {
        unsafe
        {
            var open = ubrk_open;
            var close = ubrk_close;
            var next = ubrk_next;
            var rule = ubrk_getRuleStatus;
            int mode = granularity == "grapheme" ? 0 : granularity == "word" ? 1 : 3;
            byte[] name = IcuLocale.Utf8(locale);
            fixed (byte* id = name)
            fixed (char* units = text)
            {
                int status = 0;
                nint iterator = open(mode, id, units, text.Length, &status);
                if (status > 0 || iterator == 0)
                {
                    if (iterator != 0)
                        close(iterator);
                    throw intl_icu.Invalid("Cannot segment text");
                }

                try
                {
                    var list = new List<Segment>();
                    int start = 0;
                    while (true)
                    {
                        int end = next(iterator);
                        if (end == -1)
                            break;
                        if (end <= start || end > text.Length)
                            throw intl_icu.Invalid("Invalid segment boundary");
                        list.Add(new Segment(text.Substring(start, end - start), (uint)start, mode == 1 ? rule(iterator) >= 100 : null));
                        start = end;
                    }

                    return new(list);
                }
                finally
                {
                    close(iterator);
                }
            }
        }
    }

    private static Segment At(NativeSegments values, uint index)
    {
        if (index >= values.Entries.Count)
            throw intl_icu.Invalid("Invalid segment index");
        return values.Entries[(int)index];
    }

    public static uint nativeSegmentCount(NativeSegments values) => checked((uint)values.Entries.Count);
    public static string nativeSegmentText(NativeSegments values, uint index) => At(values, index).Text;
    public static uint nativeSegmentStart(NativeSegments values, uint index) => At(values, index).Start;
    public static bool? nativeSegmentWord(NativeSegments values, uint index) => At(values, index).Word;
}
