namespace tsonic.globals_csharp;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

public static class @console
{
    private sealed class State
    {
        internal int Depth;
        internal readonly Dictionary<string, ulong> Counts = new();
        internal readonly Dictionary<string, long> Times = new();
    }
    [ThreadStatic] private static State? current;
    private static State Current => current ??= new State();
    private static void Line(bool error, string text)
    {
        var writer = error ? Console.Error : Console.Out;
        if (Current.Depth == 0) { writer.WriteLine(text); return; }
        string pad = new(' ', Current.Depth * 2);
        writer.WriteLine(pad + text.Replace("\n", "\n" + pad));
    }
    public static void nativeLog(string text) => Line(false, text);
    public static void nativeInfo(string text) => nativeLog(text);
    public static void nativeDebug(string text) => nativeLog(text);
    public static void nativeError(string text) => Line(true, text);
    public static void nativeWarn(string text) => nativeError(text);
    private static void Trace(string header)
    {
        string frames = Environment.StackTrace.TrimStart().Replace("\n   at ", "\n    at ");
        nativeError(header + "\n    " + frames);
    }
    public static void nativeTrace(string text) => Trace("Trace: " + text);
    public static void nativeTraceEmpty() => Trace("Trace");
    public static void nativeAssert(bool value) { if (!value) nativeError("Assertion failed"); }
    public static void nativeAssertText(bool value, string text) { if (!value) nativeError("Assertion failed: " + text); }
    public static void nativeCount() => nativeCountLabel("default");
    public static void nativeCountLabel(string label)
    {
        Current.Counts.TryGetValue(label, out ulong count);
        Current.Counts[label] = ++count;
        nativeLog(label + ": " + count.ToString(CultureInfo.InvariantCulture));
    }
    public static void nativeCountReset() => nativeCountResetLabel("default");
    public static void nativeCountResetLabel(string label)
    {
        if (Current.Counts.ContainsKey(label)) Current.Counts[label] = 0;
        else nativeError($"Warning: Count for '{label}' does not exist");
    }
    public static void nativeTime() => nativeTimeLabel("default");
    public static void nativeTimeLabel(string label)
    {
        if (!Current.Times.TryAdd(label, Stopwatch.GetTimestamp()))
            nativeError($"Warning: Label '{label}' already exists for console.time()");
    }
    private static void Elapsed(string label, bool end)
    {
        if (!Current.Times.TryGetValue(label, out long start))
        {
            nativeError($"Warning: No such label '{label}' for console.{(end ? "timeEnd" : "timeLog")}()");
            return;
        }
        if (end) Current.Times.Remove(label);
        long micros = Stopwatch.GetElapsedTime(start).Ticks / TimeSpan.TicksPerMicrosecond;
        string fraction = micros % 1000 == 0 ? "" : "." + (micros % 1000).ToString("D3", CultureInfo.InvariantCulture);
        nativeLog(label + ": " + (micros / 1000).ToString(CultureInfo.InvariantCulture) + fraction + "ms");
    }
    public static void nativeTimeLog() => nativeTimeLogLabel("default");
    public static void nativeTimeLogLabel(string label) => Elapsed(label, false);
    public static void nativeTimeEnd() => nativeTimeEndLabel("default");
    public static void nativeTimeEndLabel(string label) => Elapsed(label, true);
    public static void nativeGroupEmpty() => Current.Depth++;
    public static void nativeGroupCollapsedEmpty() => nativeGroupEmpty();
    public static void nativeGroup(string text) { nativeLog(text); nativeGroupEmpty(); }
    public static void nativeGroupCollapsed(string text) => nativeGroup(text);
    public static void nativeGroupEnd() { if (Current.Depth > 0) Current.Depth--; }
    public static void nativeDir(string text)
    {
        string q = !text.Contains('\'') ? "'" : !text.Contains('"') ? "\"" : !text.Contains('`') && !text.Contains('$') ? "`" : "'";
        string value = text.Replace("\\", "\\\\").Replace(q, "\\" + q)
            .Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t");
        nativeLog(q + value + q);
    }
}
