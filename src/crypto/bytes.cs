namespace tsonic.globals_csharp;
using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using static crypto_handles;

public static class crypto_bytes
{
    internal static Task<T> Operation<T>(Func<T> work) => Task.Run(() =>
    {
        try { return work(); }
        catch (Exception e) when ((e is CryptographicException or ArgumentException or FormatException or OverflowException)
            && !e.Message.StartsWith("ERR_", StringComparison.Ordinal))
        {
            throw new CryptographicException("ERR_INVALID_ARG_VALUE: " + e.Message, e);
        }
    });

    [ThreadStatic]
    private static NativeSubtleCrypto? subtle;
    public static NativeSubtleCrypto nativeSubtle() => subtle ??= new();
    public static void fillRandom(Span<byte> bytes)
    {
        if (bytes.Length > 65536)
            throw new ArgumentOutOfRangeException(nameof(bytes), "ERR_INVALID_ARG_VALUE: The byte length must not exceed 65536");
        RandomNumberGenerator.Fill(bytes);
    }

    internal static HashAlgorithmName Hash(string algorithm) => algorithm switch
    {
        "SHA-1" => HashAlgorithmName.SHA1,
        "SHA-256" => HashAlgorithmName.SHA256,
        "SHA-384" => HashAlgorithmName.SHA384,
        "SHA-512" => HashAlgorithmName.SHA512,
        _ => throw new ArgumentException("Unsupported digest")};
    public static Task<byte[]> digestBytes(string algorithm, byte[] data) => crypto_bytes.Operation(() =>
    {
        HashAlgorithmName name = Hash(algorithm);
        if (name == HashAlgorithmName.SHA1)
            return SHA1.HashData(data);
        if (name == HashAlgorithmName.SHA256)
            return SHA256.HashData(data);
        if (name == HashAlgorithmName.SHA384)
            return SHA384.HashData(data);
        return SHA512.HashData(data);
    });
}
