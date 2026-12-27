namespace tsonic.globals_csharp;
using System;
using System.Security.Cryptography;

public static class crypto_handles
{
    public sealed class NativeSubtleCrypto
    {
        internal NativeSubtleCrypto()
        {
        }
    }

    public sealed class NativeCryptoKey : IDisposable
    {
        private static long sequence;
        internal readonly long Id = System.Threading.Interlocked.Increment(ref sequence);
        internal readonly object Gate = new();
        internal readonly crypto_keys.NativeSpec Spec;
        internal byte[]? Secret;
        internal AsymmetricAlgorithm? Key;
        internal CryptoEvp.Key? Provider;
        internal NativeCryptoKey(crypto_keys.NativeSpec spec, byte[]? secret, AsymmetricAlgorithm? key)
        {
            Spec = spec;
            Secret = secret;
            Key = key;
        }

        internal NativeCryptoKey(crypto_keys.NativeSpec spec, CryptoEvp.Key provider)
        {
            Spec = spec;
            Provider = provider;
        }

        ~NativeCryptoKey()
        {
            Dispose();
        }

        public void Dispose()
        {
            lock (Gate)
            {
                if (Secret is not null)
                {
                    CryptographicOperations.ZeroMemory(Secret);
                    Secret = null;
                }

                Key?.Dispose();
                Key = null;
                Provider?.Dispose();
                Provider = null;
            }

            GC.SuppressFinalize(this);
        }
    }

    internal static CryptoEvp.Key ProviderCopy(NativeCryptoKey key, bool privateKey)
    {
        AsymmetricAlgorithm material = key.Key ?? throw new ObjectDisposedException(nameof(key));
        byte[] der = privateKey ? material.ExportPkcs8PrivateKey() : material.ExportSubjectPublicKeyInfo();
        try
        {
            return CryptoEvp.ImportDer(der, privateKey);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(der);
        }
    }
}
