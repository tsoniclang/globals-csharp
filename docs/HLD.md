# C# globals

## Rules for the native source transition

Use one source in ets for runtime and library operations with the same
contract. Compile it to each target and use the target's own operations
where they meet the contract. Share a Rust host operation only after
individual approval when the target lacks it. Exclude TLS transport.
Keep plain HTTP and reject a secure transport before connecting, including
after a redirect. The error is `ERR_TLS_UNAVAILABLE: TLS is not part of the library`.

Descriptions of existing handwritten providers below record the migration
baseline. They grant no approval for additional native code. Retire these
providers as their checked replacements pass behavior and cost comparisons.
Only project code and target-owner dependencies are admissible. Review
indirect dependencies individually. No new C implementation or binding is
permitted. Every handwritten C#, Rust or Mojo file and function needs
explicit core approval, including tests.

Each js: module uses the Tsonic implementation and checked facts recorded in form.json. C# native files expose global static classes named after their module paths. Nested handle types carry identity. The SDK project compiles only the provider and enables .NET 11 trimming and AOT diagnostics.

## Numbers

Parse whole tokens as on Mojo, using explicit checked radix accumulation and invariant decimal parsing. Invalid input and integer overflow give null. Use System.Math with explicit tie, signed zero and platform power cases. The platform math library determines the last bit of transcendental results.

## Timers

One owner schedules and cancels each registration. A timer thread only posts readiness. A generation invalidates a post on refresh or cancellation. Detach one-shot handles before invocation, release the environment after the final invocation and cancel pending registrations on loop shutdown. A timer can wake a waiting program. The reference flag is observable, but no timer or other listener prolongs execution after main and background work have finished. The loop supplies its end token through IServiceProvider.

## Console and encodings

Console state belongs to the program thread. Use the .NET stack for traces and Stopwatch for elapsed time. The URI parser remains portable. Use .NET for encoding base64 and check the two decoding alphabets separately because only ordinary base64 accepts whitespace and optional padding.

Use fixed-argument interop. On Apple silicon a C variadic argument goes on the stack, so a fixed .NET signature may only call such a function when the variable part is empty.

## Text and events

Use the portable scalar codecs, abort subscriptions and event listener ordering. A signal stores a single wake until consumed. Post an uncaught listener failure as a counted operation so normal loop completion cannot lose the report.

Performance entries use a monotonic clock offset by process age. Buffered observers share the thread timeline, collect matching records in insertion order and post one notification per batch.

Every retained callback uses Kept. Ending detaches it before another call can start, and releases the captured environment exactly once after the last active invocation returns.

## Streams

Queueing, backpressure, piping and transforms are portable. BrotliDecoder exposes incremental consumption directly. The .NET stream wrappers for deflate cannot report a member boundary and the exact remaining input, so use the host zlib ABI for those codecs. Pin input and output only during each codec call. A complete input stays borrowed across synchronous block reads. An incremental write retains its input until consumed. Latch the first codec failure.

## URLs and network connections

The portable parser calls ICU for nontransitional UTS 46 conversion. IdnMapping enforces DNS length limits that the URL parser ignores. Use the matching ICU libraries already loaded by the host and resolve each entry once.

Keep address lookup flags, service names and resolver order through getaddrinfo and getnameinfo. A Socket owns one transport and interrupts outstanding operations on close. The connection module owns the queue for each direction. SslStream carries plaintext directly through NetworkStream, so only the native TLS declaration module changes. The server selection callback hands the name back to the program as a task and awaits the selected options. Disable session resumption on listeners requesting client certificates or selecting by name. Verify the negotiated protocol and explicit cipher selection before returning any session, including a resumed one. The pool limits idle sockets per key and in total. The expiry timer posts to the owning thread. The timer and loop registration refer weakly to the pool. Explicit close and loop shutdown release sockets immediately. Collection of an abandoned pool releases its native sockets without calling user code.

Use the same ordered host errno table for socket, file and process errors and os.constants. A blocked writer copies at most 64 KiB into SendAsync. The existing writer waits for readiness and acknowledges the completed byte count on its retry at the same offset. This keeps shutdown after the final accepted byte and avoids polling during backpressure.

