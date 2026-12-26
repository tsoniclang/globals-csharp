namespace tsonic.globals_csharp;
using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using static crypto_handles;
using static crypto_keys;

public static class crypto_fields
{
    private static string Encode(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    private static byte[] Decode(string s)
    {
        if (s.Contains('=') || s.Contains('+') || s.Contains('/'))
            throw new CryptographicException("Invalid JWK encoding");
        string text = s.Replace('-', '+').Replace('_', '/');
        text += new string ('=', (4 - text.Length % 4) % 4);
        byte[] bytes = Convert.FromBase64String(text);
        if (Encode(bytes) != s)
        {
            CryptographicOperations.ZeroMemory(bytes);
            throw new CryptographicException("Invalid JWK encoding");
        }

        return bytes;
    }

    private static void Wipe(RSAParameters p)
    {
        foreach (byte[]? b in new[]
        {
            p.D,
            p.P,
            p.Q,
            p.DP,
            p.DQ,
            p.InverseQ
        }

        )
            if (b is not null)
                CryptographicOperations.ZeroMemory(b);
    }

    private static void Wipe(ECParameters p)
    {
        if (p.D is not null)
            CryptographicOperations.ZeroMemory(p.D);
    }

    public static Task<NativeCryptoKey> importPublic(NativeSpec spec, byte[] data) => crypto_bytes.Operation(() =>
    {
        if (spec.Name is "Ed25519" or "X25519")
            return new NativeCryptoKey(spec, CryptoEvp.ImportRaw(spec.Name, data, false));
        if (data.Length < 1 || data[0] != 4 || data.Length % 2 != 1)
            throw new CryptographicException("Invalid EC public key");
        int size = (data.Length - 1) / 2;
        var p = new ECParameters
        {
            Curve = Curve(spec.Curve),
            Q = new ECPoint
            {
                X = data.AsSpan(1, size).ToArray(),
                Y = data.AsSpan(1 + size, size).ToArray()
            }
        };
        AsymmetricAlgorithm key = spec.Name == "ECDSA" ? ECDsa.Create(p) : ECDiffieHellman.Create(p);
        try
        {
            Validate(spec, key);
            var result = new NativeCryptoKey(spec, null, key);
            key = null!;
            return result;
        }
        finally
        {
            key?.Dispose();
        }
    });
    public static Task<byte[]> exportPublic(NativeCryptoKey key) => crypto_bytes.Operation(() =>
    {
        lock (key.Gate)
        {
            AllowExport(key);
            if (key.Provider is not null)
                return CryptoEvp.ExportRaw(key.Provider, false);
            ECParameters p = key.Key switch
            {
                ECDsa a => a.ExportParameters(false),
                ECDiffieHellman a => a.ExportParameters(false),
                _ => throw new CryptographicException("Invalid EC public key")};
            byte[] result = new byte[1 + p.Q.X!.Length + p.Q.Y!.Length];
            result[0] = 4;
            p.Q.X.CopyTo(result, 1);
            p.Q.Y.CopyTo(result, 1 + p.Q.X.Length);
            return result;
        }
    });
    private static AsymmetricAlgorithm ReadFields(NativeSpec spec, byte[][] values, bool priv)
    {
        AsymmetricAlgorithm algorithm;
        if (spec.Name.StartsWith("RSA", StringComparison.Ordinal))
        {
            if (values.Length != (priv ? 8 : 2))
                throw new CryptographicException("Invalid RSA JWK");
            RSAParameters p = new()
            {
                Modulus = values[0],
                Exponent = values[1]
            };
            if (priv)
            {
                p.D = values[2];
                p.P = values[3];
                p.Q = values[4];
                p.DP = values[5];
                p.DQ = values[6];
                p.InverseQ = values[7];
            }

            var rsa = RSA.Create();
            try
            {
                rsa.ImportParameters(p);
            }
            catch
            {
                rsa.Dispose();
                throw;
            }

            algorithm = rsa;
        }
        else
        {
            if (values.Length != (priv ? 3 : 2))
                throw new CryptographicException("Invalid EC JWK");
            var p = new ECParameters
            {
                Curve = Curve(spec.Curve),
                Q = new ECPoint
                {
                    X = values[0],
                    Y = values[1]
                },
                D = priv ? values[2] : null
            };
            algorithm = spec.Name == "ECDSA" ? ECDsa.Create(p) : ECDiffieHellman.Create(p);
        }

        return algorithm;
    }

    public static Task<NativeCryptoKey> importFields(NativeSpec spec, string[] fields) => crypto_bytes.Operation(() =>
    {
        byte[][] values = new byte[fields.Length][];
        try
        {
            for (int i = 0; i < fields.Length; i++)
                values[i] = Decode(fields[i]);
            bool priv = spec.Kind == "private";
            if (spec.Name is "Ed25519" or "X25519")
            {
                if (values.Length != (priv ? 2 : 1))
                    throw new CryptographicException("Invalid JWK key");
                CryptoEvp.Key? key = CryptoEvp.ImportRaw(spec.Name, values[priv ? 1 : 0], priv);
                try
                {
                    if (priv && !CryptographicOperations.FixedTimeEquals(CryptoEvp.ExportRaw(key, false), values[0]))
                        throw new CryptographicException("JWK public key mismatch");
                    var result = new NativeCryptoKey(spec, key);
                    key = null;
                    return result;
                }
                finally
                {
                    key?.Dispose();
                }
            }

            AsymmetricAlgorithm algorithm = ReadFields(spec, values, priv);
            try
            {
                Validate(spec, algorithm);
                var result = new NativeCryptoKey(spec, null, algorithm);
                algorithm = null!;
                return result;
            }
            finally
            {
                algorithm?.Dispose();
            }
        }
        finally
        {
            foreach (byte[]? value in values)
                if (value is not null)
                    CryptographicOperations.ZeroMemory(value);
        }
    });
    private static string[] RsaFields(RSA key, bool secret)
    {
        RSAParameters p = key.ExportParameters(secret);
        try
        {
            if (!secret) return [Encode(p.Modulus!), Encode(p.Exponent!)];
            return [Encode(p.Modulus!), Encode(p.Exponent!), Encode(p.D!), Encode(p.P!), Encode(p.Q!),
                Encode(p.DP!), Encode(p.DQ!), Encode(p.InverseQ!)];
        }
        finally { Wipe(p); }
    }

    public static Task<string[]> exportFields(NativeCryptoKey key) => crypto_bytes.Operation<string[]>(() =>
    {
        lock (key.Gate)
        {
            AllowExport(key);
            if (key.Secret != null) return [Encode(key.Secret)];
            bool secret = key.Spec.Kind == "private";
            if (key.Provider is not null)
            {
                string pub = Encode(CryptoEvp.ExportRaw(key.Provider, false));
                if (!secret) return [pub];
                byte[] priv = CryptoEvp.ExportRaw(key.Provider, true);
                try { return [pub, Encode(priv)]; }
                finally { CryptographicOperations.ZeroMemory(priv); }
            }
            if (key.Key is RSA rsa) return RsaFields(rsa, secret);
            ECParameters e = key.Key switch
            {
                ECDsa a => a.ExportParameters(secret),
                ECDiffieHellman a => a.ExportParameters(secret),
                _ => throw new CryptographicException("Invalid key")
            };
            try
            {
                string x = Encode(e.Q.X!), y = Encode(e.Q.Y!);
                return secret ? [x, y, Encode(e.D!)] : [x, y];
            }
            finally { Wipe(e); }
        }
    });
}
