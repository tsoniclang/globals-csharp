namespace tsonic.globals_csharp;
using System;
using TimerHandle = timers_handles.NativeTimer;

public static class @timers
{
    public static TimerHandle nativeSetTimeout(Action callback, uint milliseconds) =>
        new(callback, milliseconds, false);

    public static TimerHandle nativeSetInterval(Action callback, uint milliseconds) =>
        new(callback, milliseconds, true);

    public static TimerHandle nativeSetImmediate(Action callback) =>
        new(callback, 0, false);

    public static void nativeQueueMicrotask(Action callback) =>
        nativeSetImmediate(callback);

    public static void nativeCancel(TimerHandle timer) => timer.Cancel();
    public static void nativeRefresh(TimerHandle timer) => timer.Refresh();
    public static bool nativeHasRef(TimerHandle timer) => timer.HasRef;
    public static void nativeRef(TimerHandle timer) => timer.SetRef(true);
    public static void nativeUnref(TimerHandle timer) => timer.SetRef(false);
    public static bool nativeCancelled(TimerHandle timer) => timer.Cancelled;
}
