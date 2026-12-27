namespace tsonic.globals_csharp;
using System;
using System.Security.Cryptography;
using static CryptoEvpNative;

internal static partial class CryptoEvp
{
    internal static void Ctr(ReadOnlySpan<byte> key, ReadOnlySpan<byte> iv, ReadOnlySpan<byte> data, Span<byte> output)
    {
        Start();
        if (iv.Length != 16 || data.Length != output.Length) throw new ArgumentException("Invalid AES-CTR input");
        nint cipher = FetchAes(key.Length, "CTR");
        nint ctx = 0;
        try
        {
            ctx = EVP_CIPHER_CTX_new();
            if (ctx == 0) throw Error("EVP_CIPHER_CTX_new");
            unsafe
            {
                fixed (byte* k = key, v = iv)
                    Check(EVP_CipherInit_ex(ctx, cipher, 0, k, v, 1), "EVP_CipherInit_ex");
            }
            int length, tail;
            Check(EVP_CipherUpdate(ctx, output, out length, data, data.Length), "EVP_CipherUpdate");
            Span<byte> final = stackalloc byte[16];
            Check(EVP_CipherFinal_ex(ctx, final, out tail), "EVP_CipherFinal_ex");
            if (length != data.Length || tail != 0) throw new CryptographicException("Invalid AES-CTR output length");
        }
        finally
        {
            if (ctx != 0) EVP_CIPHER_CTX_free(ctx);
            EVP_CIPHER_free(cipher);
        }
    }
}
