namespace tsonic.globals_csharp;
using System;
using System.Threading;
using static network_pool;
using static network_socket;

internal sealed class Pool : SynchronizationContext, IServiceProvider
{
    private readonly CancellationTokenSource stop = new();
    public object GetService(Type type) => stop.Token;
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static WeakReference SaveAndForget(NativeSocket socket, ulong timeout)
    {
        var pool = new NativePool(1, 1, timeout, true, false);
        saveIdle(pool, "orphan", socket, null);
        return new WeakReference(pool);
    }

    private static void CheckLifetime(ulong timeout)
    {
        using var socket = socketOpen(4, false);
        var weak = SaveAndForget(socket, timeout);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        if (weak.IsAlive || !socketClosed(socket)) throw new Exception("retained idle pool");
    }

    internal static void Probe()
    {
        var loop = new Pool();
        SetSynchronizationContext(loop);
        try
        {
            CheckLifetime(0);
            CheckLifetime(60_000_000_000);
            var idle = new NativePool(1, 2, 0, false, true);
            using var a = socketOpen(4, false);
            using var b = socketOpen(4, false);
            using var c = socketOpen(4, false);
            saveIdle(idle, "a", a, null);
            saveIdle(idle, "a", b, null);
            saveIdle(idle, "c", c, null);
            if (!socketClosed(a) || socketClosed(b)) throw new Exception("pool per-key limit");
            makeRoom(idle, 1);
            if (!socketClosed(b) || socketClosed(c)) throw new Exception("pool total limit");
            if (idleSocket(takeIdle(idle, "c")!) != c) throw new Exception("pool checkout");
            saveIdle(idle, "c", c, null);
            loop.stop.Cancel();
            if (!socketClosed(c)) throw new Exception("pool shutdown");
        }
        finally { loop.stop.Dispose(); SetSynchronizationContext(null); }
    }
}
