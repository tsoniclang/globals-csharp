using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using static network_address;

public static partial class network_socket
{
    public sealed class NativeSocket : IDisposable
    {
        private Socket? socket;
        private readonly CancellationTokenRegistration ending;
        internal Socket Raw => socket ?? throw new IOException("EBADF: Socket is closed");
        internal bool Closed => socket == null;
        internal Task? Connecting;
        internal bool Listener;
        internal Socket? Accepted;
        internal IDisposable? Transport { get; set; }
        internal BoundPath? Bound;

        internal NativeSocket(Socket value)
        {
            socket = value;
            try
            {
                value.Blocking = false;
                if (SynchronizationContext.Current is IServiceProvider services &&
                    services.GetService(typeof(CancellationToken)) is CancellationToken end)
                    ending = end.Register(Dispose);
            }
            catch { Dispose(); throw; }
        }

        public void Dispose()
        {
            var value = Interlocked.Exchange(ref socket, null);
            if (value == null) return;
            ending.Unregister();
            value.Dispose();
            Accepted?.Dispose();
            Transport?.Dispose();
            Bound?.Release();
        }
    }

    internal static bool Busy(SocketException error) =>
        error.SocketErrorCode is SocketError.WouldBlock or SocketError.IOPending or SocketError.InProgress;
    private static bool Gone(SocketException error) =>
        error.SocketErrorCode is SocketError.ConnectionReset or SocketError.NotConnected;

    public static NativeSocket socketOpen(int family, bool datagram) =>
        new(new Socket(family switch { 4 => AddressFamily.InterNetwork, 6 => AddressFamily.InterNetworkV6,
            _ => AddressFamily.Unix }, datagram ? SocketType.Dgram : SocketType.Stream, ProtocolType.Unspecified));

    public static bool socketClosed(NativeSocket sock) => sock.Closed;
    public static void socketClose(NativeSocket sock) => sock.Dispose();
    public static bool socketIdle(NativeSocket sock)
    {
        if (sock.Closed) return false;
        try { return !sock.Raw.Poll(0, SelectMode.SelectRead) && !sock.Raw.Poll(0, SelectMode.SelectError); }
        catch (SocketException) { return false; }
    }

    public static void socketBind(NativeSocket sock, NativeAddress address)
    {
        if (address.Point is UnixDomainSocketEndPoint path && addressText(address) is [not '\0', ..] name)
        {
            var bound = new BoundPath(path, name);
            sock.Raw.Bind(bound);
            bound.Remember();
            sock.Bound = bound;
        }
        else sock.Raw.Bind(address.Point);
    }

    public static NativeAddress socketName(NativeSocket sock, bool peer) =>
        new((peer ? sock.Raw.RemoteEndPoint : sock.Raw.LocalEndPoint)
            ?? throw new IOException("ENOTCONN: No socket address"));

    public static void socketListen(NativeSocket sock, int backlog)
    {
        sock.Raw.Listen(backlog);
        sock.Listener = true;
    }

    public static NativeSocket? socketAccept(NativeSocket sock)
    {
        if (Interlocked.Exchange(ref sock.Accepted, null) is { } ready) return new(ready);
        try { return new(sock.Raw.Accept()); }
        catch (SocketException e) when (Busy(e) || e.SocketErrorCode == SocketError.ConnectionAborted) { return null; }
    }

    public static bool socketStart(NativeSocket sock, NativeAddress address)
    {
        var task = sock.Raw.ConnectAsync(address.Point);
        if (task.IsCompletedSuccessfully) return true;
        sock.Connecting = task;
        return false;
    }

    public static void socketConnected(NativeSocket sock)
    {
        var task = sock.Connecting;
        sock.Connecting = null;
        task?.GetAwaiter().GetResult();
    }

    public static void socketDisconnect(NativeSocket sock) => sock.Raw.Disconnect(true);
    public static void socketEnd(NativeSocket sock, bool closing)
    {
        try { sock.Raw.Shutdown(SocketShutdown.Send); }
        catch (SocketException e) when (closing && Gone(e)) { }
    }

    public static async Task socketDelay(uint milliseconds)
    {
        while (milliseconds > int.MaxValue)
        {
            await Task.Delay(int.MaxValue).ConfigureAwait(false);
            milliseconds -= int.MaxValue;
        }
        await Task.Delay((int)milliseconds).ConfigureAwait(false);
    }

    public static async Task socketReadable(NativeSocket sock)
    {
        var socket = sock.Raw;
        if (sock.Listener)
        {
            if (sock.Accepted != null) return;
            var accepted = await socket.AcceptAsync();
            if (sock.Closed || Interlocked.CompareExchange(ref sock.Accepted, accepted, null) != null)
                accepted.Dispose();
            return;
        }
        // Peeking one byte also wakes on a zero-length datagram without consuming it.
        if (!socket.Poll(0, SelectMode.SelectRead))
            await socket.ReceiveAsync(new byte[1].AsMemory(), SocketFlags.Peek).ConfigureAwait(false);
    }

    public static async Task socketWritable(NativeSocket sock)
    {
        if (sock.Connecting is { } connection)
        {
            await connection.ConfigureAwait(false);
            return;
        }
        // A zero-byte send can succeed on a full socket. Only poll after a short write.
        while (!sock.Raw.Poll(0, SelectMode.SelectWrite) && !sock.Raw.Poll(0, SelectMode.SelectError))
            await Task.Delay(1).ConfigureAwait(false);
    }

    public static byte[]? socketRead(NativeSocket sock, uint count, bool closing)
    {
        var socket = sock.Raw;
        if (!socket.Poll(0, SelectMode.SelectRead)) return null;
        var bytes = GC.AllocateUninitializedArray<byte>(checked((int)count));
        try
        {
            int n = socket.Receive(bytes);
            Array.Resize(ref bytes, n);
            return bytes;
        }
        catch (SocketException e) when (Busy(e)) { return null; }
        catch (SocketException e) when (closing && Gone(e)) { return []; }
    }

    public static uint socketWrite(NativeSocket sock, ReadOnlySpan<byte> data, uint offset)
    {
        if (offset > data.Length) throw new IOException("ERR_OUT_OF_RANGE: Offset exceeds byte count");
        if (offset == data.Length) return 0;
        try
        {
            int n = sock.Raw.Send(data[(int)offset..]);
            return n != 0 ? (uint)n : throw new IOException("EPIPE: Write returned zero");
        }
        catch (SocketException e) when (Busy(e)) { return 0; }
    }
}
