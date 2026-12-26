namespace tsonic.globals_csharp;
using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

public static unsafe partial class @date
{
    [StructLayout(LayoutKind.Sequential)]
    private struct BrokenDown
    {
        internal int Sec, Min, Hour, Day, Month, Year, Weekday, YearDay, Daylight;
        internal long Offset;
        internal nint Zone;
    }

    private static partial class Unix
    {
        [LibraryImport("libc", EntryPoint = "gmtime_r")]
        internal static partial BrokenDown* Utc(long* seconds, BrokenDown* output);
        [LibraryImport("libc", EntryPoint = "localtime_r")]
        internal static partial BrokenDown* Local(long* seconds, BrokenDown* output);
    }

    private static readonly string[] Days = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];
    private static readonly string[] Months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
    private static long Seconds(long ms) => ms >= 0 ? ms / 1000 : (ms - 999) / 1000;
    private static BrokenDown Parts(long seconds, bool utc)
    {
        BrokenDown result = default;
        BrokenDown* found = utc ? Unix.Utc(&seconds, &result) : Unix.Local(&seconds, &result);
        if (found == null)
            throw new ArgumentOutOfRangeException(nameof(seconds));
        return result;
    }

    private static long Offset(long seconds) => Parts(seconds, false).Offset;
    public static long nativeNow() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    public static int nativeLocalOffset(long milliseconds) => checked((int)Offset(Seconds(milliseconds)));
    public static long nativeLocalInstant(long milliseconds)
    {
        long sec = Seconds(milliseconds), before = Offset(sec - 172800), after = Offset(sec + 172800);
        long shift = before != after && Offset(sec - before) != before && Offset(sec - after) == after ? after : before;
        return milliseconds - shift * 1000;
    }

    private static string Date(BrokenDown tm, bool utc)
    {
        long year = (long)tm.Year + 1900;
        string y = (year < 0 ? "-" : "") + Math.Abs(year).ToString("D4", CultureInfo.InvariantCulture);
        return utc ? FormattableString.Invariant($"{Days[tm.Weekday]}, {tm.Day:D2} {Months[tm.Month]} {y}") : FormattableString.Invariant($"{Days[tm.Weekday]} {Months[tm.Month]} {tm.Day:D2} {y}");
    }

    private static string Clock(BrokenDown tm) => FormattableString.Invariant($"{tm.Hour:D2}:{tm.Min:D2}:{tm.Sec:D2}");
    private static string Local(BrokenDown tm)
    {
        string zone = Marshal.PtrToStringUTF8(tm.Zone) ?? "";
        long minutes = Math.Abs(tm.Offset) / 60;
        return FormattableString.Invariant($"{Clock(tm)} GMT{(tm.Offset < 0 ? '-' : '+')}{minutes / 60:D2}{minutes % 60:D2} ({zone})");
    }

    public static string nativeToUTCString(long ms)
    {
        var tm = Parts(Seconds(ms), true);
        return Date(tm, true) + " " + Clock(tm) + " GMT";
    }

    public static string nativeToString(long ms)
    {
        var tm = Parts(Seconds(ms), false);
        return Date(tm, false) + " " + Local(tm);
    }

    public static string nativeToDateString(long ms) => Date(Parts(Seconds(ms), false), false);
    public static string nativeToTimeString(long ms) => Local(Parts(Seconds(ms), false));
}
