namespace tsonic.globals_csharp;
using System;
using System.Threading.Tasks;
using System.Security.Cryptography;
using static crypto_keys;
using static crypto_signature;
using static crypto_fields;
using static crypto_cipher;
using static crypto_derive;

internal static class WebCryptoProbe
{
    public static async Task Main()
    {
        await Secrets();
        await Wrap();
        await Symmetric();
        foreach (string name in new[] { "Ed25519", "X25519", "ECDH", "ECDSA", "RSA-PSS", "RSA-OAEP" })
            await Pair(name);
    }

    private static async Task Secrets()
    {
        foreach (string name in new[] { "HMAC", "AES-KW" })
        {
            var spec = nativePolicy(nativeSpec(name, "SHA-256", null, 128), "secret", true, []);
            using var oct = await importSecret(spec, Convert.FromHexString("000102030405060708090A0B0C0D0E0F"));
            if (await exportFields(oct) is not ["AAECAwQFBgcICQoLDA0ODw"]) throw new Exception("octet JWK");
        }
        var hmac = nativeSpec("HMAC", "SHA-256", null, 128);
        using var key = await importSecret(nativePolicy(hmac, "secret", false, ["sign"]), new byte[16]);
        byte[] signature = await signMac(key, [1, 2, 3]);
        if (!await verifyMac(key, [1, 2, 3], signature)) throw new Exception("HMAC verify");
        signature[0] ^= 1;
        if (await verifyMac(key, [1, 2, 3], signature)) throw new Exception("HMAC mismatch");
        try { await exportSecret(key); throw new Exception("unextractable key exported"); }
        catch (CryptographicException ex) when (ex.Message.StartsWith("ERR_INVALID_ACCESS")) { }
        foreach (string name in new[] { "PBKDF2", "HKDF" })
        {
            using var input = await importSecret(nativeSpec(name, null, null, null), new byte[20]);
            var parameters = keyInput("SHA-256", [7], [3], 10);
            using var output = await derived(parameters, input, nativePolicy(hmac, "secret", true, ["sign"]));
            byte[] raw = await bits(parameters, input, 128);
            byte[] exported = await exportSecret(output);
            if (!CryptographicOperations.FixedTimeEquals(raw, exported))
                throw new Exception("KDF mismatch");
        }
    }

    private static async Task Wrap()
    {
        byte[] material = Convert.FromHexString("00112233445566778899AABBCCDDEEFF");
        byte[] kek = Convert.FromHexString("000102030405060708090A0B0C0D0E0F");
        using var key = await importSecret(nativeSpec("AES-KW", null, null, 128), kek);
        var options = nativeCipher("AES-KW", [], [], 0);
        byte[] wrapped = await cipherBytes(options, key, material, true);
        if (Convert.ToHexString(wrapped) != "1FA68B0A8112B447AEF34BD8FB5A7B829D3E862371D2CFE5")
            throw new Exception("RFC 3394 section 4.1");
        byte[] output = await cipherBytes(options, key, wrapped, false);
        if (!CryptographicOperations.FixedTimeEquals(output, material)) throw new Exception("unwrap");
        wrapped[0] ^= 1;
        try { await cipherBytes(options, key, wrapped, false); throw new Exception("unwrap accepted"); }
        catch (CryptographicException e) when (e.Message.StartsWith("ERR_INVALID_ARG_VALUE:")) { }
    }

    private static async Task Symmetric()
    {
        foreach (var mode in new[] { ("AES-CBC", 16, 0), ("AES-CTR", 16, 2), ("AES-GCM", 12, 128), ("AES-GCM", 18, 64) })
        {
            using var key = await generateSecret(nativeSpec(mode.Item1, null, null, 128));
            byte[] vector = new byte[mode.Item2];
            vector[^1] = 255;
            var settings = nativeCipher(mode.Item1, vector, [1], mode.Item3);
            var empty = await cipherBytes(settings, key, [], true);
            if ((await cipherBytes(settings, key, empty, false)).Length != 0) throw new Exception("empty " + mode.Item1);
            byte[] data = RandomNumberGenerator.GetBytes(35);
            byte[] cipher = await cipherBytes(settings, key, data, true);
            byte[] plain = await cipherBytes(settings, key, cipher, false);
            if (!data.AsSpan().SequenceEqual(plain)) throw new Exception(mode.Item1);
            if (mode.Item1 != "AES-GCM") continue;
            cipher[^1] ^= 1;
            try { await cipherBytes(settings, key, cipher, false); throw new Exception("tag accepted"); }
            catch (CryptographicException ex) when (ex.Message.StartsWith("ERR_INVALID_ARG_VALUE:")) { }
            try { await cipherBytes(settings, key, [], false); throw new Exception("empty accepted"); }
            catch (CryptographicException ex) when (ex.Message.StartsWith("ERR_INVALID_ARG_VALUE:")) { }
        }
    }

    private static async Task Pair(string name)
    {
        var basis = nativeSpec(name, "SHA-256", name.StartsWith("EC") ? "P-256" : null, null);
        var pubSpec = nativePolicy(basis, "public", true, []);
        var privateSpec = nativePolicy(basis, "private", true, []);
        var pair = await generatePair(pubSpec, privateSpec, 2048, [1, 0, 1]);
        using var pub = publicHandle(pair);
        using var priv = privateHandle(pair);
        using var round = await importDer(privateSpec, await exportDer(priv));
        using var verifyKey = await importFields(pubSpec, await exportFields(pub));
        using var signKey = await importFields(privateSpec, await exportFields(round));
        if (name == "RSA-OAEP")
        {
            foreach (byte[] label in new byte[][] { [], [1, 2, 3] })
            {
                var options = nativeCipher(name, [], label, 0);
                byte[] cipher = await cipherBytes(options, verifyKey, [1, 2], true);
                if (await cipherBytes(options, signKey, cipher, false) is not [1, 2]) throw new Exception(name);
            }
        }
        else if (name is "X25519" or "ECDH")
        {
            var peer = await generatePair(pubSpec, privateSpec, 0, []);
            using var remote = publicHandle(peer);
            using var local = privateHandle(peer);
            byte[] a = await bits(peerInput(remote), signKey, 256);
            byte[] b = await bits(peerInput(verifyKey), local, 256);
            if (!CryptographicOperations.FixedTimeEquals(a, b)) throw new Exception(name);
        }
        else
        {
            foreach (int salt in new[] { 32, 12 })
            {
                byte[] signed = await sign(signing(signKey, "SHA-256", salt), [1, 2, 3]);
                if (!await verify(signing(verifyKey, "SHA-256", salt), signed, [1, 2, 3])) throw new Exception(name);
                if (await verify(signing(verifyKey, "SHA-256", salt), signed, [3])) throw new Exception("mismatch");
            }
        }
    }
}
