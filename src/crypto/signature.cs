namespace tsonic.globals_csharp;
using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using static crypto_handles;

public static class crypto_signature
{
    public sealed class SigningInput
    {
        internal readonly NativeCryptoKey Key;
        internal readonly string Hash;
        internal readonly int Salt;
        internal SigningInput(NativeCryptoKey key, string hash, int salt)
        {
            Key = key;
            Hash = hash;
            Salt = salt;
        }
    }

    public static SigningInput signing(NativeCryptoKey key, string hash, int salt) => new(key, hash, salt);
    private static byte[] Mac(NativeCryptoKey key, byte[] data)
    {
        byte[] secret = key.Secret ?? throw new ObjectDisposedException(nameof(key));
        return crypto_bytes.Hash(key.Spec.Hash ?? "") switch
        {
            var n when n == HashAlgorithmName.SHA1 => HMACSHA1.HashData(secret, data),
            var n when n == HashAlgorithmName.SHA256 => HMACSHA256.HashData(secret, data),
            var n when n == HashAlgorithmName.SHA384 => HMACSHA384.HashData(secret, data),
            _ => HMACSHA512.HashData(secret, data)};
    }

    public static Task<byte[]> signMac(NativeCryptoKey k, byte[] data) => crypto_bytes.Operation(() =>
    {
        lock (k.Gate)
            return Mac(k, data);
    });
    public static Task<bool> verifyMac(NativeCryptoKey k, byte[] data, byte[] signature) => crypto_bytes.Operation(() =>
    {
        lock (k.Gate)
        {
            byte[] mac = Mac(k, data);
            try
            {
                return CryptographicOperations.FixedTimeEquals(mac, signature);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(mac);
            }
        }
    });
    private static RSASignaturePadding Padding(SigningInput input) => input.Key.Spec.Name == "RSA-PSS" ? RSASignaturePadding.Pss : RSASignaturePadding.Pkcs1;
    private static bool CustomSalt(SigningInput input)
    {
        if (input.Key.Spec.Name != "RSA-PSS")
            return false;
        int digestSize = input.Hash switch
        {
            "SHA-1" => 20,
            "SHA-256" => 32,
            "SHA-384" => 48,
            "SHA-512" => 64,
            _ => throw new ArgumentException("Unknown hash")};
        return input.Salt != digestSize;
    }

    public static Task<byte[]> sign(SigningInput input, byte[] data) => crypto_bytes.Operation(() =>
    {
        lock (input.Key.Gate)
        {
            if (input.Key.Provider is { } provider)
                return CryptoEvp.Sign(provider, data, null, null);
            if (CustomSalt(input))
            {
                using var key = ProviderCopy(input.Key, true);
                return CryptoEvp.Sign(key, data, crypto_bytes.Hash(input.Hash).Name, input.Salt);
            }

            HashAlgorithmName hash = crypto_bytes.Hash(input.Hash);
            return input.Key.Key switch
            {
                RSA rsa => rsa.SignData(data, hash, Padding(input)),
                ECDsa ec => ec.SignData(data, hash, DSASignatureFormat.IeeeP1363FixedFieldConcatenation),
                _ => throw new PlatformNotSupportedException("Unsupported signature key")};
        }
    });
    public static Task<bool> verify(SigningInput input, byte[] signature, byte[] data) => crypto_bytes.Operation(() =>
    {
        lock (input.Key.Gate)
        {
            if (input.Key.Provider is { } provider)
                return CryptoEvp.Verify(provider, data, signature, null, null);
            if (CustomSalt(input))
            {
                using var key = ProviderCopy(input.Key, false);
                return CryptoEvp.Verify(key, data, signature, crypto_bytes.Hash(input.Hash).Name, input.Salt);
            }

            HashAlgorithmName hash = crypto_bytes.Hash(input.Hash);
            return input.Key.Key switch
            {
                RSA rsa => rsa.VerifyData(data, signature, hash, Padding(input)),
                ECDsa ec => ec.VerifyData(data, signature, hash, DSASignatureFormat.IeeeP1363FixedFieldConcatenation),
                _ => throw new PlatformNotSupportedException("Unsupported signature key")};
        }
    });
}
