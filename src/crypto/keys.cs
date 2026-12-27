namespace tsonic.globals_csharp;
using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using static crypto_handles;

public static class crypto_keys
{
    public sealed class NativeSpec
    {
        internal readonly string Name, Kind;
        internal readonly string? Hash, Curve;
        internal readonly int? Length;
        internal readonly bool Extract;
        internal readonly string[] Usages;
        internal NativeSpec(string name, string? hash, string? curve, int? length)
        {
            Name = name;
            Hash = hash;
            Curve = curve;
            Length = length;
            Kind = "";
            Usages = [];
        }

        internal NativeSpec(NativeSpec basis, string kind, bool extract, string[] usages) : this(basis.Name, basis.Hash, basis.Curve, basis.Length)
        {
            Kind = kind;
            Extract = extract;
            Usages = usages;
        }
    }

    public sealed class NativePair
    {
        internal readonly NativeCryptoKey Public, Private;
        internal NativePair(NativeCryptoKey publicKey, NativeCryptoKey privateKey)
        {
            Public = publicKey;
            Private = privateKey;
        }
    }

    public static NativeSpec nativeSpec(string name, string? hash, string? curve, int? length) => new(name, hash, curve, length);
    public static NativeSpec nativePolicy(NativeSpec s, string kind, bool extract, string[] usages) => new(s, kind, extract, usages);
    public static string keyType(NativeCryptoKey k) => k.Spec.Kind;
    public static bool keyExtractable(NativeCryptoKey k) => k.Spec.Extract;
    public static string[] keyUsages(NativeCryptoKey k) => (string[])k.Spec.Usages.Clone();
    public static string keyName(NativeCryptoKey k) => k.Spec.Name;
    public static string? keyHash(NativeCryptoKey k) => k.Spec.Hash;
    public static int? keyLength(NativeCryptoKey k) => k.Spec.Length;
    public static string? keyCurve(NativeCryptoKey k) => k.Spec.Curve;
    public static int? keyModulus(NativeCryptoKey key)
    {
        lock (key.Gate)
            return (key.Key as RSA)?.KeySize;
    }

    public static byte[]? keyExponent(NativeCryptoKey key)
    {
        lock (key.Gate)
            return (key.Key as RSA)?.ExportParameters(false).Exponent;
    }

    public static NativeCryptoKey publicHandle(NativePair p) => p.Public;
    public static NativeCryptoKey privateHandle(NativePair p) => p.Private;
    public static Task<NativeCryptoKey> importSecret(NativeSpec spec, byte[] data) => Task.FromResult(new NativeCryptoKey(spec, data, null));
    internal static void AllowExport(NativeCryptoKey key)
    {
        if (!key.Spec.Extract)
            throw new CryptographicException("ERR_INVALID_ACCESS: Key is not extractable");
    }

    public static Task<byte[]> exportSecret(NativeCryptoKey key)
    {
        lock (key.Gate)
        {
            AllowExport(key);
            return Task.FromResult((byte[])(key.Secret ?? throw new ObjectDisposedException(nameof(key))).Clone());
        }
    }

    public static Task<NativeCryptoKey> generateSecret(NativeSpec spec) => crypto_bytes.Operation(() =>
    {
        int bits = spec.Length ?? throw new ArgumentException("Missing secret length");
        if (bits <= 0 || bits % 8 != 0)
            throw new ArgumentException("Invalid secret length");
        byte[] data = new byte[bits / 8];
        try
        {
            RandomNumberGenerator.Fill(data);
            return new NativeCryptoKey(spec, data, null);
        }
        catch
        {
            CryptographicOperations.ZeroMemory(data);
            throw;
        }
    });
    internal static ECCurve Curve(string? name) => name switch
    {
        "P-256" => ECCurve.NamedCurves.nistP256,
        "P-384" => ECCurve.NamedCurves.nistP384,
        "P-521" => ECCurve.NamedCurves.nistP521,
        _ => throw new ArgumentException("Invalid curve")};
    private static RSA GenerateRsa(int modulus, byte[] exponent)
    {
        if (exponent.AsSpan().SequenceEqual(new byte[] { 1, 0, 1 })) return RSA.Create(modulus);
        using var raw = CryptoEvp.Generate("RSA", modulus, exponent);
        byte[] der = CryptoEvp.ExportDer(raw, true);
        try
        {
            var key = RSA.Create();
            try { key.ImportPkcs8PrivateKey(der, out _); return key; }
            catch { key.Dispose(); throw; }
        }
        finally { CryptographicOperations.ZeroMemory(der); }
    }

