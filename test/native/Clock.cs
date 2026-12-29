namespace tsonic.globals_csharp;
using System;
using System.Threading;
using static performance_clock;

internal sealed class Clock : SynchronizationContext, IServiceProvider
{
    int active;
    Action? ready;
    public object GetService(Type type) => CancellationToken.None;
    public override void OperationStarted() => active++;
    public override void OperationCompleted() => active--;
    public override void Post(SendOrPostCallback call, object? state) => ready = () => call(state);

    private sealed class SelfEnding(NativeObserver observer) : IDisposable
    {
        internal int Releases;
        internal void Call()
        {
            nativeEnd(observer);
            if (Releases != 0) throw new Exception("Released during invocation");
        }
        public void Dispose() => Releases++;
    }

    static void Main()
    {
        var loop = new Clock();
        SetSynchronizationContext(loop);
        var observer = nativeObserver();
        int calls = 0;
        nativeRegister(observer, () => calls++);
        nativeRecord("a", "mark", 1, 0, "one");
        nativeObserve(observer, ["mark"], true, true);
        nativeRecord("b", "mark", 2, 0, null);
        if (loop.active != 0 || loop.ready == null || calls != 0) throw new Exception();
        loop.ready!();
        var records = nativeTake(observer);
        if (calls != 1 || nativeCount(records) != 2 || nativeDetail(records, 0) != "one") throw new Exception();
        nativeClear("mark", null);
        if (nativeCount(nativeTimeline()) != 0 || nativeCount(records) != 2) throw new Exception();
        nativeRecord("c", "mark", 3, 0, null);
        nativeEnd(observer);
        loop.ready!();
        var another = nativeObserver();
        var capture = new SelfEnding(another);
        nativeRegister(another, capture.Call);
        nativeObserve(another, ["measure"], false, false);
        var foreign = new Clock();
        loop.ready = null;
        SetSynchronizationContext(foreign);
        try { nativeRecord("d", "measure", 2, 3, null); }
        finally { SetSynchronizationContext(loop); }
        if (foreign.ready != null || loop.ready == null) throw new Exception("Wrong observer loop");
        loop.ready();
        if (capture.Releases != 1) throw new Exception("Observer did not run");
        nativeEnd(another);
        if (capture.Releases != 1) throw new Exception("Missing or duplicate release");
        if (calls != 1 || loop.active != 0 || nativeTimeOrigin() <= 0 || nativeNow() < 0) throw new Exception();
    }
}
