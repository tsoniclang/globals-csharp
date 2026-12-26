namespace tsonic.globals_csharp;
using System;
using System.Threading.Tasks;
internal static class SignalProbe
{
    internal static async Task Main()
    {
        var signal = events_wake.nativeSignal();
        events_wake.nativeWake(signal);
        await events_wake.nativeWait(signal);
        var pending = events_wake.nativeWait(signal);
        if (pending.IsCompleted) throw new Exception("signal did not reset");
        events_wake.nativeWake(signal);
        await pending;
        events_wake.nativeWake(signal);
        events_wake.nativeWake(signal);
        await events_wake.nativeWait(signal);
        if (events_wake.nativeWait(signal).IsCompleted) throw new Exception("signal did not coalesce");
    }
}