    public static Task<NativePair> generatePair(NativeSpec pub, NativeSpec priv, int modulus, byte[] exponent) => crypto_bytes.Operation(() =>
    {
        if (pub.Name is "Ed25519" or "X25519")
        {
            CryptoEvp.Key? privKey = null, pubKey = null;
            try
            {
                privKey = CryptoEvp.Generate(pub.Name, modulus, exponent);
                pubKey = CryptoEvp.ImportRaw(pub.Name, CryptoEvp.ExportRaw(privKey, false), false);
                var result = new NativePair(new NativeCryptoKey(pub, pubKey), new NativeCryptoKey(priv, privKey));
                privKey = null;
                pubKey = null;
                return result;
            }
            finally
            {
                privKey?.Dispose();
                pubKey?.Dispose();
            }
        }

        AsymmetricAlgorithm? a = null, b = null;
        try
        {
            if (pub.Name is "ECDSA" or "ECDH")
            {
                if (pub.Name == "ECDSA")
                {
                    var key = ECDsa.Create(Curve(pub.Curve));
                    a = key;
                    b = ECDsa.Create(key.ExportParameters(false));
                }
                else
                {
                    var key = ECDiffieHellman.Create(Curve(pub.Curve));
                    a = key;
                    b = ECDiffieHellman.Create(key.ExportParameters(false));
                }
            }
            else
            {
                RSA key = GenerateRsa(modulus, exponent);
                a = key;
                b = RSA.Create();
                ((RSA)b).ImportParameters(key.ExportParameters(false));
            }

            var pair = new NativePair(new NativeCryptoKey(pub, null, b), new NativeCryptoKey(priv, null, a));
            a = null;
            b = null;
            return pair;
        }
        finally
        {
            a?.Dispose();
            b?.Dispose();
        }
    });
    internal static AsymmetricAlgorithm Create(NativeSpec spec)
    {
        if (spec.Name == "ECDSA")
            return ECDsa.Create();
        if (spec.Name == "ECDH")
            return ECDiffieHellman.Create();
        if (spec.Name is "Ed25519" or "X25519")
            throw new PlatformNotSupportedException(spec.Name);
        return RSA.Create();
    }

    public static Task<NativeCryptoKey> importDer(NativeSpec spec, byte[] data) => crypto_bytes.Operation(() =>
    {
        if (spec.Name is "Ed25519" or "X25519")
        {
            try
            {
                CryptoEvp.Key? parsed = CryptoEvp.ImportDer(data, spec.Kind == "private");
                try
                {
                    if (!CryptoEvp.IsA(parsed, spec.Name))
                        throw new CryptographicException("Invalid key type");
                    var result = new NativeCryptoKey(spec, parsed);
                    parsed = null;
                    return result;
                }
                finally
                {
                    parsed?.Dispose();
                }
            }
            finally
            {
                CryptographicOperations.ZeroMemory(data);
            }
        }

        AsymmetricAlgorithm key = Create(spec);
        try
        {
            int used;
            if (spec.Kind == "public")
                key.ImportSubjectPublicKeyInfo(data, out used);
            else
                key.ImportPkcs8PrivateKey(data, out used);
            if (used != data.Length)
                throw new CryptographicException("Trailing key data");
            Validate(spec, key);
            var result = new NativeCryptoKey(spec, null, key);
            key = null!;
            return result;
        }
        finally
        {
            key?.Dispose();
            CryptographicOperations.ZeroMemory(data);
        }
    });
    internal static void Validate(NativeSpec spec, AsymmetricAlgorithm key)
    {
        if (spec.Name is "ECDSA" or "ECDH")
        {
            ECCurve curve = key is ECDsa signing ? signing.ExportParameters(false).Curve : ((ECDiffieHellman)key).ExportParameters(false).Curve;
            if (curve.Oid.Value != Curve(spec.Curve).Oid.Value)
                throw new CryptographicException("Invalid key curve");
        }
    }

    public static Task<byte[]> exportDer(NativeCryptoKey key) => crypto_bytes.Operation(() =>
    {
        lock (key.Gate)
        {
            AllowExport(key);
            if (key.Provider is not null)
                return CryptoEvp.ExportDer(key.Provider, key.Spec.Kind == "private");
            AsymmetricAlgorithm material = key.Key ?? throw new ObjectDisposedException(nameof(key));
            return key.Spec.Kind == "private" ? material.ExportPkcs8PrivateKey() : material.ExportSubjectPublicKeyInfo();
        }
    });
}
