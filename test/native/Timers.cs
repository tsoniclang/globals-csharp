namespace tsonic.globals_csharp;
using System;
using System.Collections.Concurrent;
using System.Threading;

internal sealed class Timers : SynchronizationContext, IServiceProvider, IDisposable
{
    readonly BlockingCollection<Action> queue = new();
    readonly CancellationTokenSource stop = new();
    readonly int thread = Environment.CurrentManagedThreadId;
    int active, released, fired;

    public object GetService(Type type) => type == typeof(CancellationToken) ? stop.Token : throw new Exception();
    public override void Post(SendOrPostCallback call, object? state) => queue.Add(() => call(state));
    public override void OperationStarted() => active++;
    public override void OperationCompleted() => Check(--active >= 0);

    sealed class Callback(Timers owner, Action action) : IDisposable
    {
        public void Call() { Check(Environment.CurrentManagedThreadId == owner.thread); owner.fired++; action(); }
        public void Dispose() { Check(Environment.CurrentManagedThreadId == owner.thread); owner.released++; }
    }

    static void Check(bool ok) { if (!ok) throw new Exception("timer mismatch"); }
    void Pump()
    {
        if (!queue.TryTake(out var item, 2000)) throw new TimeoutException();
        item();
    }

    void Run()
    {
        Action Count() => new Callback(this, () => {}).Call;
        var once = timers.nativeSetImmediate(Count());
        Check(fired == 0 && active == 0 && timers.nativeHasRef(once));
        Pump();
        Check(fired == 1 && released == 1 && active == 0 && !timers.nativeHasRef(once) && !timers.nativeCancelled(once));
        var stale = timers.nativeSetImmediate(Count());
        timers.nativeRefresh(stale);
        Pump();
        Check(fired == 1);
        timers.nativeCancel(stale);
        timers.nativeCancel(stale);
        Check(released == 2 && active == 0);
        timers_handles.NativeTimer? interval = null;
        interval = timers.nativeSetInterval(new Callback(this, () =>
        {
            timers.nativeCancel(interval!);
            Check(released == 2);
        }).Call, 1);
        while (fired < 2) Pump();
        Check(released == 3 && timers.nativeCancelled(interval) && active == 0);
        var large = timers.nativeSetTimeout(Count(), uint.MaxValue);
        timers.nativeUnref(large);
        Check(!timers.nativeHasRef(large) && active == 0);
        timers.nativeRef(large);
        Check(timers.nativeHasRef(large) && active == 0);
        var socket = websocket_lifetime.launch(Count());
        Pump();
        Check(released == 3 && active == 0 && fired == 3);
        timers.nativeCancel(socket);
        Check(released == 3);
        Pump();
        Check(released == 4 && active == 0);
        var second = websocket_lifetime.launch(Count());
        Pump();
        timers.nativeCancel(second);
        stop.Cancel();
        Pump();
        Check(released == 6 && fired == 4 && !timers.nativeHasRef(large) && active == 0);
    }

    public void Dispose() { queue.Dispose(); stop.Dispose(); }
    static void Main()
    {
        using var loop = new Timers();
        SetSynchronizationContext(loop);
        try { loop.Run(); }
        finally { SetSynchronizationContext(null); }
    }
}
