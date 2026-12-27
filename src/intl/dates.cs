namespace tsonic.globals_csharp;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using static intl_parts;

public static class intl_dates
{
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, int*, nint> udtitvfmt_resultAsValue = (delegate* unmanaged[Cdecl]<nint, int*, nint>)HostIcu.Symbol("udtitvfmt_resultAsValue");
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, double, char*, int, nint, int*, int> udat_formatForFields = (delegate* unmanaged[Cdecl]<nint, double, char*, int, nint, int*, int> )HostIcu.Symbol("udat_formatForFields");
    private unsafe static readonly delegate* unmanaged[Cdecl]<int*, nint> ufieldpositer_open = (delegate* unmanaged[Cdecl]<int*, nint> )HostIcu.Symbol("ufieldpositer_open");
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, void> ufieldpositer_close = (delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("ufieldpositer_close");
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, int*, int*, int> ufieldpositer_next = (delegate* unmanaged[Cdecl]<nint, int*, int*, int> )HostIcu.Symbol("ufieldpositer_next");
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, double, double, nint, int*, void> udtitvfmt_formatToResult = (delegate* unmanaged[Cdecl]<nint, double, double, nint, int*, void> )HostIcu.Symbol("udtitvfmt_formatToResult");

    public sealed class NativeDate : IDisposable
    {
        private readonly IcuCloser closeSingle = new("udat_close");
        private readonly IcuCloser closePair = new("udtitvfmt_close");
        internal nint Single, Pair;
        internal readonly string Zone, Locale;
        internal string? Cycle;
        internal NativeDate(string locale, string? zone, string date, string time, string skeleton)
        {
            Locale = locale;
            Zone = IcuPatterns.Zone(zone);
            byte[] id = IcuLocale.Utf8(locale);
            string pattern = skeleton.Length == 0 ? "" : IcuPatterns.Best(locale, skeleton);
            unsafe
            {
                var open = (delegate* unmanaged[Cdecl]<int, int, byte*, char*, int, char*, int, int*, nint> )HostIcu.Symbol("udat_open");
                int status = 0;
                try
                {
                    fixed (byte* p = id)
                    fixed (char* tz = Zone, fmt = pattern)
                        Single = open(skeleton.Length == 0 ? IcuPatterns.Style(time) : -2, skeleton.Length == 0 ? IcuPatterns.Style(date) : -2, p, tz, Zone.Length, skeleton.Length == 0 ? null : fmt, pattern.Length, &status);
                    if (status > 0 || Single == 0)
                        throw intl_icu.Invalid("Date format");
                    pattern = IcuPatterns.Pattern(Single);
                    Cycle = IcuPatterns.Cycle(pattern);
                    string interval = IcuPatterns.Skeleton(pattern);
                    status = 0;
                    fixed (byte* p = id)
                    fixed (char* tz = Zone, sk = interval)
                        Pair = ((delegate* unmanaged[Cdecl]<byte*, char*, int, char*, int, int*, nint> )HostIcu.Symbol("udtitvfmt_open"))(p, sk, interval.Length, tz, Zone.Length, &status);
                    if (status > 0 || Pair == 0)
                        throw intl_icu.Invalid("Date interval");
                }
                catch
                {
                    Dispose();
                    throw;
                }
            }
        }

        ~NativeDate()
        {
            Dispose();
        }

        public void Dispose()
        {
            closeSingle.Close(ref Single);
            closePair.Close(ref Pair);
            GC.SuppressFinalize(this);
        }
    }

    public static NativeDate nativeStyle(intl_icu.NativeIntl service, string locale, string? zone, string date, string time) => new(locale, zone, date, time, "");
    public static NativeDate nativePattern(intl_icu.NativeIntl service, string locale, string? zone, string skeleton) => new(locale, zone, "", "", skeleton);
    public static string nativeCalendar(NativeDate date)
    {
        try
        {
            ObjectDisposedException.ThrowIf(date.Single == 0, date);
            unsafe
            {
                nint calendar = ((delegate* unmanaged[Cdecl]<nint, nint> )HostIcu.Symbol("udat_getCalendar"))(date.Single);
                int status = 0;
                nint value = ((delegate* unmanaged[Cdecl]<nint, int*, nint> )HostIcu.Symbol("ucal_getType"))(calendar, &status);
                if (status > 0 || value == 0)
                    throw intl_icu.Invalid("Calendar type");
                string name = Marshal.PtrToStringUTF8(value)!;
                return name switch
                {
                    "gregorian" => "gregory",
                    "ethiopic-amete-alem" => "ethioaa",
                    _ => name
                };
            }
        }
        finally
        {
            GC.KeepAlive(date);
        }
    }

    public static string nativeSystem(NativeDate date) => intl_tags.nativeSystem(intl_icu.intl(), date.Locale);
    public static string nativeZone(NativeDate date) => date.Zone;
    public static string? nativeCycle(NativeDate date) => date.Cycle;
    private static double Time(long value)
    {
        if (value < -8640000000000000L || value > 8640000000000000L)
            throw intl_icu.Invalid("Date is outside its supported range");
        return value;
    }

    private static string Name(int id)
    {
        if (id < 0)
            return "literal";
        string[] names = ["era", "year", "month", "day", "hour", "hour", "minute", "second", "fractionalSecond", "weekday", "day", "weekday", "week", "week", "dayPeriod", "hour", "hour", "timeZoneName", "year", "weekday", "year", "day", "millisecond", "timeZoneName", "timeZoneName", "weekday", "month", "quarter", "quarter", "timeZoneName", "yearName", "timeZoneName", "timeZoneName", "timeZoneName", "relatedYear", "dayPeriod", "dayPeriod", "literal"];
        if (id >= names.Length)
            throw intl_icu.Invalid("Unknown date field");
        return names[id];
    }

    private static NativeParts Parts(string text, List<IcuFormatted.Field> positions, bool pair)
    {
        var output = new List<Part>();
        int at = 0;
        while (at < text.Length)
        {
            int stop = text.Length, side = -1, id = -1;
            foreach (var pos in positions)
            {
                if (pos.Category is not (1 or 4101))
                    continue;
                if (pos.End > text.Length)
                    throw intl_icu.Invalid("Invalid formatted date field");
                if (pos.Start > at)
                    stop = Math.Min(stop, pos.Start);
                else if (pos.End > at)
                {
                    stop = Math.Min(stop, pos.End);
                    if (pos.Category == 4101)
                        side = pos.Id;
                    else
                        id = pos.Id;
                }
            }

            string piece = text[at..stop];
            if (id < 0)
                piece = piece.Replace('\u202f', ' ');
            output.Add(new(Name(id), piece, null, pair ? side == 0 ? "startRange" : side == 1 ? "endRange" : "shared" : null));
            at = stop;
        }

        return new(output);
    }

    public static NativeParts nativeFormat(NativeDate date, long milliseconds)
    {
        try
        {
            ObjectDisposedException.ThrowIf(date.Single == 0, date);
            unsafe
            {
                var format = udat_formatForFields;
                int status = 0, n = format(date.Single, Time(milliseconds), null, 0, 0, &status);
                IcuPatterns.Check(n, status, "Date");
                char[] buffer = new char[checked(n + 1)];
                status = 0;
                nint cursor = ufieldpositer_open(&status);
                if (status > 0 || cursor == 0)
                {
                    if (cursor != 0)
                        ufieldpositer_close(cursor);
                    throw intl_icu.Invalid("Date field allocation");
                }

                try
                {
                    fixed (char* p = buffer)
                        n = format(date.Single, Time(milliseconds), p, buffer.Length, cursor, &status);
                    IcuPatterns.Check(n, status, "Formatting date");
                    var next = ufieldpositer_next;
                    var fields = new List<IcuFormatted.Field>();
                    int start = 0, end = 0, id;
                    while ((id = next(cursor, &start, &end)) >= 0)
                        fields.Add(new(1, id, start, end));
                    return Parts(new string (buffer, 0, n), fields, false);
                }
                finally
                {
                    ufieldpositer_close(cursor);
                }
            }
        }
        finally
        {
            GC.KeepAlive(date);
        }
    }

    public static NativeParts nativeRange(NativeDate date, long start, long end)
    {
        try
        {
            ObjectDisposedException.ThrowIf(date.Pair == 0, date);
            nint result = intl_numbers.OpenResult("udtitvfmt", out var closeResult);
            try
            {
                int status = 0;
                unsafe { udtitvfmt_formatToResult(date.Pair, Time(start), Time(end), result, &status); }
                if (status > 0)
                    throw intl_icu.Invalid("Formatting date range");
                unsafe
                {
                    nint value = IcuFormatted.Value(result, udtitvfmt_resultAsValue);
                    return Parts(IcuFormatted.Text(value), IcuFormatted.Fields(value), true);
                }
            }
            finally
            {
                closeResult.Close(ref result);
            }
        }
        finally
        {
            GC.KeepAlive(date);
        }
    }
}
