using System;
using System.IO;
using System.Threading.Tasks;
using static network_address;
using static network_socket;

internal static class Network
{
    static void Check(bool ok) { if (!ok) throw new Exception("network probe"); }
    static async Task Main()
    {
        if (numericAddress("127.1", 0, 0) != null || numericAddress("010.1.1.1", 0, 0) != null)
            throw new Exception("IPv4 shorthand");
        var local = numericAddress("127.0.0.1", 0, 0)!;
        Check(addressText(numericAddress("::1", 3, 8)!) == "::1");
        var resolved = await resolveHost("localhost", 80, 4, false, 0);
        Check(resolved.Length > 0 && addressPort(resolved[0]) == 80);
        var service = await resolveService(resolved[0]);
        Check(service.Length == 2);
        using var server = socketOpen(4, false);
        socketReuse(server, true);
        socketBind(server, local);
        socketListen(server, 2);
        using var client = socketOpen(4, false);
        var listener = socketReadable(server);
        if (!socketStart(client, socketName(server, false))) await socketWritable(client);
        socketConnected(client);
        await listener;
        using var peer = socketAccept(server)!;
        Check(socketIdle(peer) && socketRead(peer, 16, false) == null);
        var ready = socketReadable(peer);
        Check(socketWrite(client, [1,2,3], 1) == 2);
        await ready;
        Check(socketRead(peer, 16, false) is [2,3]);
        socketEnd(client, false);
        await socketReadable(peer);
        Check(socketRead(peer, 16, false) is []);
        using var udp = socketOpen(4, true);
        socketBind(udp, local);
        using var sender = socketOpen(4, true);
        ready = socketReadable(udp);
        Check(socketSend(sender, [], socketName(udp, false)));
        await ready;
        Check(packetData(socketReceive(udp)!) is []);
        using var unix = socketOpen(0, false);
        var path = Path.Join(".temp", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        socketBind(unix, unixAddress(path));
        File.Delete(path);
        File.WriteAllText(path, "replacement");
        socketClose(unix);
        Check(File.Exists(path));
        File.Delete(path);
        await Tls.Check();
        Pool.Probe();
        Console.WriteLine("Network probe passed");
    }
}