Unix listeners retain their containing directory and check the socket type, device and inode there before unlinking. A peek that consumes a connection reset saves it for the read, so a closing read can treat it as EOF. Both peers restrict TLS to the intersection with versions 1.2 and 1.3 at session creation. Read one plaintext record and retain its unread suffix in the session. A record consumed in full does not prevent connection reuse.

## Web Crypto and network clients

The portable API owns Web Crypto policy, usages and permitted formats. Native key handles retain an independent public key, clear secret material on release and serialize access to each provider. Agreement takes both locks in handle order. All native exports check extractability. Use System.Security.Cryptography for supported operations. Choose OpenSSL 3 before calling an operation only for Ed25519, X25519, AES-CTR, unpadded AES-KW, nonstandard RSA generation, OAEP labels, other PSS salt sizes and GCM lengths outside the host API. Clear and inspect the thread error queue within one synchronous operation. A failed authentication clears the output buffer.

Fetch uses the same socket and TLS providers as the portable HTTP engine. Blob storage takes ownership of its input array. A slice shares the immutable backing bytes. A public read returns an independent array. A WebSocket frame reserves its final size once, writes network byte order lengths and applies the four-byte mask in place in the destination.

## Native dependencies

Linux uses the system libcrypto.so.3. For macOS arm64 globals-csharp ships OpenSSL 3 libcrypto for both packages, built from a pinned release with its source checksum verified and its licence included. A security release of OpenSSL requires a new release of globals-csharp. Select runtimes/<rid>/native assets at build and publish, including NativeAOT. Load bundled libraries only from beside the program on first use.

WebSocket startup retains the callback and its pending activity after the first delivery. Cancellation posts release to the program loop after the socket state lock has been released. The shutdown registration remains armed until disposal. Ordinary one-shot timers still release on delivery.

## Date and internationalization

Date uses the UTC clock from .NET and the host's reentrant calendar calls
for the full ECMAScript year range, historical offsets in seconds and the
local zone abbreviation. Local wall time selects the first occurrence in an
overlap and advances over a gap. The portable calendar and ISO parser own
the remaining date arithmetic.

Intl uses the same host ICU loader as URL. Globalization alone lacks the
formatted parts, ranges, locale options and field positions used by the
public interfaces. Locale names cross as UTF-8. Segments, ranges and
formatted parts use UTF-16 indices. Formatter owners retain native handles
until the final result has been copied. Resolve the matching release
entry before opening a handle. Keep that address through failure and
disposal so finalizers never need to look up a symbol. The globals module re-exports the
public types and operations without a second implementation.

Collation, segmentation and formatted results use cached ICU function
pointers, including the conversion of each result into a value. The underlying libraries stay loaded for the
life of the process. Both providers use one pinned zlib adapter for chunked
input, flush modes, dictionary negotiation and gzip member boundaries.

CompressionStream rejects trailing data and reports incomplete input.
The node:zlib entry preserves Node error codes and stops at the end of
a single zlib stream. Both decoders can process consecutive gzip members.

## Provider namespace

All native source files declare `tsonic.globals_csharp`. The package name determines the namespace. Pinned native sources agree byte for byte after this line. Provider handles remain local to the package that created them.

Datagram connect and disconnect change the peer address on the same
descriptor, preserving outstanding receives. A zero delay yields to the
dispatcher before another batch of datagrams.

Locale lists report malformed language tags separately from invalid options, following the common Intl contract.

## Native release checks

This repository owns the release list and the prepack check used by both
providers. Node pins both files and builds the native assets. Each checkout
checks its own staged files using the package name, required architectures,
source and binary stamps, and the digest of the license from each release.
Linux Node binaries must require glibc 2.27 or earlier.

## Source structure

`npm run check:structure` checks the source pins and counts each module with
its companion files as one unit. Public import names at the source root
are exempt from the 20-unit limit. Within modules and native probe folders
the limit applies. The SDK's C# parser checks signatures and function
lengths in source and probes for both platform selections. It is a test
dependency only. The shared Tsonic declarations stay at their source pins.

Only fixed native signatures can exceed five inputs. The six here are
`EVP_DigestSignInit_ex`, `EVP_DigestVerifyInit_ex`, `EVP_CipherInit_ex`,
`getnameinfo` and the Linux and macOS bindings for `deflateInit2_`.
