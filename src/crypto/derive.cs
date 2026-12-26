namespace tsonic.globals_csharp;
using System;
using System.Security.Cryptography;
using System.Threading.Tasks;
using static crypto_handles;
using static crypto_keys;

public static class crypto_derive
{
    public sealed class NativeDerivation
    {
        internal readonly string Hash;
        internal readonly byte[] Salt, Info;
        internal readonly int Iterations;
        internal readonly NativeCryptoKey? Peer;
        internal NativeDerivation(string hash, byte[] salt, byte[] info, int iterations, NativeCryptoKey? peer)
        {
            Hash = hash;
            Salt = salt;
            Info = info;
            Iterations = iterations;
            Peer = peer;
        }
    }

    public static NativeDerivation keyInput(string hash, byte[] salt, byte[] info, int iterations) => new(hash, salt, info, iterations, null);
    public static NativeDerivation peerInput(NativeCryptoKey peer) => new("", [], [], 0, peer);
    private static byte[] Agree(NativeCryptoKey key, NativeCryptoKey other)
    {
        if (key.Provider is not null && other.Provider is not null)
            return CryptoEvp.Derive(key.Provider, other.Provider);
        var local = key.Key as ECDiffieHellman ?? throw new ArgumentException("Invalid agreement key");
        var peer = other.Key as ECDiffieHellman ?? throw new ArgumentException("Invalid peer key");
        using var pub = peer.PublicKey;
        return local.DeriveRawSecretAgreement(pub);
    }

    private static byte[] Derive(NativeDerivation input, NativeCryptoKey key, int bits)
    {
        if (bits < 0)
            throw new ArgumentOutOfRangeException(nameof(bits));
        int size = checked((bits + 7) / 8);
        byte[] output = new byte[size];
        try
        {
            if (input.Peer is not null)
            {
                byte[] shared = Agree(key, input.Peer);
                try
                {
                    if (size > shared.Length)
                        throw new ArgumentException("Agreement length");
                    shared.AsSpan(0, size).CopyTo(output);
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(shared);
                }
            }
            else
            {
                byte[] secret = key.Secret ?? throw new ObjectDisposedException(nameof(key));
                if (key.Spec.Name == "PBKDF2")
                    Rfc2898DeriveBytes.Pbkdf2(secret, input.Salt, output, input.Iterations, crypto_bytes.Hash(input.Hash));
                else
                    HKDF.DeriveKey(crypto_bytes.Hash(input.Hash), secret, output, input.Salt, input.Info);
            }

            if (bits % 8 != 0)
                output[^1] &= (byte)(255 << (8 - bits % 8));
            return output;
        }
        catch
        {
            CryptographicOperations.ZeroMemory(output);
            throw;
        }
    }

    private static byte[] Locked(NativeDerivation input, NativeCryptoKey key, int length)
    {
        NativeCryptoKey? peer = input.Peer;
        if (peer is null || ReferenceEquals(peer, key))
        {
            lock (key.Gate)
                return Derive(input, key, length);
        }

        NativeCryptoKey first = key.Id < peer.Id ? key : peer, second = ReferenceEquals(first, key) ? peer : key;
        lock (first.Gate)
            lock (second.Gate)
                return Derive(input, key, length);
    }

    public static Task<byte[]> bits(NativeDerivation input, NativeCryptoKey key, int length) => crypto_bytes.Operation(() => Locked(input, key, length));
    public static Task<NativeCryptoKey> derived(NativeDerivation input, NativeCryptoKey key, NativeSpec output) => crypto_bytes.Operation(() => new NativeCryptoKey(output, Locked(input, key, output.Length ?? throw new ArgumentException("Missing key length")), null));
}
