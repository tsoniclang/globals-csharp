namespace tsonic.globals_csharp;
using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using static CryptoEvpNative;

internal static unsafe partial class CryptoEvpNative
{
    [LibraryImport(Library)] internal static partial void EVP_CIPHER_CTX_set_flags(nint ctx, int flags);
}

internal static unsafe partial class CryptoEvp
{
    // .NET's EncryptKeyWrapPadded uses RFC 5649. Web Crypto needs RFC 3394.
    internal static byte[] Wrap(ReadOnlySpan<byte> key, ReadOnlySpan<byte> data, bool encrypt)
    {
        if (data.Length % 8 != 0 || data.Length < (encrypt ? 16 : 24))
            throw new ArgumentException("Invalid wrapped size");
        Start();
        nint cipher = FetchAes(key.Length, "WRAP");
        nint ctx = 0;
        byte[]? result = null;
        try
        {
            ctx = EVP_CIPHER_CTX_new();
            if (ctx == 0) throw Error("EVP_CIPHER_CTX_new");
            EVP_CIPHER_CTX_set_flags(ctx, 1);
            fixed (byte* k = key)
                Check(EVP_CipherInit_ex(ctx, cipher, 0, k, null, encrypt ? 1 : 0), "AES-KW initialization");
            result = new byte[checked(data.Length + (encrypt ? 8 : -8))];
            int written, count;
            fixed (byte* source = data, dest = result)
                Check(EVP_CipherUpdate(ctx, dest, &written, source, data.Length), "AES-KW update");
            byte* tail = stackalloc byte[16];
            Check(EVP_CipherFinal_ex(ctx, tail, &count), "AES-KW finalization");
            if (written != result.Length || count != 0) throw new CryptographicException("Invalid wrapped size");
            return result;
        }
        catch
        {
            if (result != null) CryptographicOperations.ZeroMemory(result);
            throw;
        }
        finally
        {
            if (ctx != 0) EVP_CIPHER_CTX_free(ctx);
            EVP_CIPHER_free(cipher);
        }
    }
}
