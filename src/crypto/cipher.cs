namespace tsonic.globals_csharp;
using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using static crypto_handles;

public static class crypto_cipher
{
    public sealed class NativeCipher
    {
        internal readonly string Mode;
        internal readonly byte[] Vector, Extra;
        internal readonly int Amount;
        internal NativeCipher(string mode, byte[] vector, byte[] extra, int amount)
        {
            Mode = mode;
            Vector = vector;
            Extra = extra;
            Amount = amount;
        }
    }

    public static NativeCipher nativeCipher(string mode, byte[] vector, byte[] extra, int amount) => new(mode, vector, extra, amount);
    private static byte[] Cbc(NativeCipher options, byte[] key, byte[] data, bool encrypt)
    {
        using var aes = Aes.Create();
        aes.Key = key;
        aes.IV = options.Vector;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        return encrypt ? aes.EncryptCbc(data, options.Vector, PaddingMode.PKCS7) : aes.DecryptCbc(data, options.Vector, PaddingMode.PKCS7);
    }

    private static byte[] Gcm(NativeCipher options, byte[] key, byte[] data, bool encrypt)
    {
        int tag = options.Amount / 8;
        if (options.Vector.Length != 12 || tag < AesGcm.TagByteSizes.MinSize || tag > AesGcm.TagByteSizes.MaxSize)
            return CryptoEvp.Gcm(key, options.Vector, options.Extra, data, (tag, encrypt));
        using var gcm = new AesGcm(key, tag);
        if (encrypt)
        {
            byte[] result = new byte[checked(data.Length + tag)];
            gcm.Encrypt(options.Vector, data, result.AsSpan(0, data.Length), result.AsSpan(data.Length), options.Extra);
            return result;
        }

        if (data.Length < tag)
            throw new CryptographicException("Invalid authentication tag");
        byte[] plain = new byte[data.Length - tag];
        try
        {
            gcm.Decrypt(options.Vector, data.AsSpan(0, plain.Length), data.AsSpan(plain.Length), plain, options.Extra);
            return plain;
        }
        catch
        {
            CryptographicOperations.ZeroMemory(plain);
            throw;
        }
    }

    private static byte[] Counter(NativeCipher options, byte[] key, byte[] data)
    {
        int bits = options.Amount;
        if (bits < 1 || bits > 128 || options.Vector.Length != 16)
            throw new ArgumentException("Invalid counter");
        if (bits < 31 && ((long)data.Length + 15) / 16 > (1L << bits))
            throw new CryptographicException("AES-CTR counter overflow");
        UInt128 mask = UInt128.MaxValue >> (128 - bits);
        UInt128 initial = System.Buffers.Binary.BinaryPrimitives.ReadUInt128BigEndian(options.Vector);
        UInt128 remaining = mask - (initial & mask);
        byte[] output = new byte[data.Length];
        if (data.Length == 0)
            return output;
        try
        {
            int split = (UInt128)((data.Length - 1) / 16) <= remaining ? data.Length : checked(((int)remaining + 1) * 16);
            CryptoEvp.Ctr(key, options.Vector, data.AsSpan(0, split), output.AsSpan(0, split));
            if (split != data.Length)
            {
                Span<byte> reset = stackalloc byte[16];
                System.Buffers.Binary.BinaryPrimitives.WriteUInt128BigEndian(reset, initial & ~mask);
                CryptoEvp.Ctr(key, reset, data.AsSpan(split), output.AsSpan(split));
            }

            return output;
        }
        catch
        {
            CryptographicOperations.ZeroMemory(output);
            throw;
        }
    }

    public static Task<byte[]> cipherBytes(NativeCipher options, NativeCryptoKey k, byte[] data, bool encrypt) => crypto_bytes.Operation(() =>
    {
        lock (k.Gate)
        {
            if (options.Mode == "RSA-OAEP")
            {
                if (options.Extra.Length != 0)
                {
                    using var provider = ProviderCopy(k, !encrypt);
                    return CryptoEvp.Oaep(provider, data, options.Extra, k.Spec.Hash ?? throw new ArgumentException("Invalid hash"), encrypt);
                }

                var rsa = k.Key as RSA ?? throw new ArgumentException("Invalid RSA key");
                RSAEncryptionPadding padding = (k.Spec.Hash ?? "") switch
                {
                    "SHA-1" => RSAEncryptionPadding.OaepSHA1,
                    "SHA-256" => RSAEncryptionPadding.OaepSHA256,
                    "SHA-384" => RSAEncryptionPadding.OaepSHA384,
                    "SHA-512" => RSAEncryptionPadding.OaepSHA512,
                    _ => throw new ArgumentException("Invalid hash")};
                return encrypt ? rsa.Encrypt(data, padding) : rsa.Decrypt(data, padding);
            }

            byte[] key = k.Secret ?? throw new ObjectDisposedException(nameof(k));
            return options.Mode switch
            {
                "AES-CBC" => Cbc(options, key, data, encrypt),
                "AES-CTR" => Counter(options, key, data),
                "AES-KW" => CryptoEvp.Wrap(key, data, encrypt),
                "AES-GCM" => Gcm(options, key, data, encrypt),
                _ => throw new ArgumentException("Invalid cipher")};
        }
    });
}
