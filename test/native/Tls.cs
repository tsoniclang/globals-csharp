using System;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using static network_address;
using static network_socket;
using static network_context;
using static network_tls;

internal static class Tls
{
    internal static async Task Check()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var cert = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        var plain = tlsContext(true, false, true, 0x303, 0x304);
        var mutual = tlsContext(true, true, true, 0x303, 0x304);
        var client = tlsContext(false, false, true, 0x303, 0x304);
        var identity = tlsContext(false, false, true, 0x303, 0x304);
        foreach (var config in new[] { plain, mutual, client, identity })
        {
            contextCertificates(config, cert.ExportCertificatePem(), true);
            contextAlpn(config, [2,104,50]);
            if (config == client) continue;
            contextCertificates(config, cert.ExportCertificatePem(), false);
            contextKey(config, key.ExportPkcs8PrivateKeyPem(), "");
        }
        using var server = socketOpen(4, false);
        socketBind(server, numericAddress("127.0.0.1", 0, 0)!);
        socketListen(server, 3);
        await Connect(server, plain, client, true);
        await Connect(server, mutual, identity, false);
        await Connect(server, mutual, identity, false);
        try { await Connect(server, mutual, client, false); }
        catch (AuthenticationException) { return; }
        throw new Exception("A client without a certificate was accepted");
    }

    private static async Task Connect(NativeSocket server, NativeContext settings, NativeContext identity, bool pause)
    {
        using var client = socketOpen(4, false);
        if (!socketStart(client, socketName(server, false))) await socketWritable(client);
        socketConnected(client);
        await socketReadable(server);
        using var peer = socketAccept(server)!;
        var outgoing = tlsSession(identity, client, false);
        var incoming = tlsSession(settings, peer, pause);
        tlsName(outgoing, "localhost", "localhost");
        var request = tlsHandshake(outgoing);
        var name = await tlsHandshake(incoming);
        if (pause)
        {
            if (name != "localhost") throw new Exception("SNI");
            await tlsSelect(incoming, settings);
        }
        await request;
        if (!tlsAuthorized(outgoing) || tlsAlpn(outgoing) != "h2") throw new Exception("ALPN or trust");
        await tlsWrite(outgoing, [4,5,6]);
        if (await tlsRead(incoming, 12) is not [4,5,6]) throw new Exception("plain data");
        await tlsShutdown(outgoing);
        if (await tlsRead(incoming, 12) != null) throw new Exception("close");
    }
}
