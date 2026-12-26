namespace tsonic.globals_csharp;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using static network_address;
using static network_socket;

internal static class Pressure
{
    static async Task Main()
    {
        using var listener = socketOpen(4, false);
        socketBind(listener, numericAddress("127.0.0.1", 0, 0)!);
        socketListen(listener, 1);
        using var other = socketOpen(4, false);
        try { socketBind(other, socketName(listener, false)); throw new Exception("Duplicate bind"); }
        catch (IOException e) when (e.Message.StartsWith("EADDRINUSE:")) {}
        using var client = socketOpen(4, false);
        socketSetBuffer(client, true, 65536);
        if (!socketStart(client, socketName(listener, false))) await socketWritable(client);
        socketConnected(client);
        await socketReadable(listener);
        using var peer = socketAccept(listener)!;
        const int size = 65536, groups = 3200;
        int waits = 0;
        async Task Send()
        {
            byte[] bytes = new byte[size];
            for (int i = 0; i < groups; i++)
            {
                Array.Fill(bytes, (byte)i);
                uint offset = 0;
                while (offset < size)
                {
                    uint n = socketWrite(client, bytes, offset);
                    if (n == 0) { waits++; await socketWritable(client); }
                    else offset += n;
                }
            }
            socketEnd(client, false);
        }
        var sending = Send();
        using var self = Process.GetCurrentProcess();
        var start = self.TotalProcessorTime;
        await Task.Delay(350);
        Console.WriteLine($"CPU while reader paused {self.TotalProcessorTime - start}");
        int total = 0;
        while (true)
        {
            var data = socketRead(peer, size, false);
            if (data == null) { await socketReadable(peer); continue; }
            if (data.Length == 0) break;
            foreach (byte value in data)
                if (value != (byte)(total++ / size)) throw new Exception("Reordered bytes");
        }
        await sending;
        if (total != groups * size || waits == 0) throw new Exception("Missing pressure or lost data");
        Console.WriteLine($"Delivered {total} bytes with {waits} waits");
    }
}
