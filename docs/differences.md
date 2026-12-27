# C# host differences

The TLS implementation uses SslStream and the platform certificate store. The following requests fail with ERR_TLS_UNSUPPORTED_OPTION. The same limits apply to HTTPS.

| Option or method | Host limit |
| --- | --- |
| alpnCallback | Server options expose the requested host name but omit the peer's protocol list. Use alpnProtocols for a fixed list. |
| ticketKeys, getTicketKeys(), setTicketKeys() | The platform owns ticket rotation. |
| sigalgs | SslStream has no per-context signature algorithm list. |
| ecdhCurve other than auto | SslStream has no per-context group list. |
| ciphers with OpenSSL expressions other than DEFAULT | CipherSuitesPolicy accepts individual supported suites. Expressions cannot be translated reliably. |
| getCiphers() | SslStream exposes the negotiated suite and has no query for all enabled suites. |

Sessions use TLS 1.2 or 1.3 within the requested range. The host supplies the default cipher and curve policies. A server requesting client certificates performs a full handshake on reconnect.

On macOS the default .NET 11 TLS provider rejects TLS 1.3 alone with ERR_TLS_INVALID_PROTOCOL_VERSION. The .NET switch `System.Net.Security.UseNetworkFramework` enabled TLS 1.3 and ALPN in a client probe, but the provider negotiated a different cipher from the one requested. A negotiated suite outside the selection fails with ERR_SSL_NO_CIPHER_MATCH before the connection reaches the program.

Most Web Crypto operations use .NET. Ed25519, X25519, AES-CTR, unpadded AES-KW, RSA generation with a different public exponent, labeled OAEP, custom PSS salt lengths and other GCM tag or nonce sizes require OpenSSL 3. The first such operation reports the missing library if the host cannot load libcrypto.so.3 on Linux or the bundled libcrypto.3.dylib on macOS.

| Numbers | C# behavior |
| --- | --- |
| parseInt and parseFloat | Parse a complete value after trimming whitespace. Invalid input and integers outside the signed 64-bit range return null. |
| Math.pow | Uses System.Math.Pow, including its results for NaN, infinity and bases of 1 or −1. |
