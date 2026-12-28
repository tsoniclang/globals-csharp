# Low-level design of js: on C#

[High-level design](HLD.md) · [Public contract](https://github.com/tsoniclang/globals-js/blob/main/docs/scope.md)

## 1. Rules

The public contract fixes import names, overloads, values and observable
failures. The shared Tsonic modules own portable state and policy. Native
declarations and adjacent rules describe the C# operations they need.
The program owns the dispatcher. A provider can post work to it and borrow
its end token through IServiceProvider. Only the program thread enters
user callbacks.

Use .NET 11 on Linux x64 and macOS arm64. The SDK project includes only
provider sources. Keep trimming and NativeAOT diagnostics enabled. Bind
by the package namespace `tsonic.globals_csharp`, module path and declared
member. Nested handles belong to that provider, even where another
package builds the same source under its own namespace.

## 2. Module map

Each public name selects `src/<name>.ts`. Implementation files in the
corresponding directory are private. The table names the native owners
relative to `src/` with the `.cs` suffix omitted. The private network,
system and subscription files have no public import.

| Name | Public operation and policy | Native owner |
| --- | --- | --- |
| number | Parse a complete token, reject overflow, preserve the specified numeric predicates | `number` uses checked radix accumulation and invariant decimal parsing |
| math | Constants and scalar operations | `math` uses System.Math, handling ties, signed zero and power cases explicitly |
| text | Scalar conversion and incremental decoder state | `text/join` joins the requested byte ranges |
| base64 | Latin-1 validation, alphabet and padding | `text/base64` uses .NET conversion after alphabet checks |
| uri | URI and component escape rules | Portable text operations |
| clone | Copy values permitted by the type system | Language copy operation |
| date | Calendar arithmetic, ISO syntax and local time choice | `date` reads UTC time and reentrant host calendar data |
| intl | Option validation, locales, formatting, ranges and segments | `intl/` uses cached ICU entry points |
| url | Parsing, normalization and live search parameters | `url/host` uses the ICU loader of Intl |
| console | Program-local groups, output, timing and trace | `console` writes to the selected stream and uses Stopwatch and the .NET stack |
| timers | Registration, cancellation, refresh and reference observation | `timers`, `timers/handles` and the program dispatcher |
| abort | Explicit reason, linked signals and timeout | Portable subscriptions and timers |
| events | Listener order, removal and task notification | `events/wake` and `subscriptions/report` |
| performance | Timeline, filtering, buffering and observer delivery | `performance/clock` reads elapsed time offset by process age |
| streams | Demand, piping, transforms, tee and cancellation | `streams/input`, `streams/compression` and `streams/brotli` |
| crypto | Algorithm, usage, format and permission checks | `crypto/` implements provider operations under §5 |
| fetch | Request and response state, integrity, redirect and body policy | `fetch/blob`, `fetch/pool` and the connection services |
| websocket | Opening, delivery, control frames and shutdown | `websocket/frames`, `websocket/lifetime` and the connection services |
| globals | Re-export the portable surface | No extra native entry |

### Structure check

[tsonic.json](../tsonic.json) lists internal modules. Resolve every public
root and compare its declarations and rules with the pinned source.
A declaration, its facts and companion files form one unit. Keep at most
20 units in a module or native probe folder. The public import names at
the source root are exempt. The SDK parser checks signatures and function
lengths under both platform selections. It belongs to the tests.

### Fixed inputs

Preserve the public signatures in the form. The six native declarations
over five inputs have fixed ABIs. They are EVP_DigestSignInit_ex,
EVP_DigestVerifyInit_ex, EVP_CipherInit_ex, getnameinfo and the two host
bindings of deflateInit2_. Use fixed-argument interop. On Apple silicon a
fixed signature can call a variadic function only with an empty variadic
part.

### Source and test inventory

The module map owns the public entries. The `files` lists in
[form.json](../form.json) enumerate the pinned sources by exact path.
Compare the union of those source paths and the native inventory with
the files below `src/` in both directions. Apply the same check to the
test inventory below `test/`. Exclude build output directories. Reject
missing, extra and multiply assigned files. The first directory below
`src/` names the owner, with the root files owned by their public module
or by the package for the crate root.

#### Local declarations and rules

| File | Responsibility |
| --- | --- |
| `src/network/tls.ts` | Declare the transport operations for SslStream. |
| `src/network/tls.rules.json` | Specify the facts at the SslStream boundary. |

#### Native sources

| File | Responsibility |
| --- | --- |
| `src/console.cs` | Write output, errors and native trace frames. |
| `src/crypto/bytes.cs` | Supply random bytes and asynchronous digest operations. |
| `src/crypto/cipher.cs` | Encrypt, decrypt, authenticate and wrap validated byte ranges. |
| `src/crypto/derive.cs` | Derive key material using the selected provider. |
| `src/crypto/evp.cs` | Own OpenSSL operation contexts and errors. |
| `src/crypto/evp_ctr.cs` | Implement the specified counter width for AES-CTR. |
| `src/crypto/evp_native.cs` | Declare the fixed OpenSSL 3 entry points. |
| `src/crypto/evp_wrap.cs` | Apply the unpadded key wrap operation. |
| `src/crypto/fields.cs` | Convert the fields of portable key representations. |
| `src/crypto/handles.cs` | Own key state and release native or secret material. |
| `src/crypto/keys.cs` | Create, import and export keys according to the requested format. |
| `src/crypto/signature.cs` | Sign and verify with the selected key. |
| `src/date.cs` | Read UTC time and convert instants to local offsets and zone names. |
| `src/events/wake.cs` | Retain one wake for an event waiter. |
| `src/fetch/blob.cs` | Share immutable ranges and copy the visible bytes on read. |
| `src/fetch/pool.cs` | Bind the fetch idle pool and its limits to the program. |
| `src/intl/closer.cs` | Resolve release functions before acquiring Intl handles. Keep this owner helper separate from the ICU loader shared with node:. |
| `src/intl/collator.cs` | Apply locale and collation options to comparisons. |
| `src/intl/dates.cs` | Format instants and date ranges with the selected calendar. |
| `src/intl/display.cs` | Resolve localized display names. |
| `src/intl/formatted.cs` | Own formatted result handles and copy output before disposal. |
| `src/intl/icu.cs` | Provide the common ICU identity and entry point access. |
| `src/intl/lists.cs` | Format ordered lists and their element positions. |
| `src/intl/locale.cs` | Read and transform locale components. |
| `src/intl/numbers.cs` | Format numbers and number ranges. |
| `src/intl/parts.cs` | Convert native spans into ordered public parts. |
| `src/intl/patterns.cs` | Resolve ICU formatting patterns. |
| `src/intl/plurals.cs` | Choose plural categories for values and ranges. |
| `src/intl/relative.cs` | Produce relative-time text and fields. |
| `src/intl/segmenter.cs` | Iterate segment boundaries in UTF-16 units. |
| `src/intl/tags.cs` | Validate and canonicalize locale identifiers. |
| `src/intl/values.cs` | Expose the supported locale values. |
| `src/math.cs` | Implement host floating-point operations and exceptional numeric cases. |
| `src/network/address.cs` | Resolve names, services and host addresses. |
| `src/network/context.cs` | Own TLS configuration, authorities and certificate policy. |
| `src/network/framing.cs` | Measure a printable ASCII run up to a delimiter or control byte. |
| `src/network/options.cs` | Convert portable options to socket settings. |
| `src/network/path.cs` | Keep Unix socket path identity through close. |
| `src/network/pool.cs` | Own reusable connections, expiry and disposal. |
| `src/network/socket.cs` | Own the transport and readiness or completion state. |
| `src/network/tls.cs` | Drive negotiation, encrypted reads and writes, and close. |
| `src/number.cs` | Convert numeric tokens and check whole inputs. |
| `src/performance/clock.cs` | Read the monotonic program clock. |
| `src/streams/brotli.cs` | Retain the incremental Brotli decoder and its input. |
| `src/streams/compression.cs` | Drive zlib, including flush and member boundaries. |
| `src/streams/input.cs` | Hold codec input and advance by consumed bytes. |
| `src/subscriptions/report.cs` | Queue a failed listener for program-level reporting. |
| `src/system/Bundled.cs` | Locate the runtime-specific native asset beside the program. |
| `src/system/Dispatch.cs` | Return readiness and failures to the owning program. |
| `src/system/HostError.cs` | Map host errors to the shared ordered code table. |
| `src/system/Kept.cs` | Detach callbacks on end and release after their last invocation. |
| `src/text/base64.cs` | Convert validated Latin-1 and Base64 data. |
| `src/text/join.cs` | Join visible byte ranges into one result. |
| `src/timers.cs` | Schedule, refresh, reference and cancel timer registrations. |
| `src/timers/handles.cs` | Keep the shared identity and state of a timer registration. |
| `src/url/host.cs` | Apply nontransitional UTS 46 conversion to a domain. |
| `src/websocket/frames.cs` | Encode a frame and apply the client mask. |
| `src/websocket/lifetime.cs` | Keep an active session scheduled until completion or cancellation. |

#### Test files

| File | Responsibility |
| --- | --- |
| `test/cost/web.cs` | Measure the native web operations on the same inputs as the portable clients. |
| `test/architecture/limits/Program.cs` | Check both platform selections, input counts and function lengths. |
| `test/architecture/limits/limits.csproj` | Select the SDK parser for the test program. |
| `test/native/Blob.cs` | Exercise shared storage and independent reads. |
| `test/native/Clock.cs` | Exercise elapsed time, clock order and observer delivery when the current context changes. |
| `test/native/Compression.cs` | Exercise incremental input and member boundaries. |
| `test/native/Datagram.cs` | Exercise datagram peer changes. |
| `test/native/Frame.cs` | Exercise masking and frame lengths. |
| `test/native/Network.cs` | Exercise socket reads and writes. |
| `test/native/Numbers.cs` | Exercise numeric conversion and exceptional values. |
| `test/native/Output.cs` | Exercise output streams and traces. |
| `test/native/Pool.cs` | Exercise connection expiry and shutdown. |
| `test/native/Pressure.cs` | Exercise backpressure and partial writes. |
| `test/native/Signal.cs` | Exercise early and pending wakes. |
| `test/native/Timers.cs` | Exercise registration refresh and cancellation. |
| `test/native/Tls.cs` | Exercise session negotiation and reuse. |
| `test/native/UrlHost.cs` | Exercise host conversion. |
| `test/native/WebCrypto.cs` | Exercise key operations and failure paths. |
| `test/native/intl/collator.cs` | Check Intl collator results and boundaries. |
| `test/native/intl/date.cs` | Check the host calendar bridge. |
| `test/native/intl/dates.cs` | Check locale date and range formatting. |
| `test/native/intl/display.cs` | Check Intl display results and boundaries. |
| `test/native/intl/intl-all.cs` | Run the Intl probes together. |
| `test/native/intl/lists.cs` | Check Intl lists results and boundaries. |
| `test/native/intl/locale.cs` | Check Intl locale results and boundaries. |
| `test/native/intl/numbers.cs` | Check Intl numbers results and boundaries. |
| `test/native/intl/parts.cs` | Check Intl parts results and boundaries. |
| `test/native/intl/plurals.cs` | Check Intl plurals results and boundaries. |
| `test/native/intl/relative.cs` | Check Intl relative results and boundaries. |
| `test/native/intl/segmenter.cs` | Check Intl segmenter results and boundaries. |
| `test/native/intl/tags.cs` | Check Intl tags results and boundaries. |
| `test/native/intl/values.cs` | Check Intl values results and boundaries. |
| `test/architecture/package.mjs` | Verify the staged native assets, release stamps and licences. |
| `test/architecture/native/approved.tsv` | Record exact source approvals and their reasons. |
| `test/architecture/native/remaining.tsv` | Freeze the unapproved source inventory. |
| `test/architecture/structure.mjs` | Check source pins, namespaces, module units and the inventory. |

## 3. Shared sources

[form.json](../form.json) identifies the globals-mojo revision and the
files used unchanged. Update a shared definition at its source. Keep the
rules and implementation together in review. Node takes the common
native facilities from this package. Compare those sources byte for byte
after the namespace line. Both builds keep their own handles. Keep the
release list and the package check here for both providers.

## 4. Shared platform operations

### Delivery, waiting and failure

`system/Dispatch` posts work to the program. `system/Kept` retains each
callback. Enter a live registration before invoking it and leave it even
on failure. Ending detaches first. Release its environment exactly once
after the last active invocation returns. Post listener failures as
counted work so normal loop completion cannot discard them.

A timer thread posts readiness tagged with the current generation.
Refresh and cancellation invalidate a pending post. Detach a one-shot
registration before entry. Cancel pending registrations at shutdown.
A timer can wake a waiting program. A reference flag or listener does
not extend program lifetime beyond main and background work. A signal
retains one unconsumed wake.

Each performance observer uses the program loop captured at registration
for both delivery and shutdown. Recording can run on any thread. Post one
notification per batch to the registered loop even if the current
synchronization context changes. Preserve entry order within each batch.

### Network and errors

`system/HostError` owns the ordered errno mapping reused by Node. Keep
symbolic codes and operation context when crossing into Tsonic. Preserve
a reset consumed by peek for the closing read. In `network/`, `address`
uses getaddrinfo and getnameinfo with flags, service names and host order.
`socket`, `options` and `path` own one descriptor, its settings and Unix
path identity. Retain the parent directory and verify type, device and
inode before unlink. Close interrupts outstanding operations. A datagram
peer change preserves the descriptor and pending receives. Yield before
a further batch at zero delay.

The connection layer serializes each direction independently. A blocked
writer copies at most 64 KiB into SendAsync. Wait for completion. At the
same offset consume the completed count exactly once before advancing or
shutting down. `framing` supplies protocol primitives. The portable owner
controls the order of headers, payload, backpressure and completion.

`context` and `tls` layer SslStream over NetworkStream. Return the server
name to the program as a task and await its selection. Intersect both
peers' choices with TLS 1.2 and 1.3. Disable resumption for name selection
or requested client certificates. Validate protocol and explicit cipher
choices even on a resumed session. Hold the unread suffix of one plaintext
record, clearing it when exhausted so it cannot prevent reuse.

`pool` enforces per-key and total idle limits. The expiry timer posts to
the owning thread. Timer and end registrations hold weak references to
the pool. Explicit close and shutdown release idle sockets immediately.
Collection of an abandoned pool releases sockets without entering user
code.

## 5. Native files

### Native service lifetime

**Intl and URL.** In `intl/`, `icu` owns the process-lifetime library
selection and cached symbols. `locale`, `tags` and `values` distinguish
invalid tags from invalid options. `collator`, `dates`, `display`,
`lists`, `numbers`, `plurals`, `relative` and `segmenter` own their service
operations. `patterns`, `formatted` and `parts` produce the public fields
and ranges. Resolve the release function before acquisition and keep it
through disposal. Copy the result before releasing its formatter.
Use UTF-8 locale names and UTF-16 field and segment positions. Use
nontransitional UTS 46 without DNS length restrictions for URL hosts.
Date uses second-resolution historic offsets and the local zone label.
Select the first instant in a fold and advance across a gap.

**Codecs.** Ordinary base64 alone permits whitespace and omitted padding.
Borrow complete input across synchronous reads. Retain incremental input
until consumed. Pin buffers only across each native call. Use BrotliDecoder
for incremental consumption and the shared zlib adapter for exact deflate
member boundaries, dictionaries and flush states. Latch the first failure.
CompressionStream reports incomplete input and trailing data. Consecutive
gzip members remain distinct from trailing garbage.

**Crypto.** In `crypto/`, `handles`, `fields` and `keys` own key identity,
material and conversion. `bytes`, `cipher`, `derive` and `signature` select
System.Security.Cryptography for supported operations. Select the
`evp`, `evp_native`, `evp_ctr` or `evp_wrap` path before execution for
the exceptions listed in the HLD. Keep the error queue local to one
synchronous call. Check extractability at export. Clear output on
authentication failure and secret buffers on release. Own an independent
public key. Serialize access to each provider and take pairs of locks in
handle order.

### Native resource lifetime

Take ownership of Blob input once. Slices share immutable storage and a
read returns a new array covering only the visible bytes. The fetch pool
uses the shared network lifetime. Allocate a WebSocket frame once, encode
lengths in network order and apply its four-byte mask in the destination.
WebSocket startup retains its callback and activity beyond first delivery.
Release the socket state lock before posting cancellation. Keep the end
registration until disposal.

`system/Bundled` loads a bundled library on first use beside the program.
Linux uses system libcrypto.so.3. macOS arm64 uses the pinned OpenSSL 3
asset distributed by this package for both providers. Include it for the
selected runtime in builds and publication including NativeAOT. Follow
the release and licence requirements in the HLD for every update.

## 6. Tests

### Source and dependency checks

Use the shared source check in `libs/test/architecture/native.mjs`.
Run `npm run check:native` with the libraries repository next to this
one or set `TSONIC_LIBS` to that checkout. Freeze unapproved content by
digest and line count. Never admit a new entry in the replacement list.
The publication check rejects remaining files shipped by this package.

Run the native source check from the architecture test. Inventory tracked
and unignored new files across the repository, including tests. Compare
each C#, Rust and Mojo source against one of two disjoint lists under
`test/architecture/native/`. The approved list starts empty. A future
entry must name its exact file, purpose, reason ets cannot implement it
and the recorded approval of all three core reviewers. The replacement
list records the existing paths and line counts. It can only shrink.
Check it against the base revision so a new path or a raised limit cannot
pass by being added to the list. Require the recorded count to match the
file. Report missing, unexpected and changed files. Reject handwritten C.
Compiler output in ignored build directories is outside the inventory.

List the direct and indirect dependencies of each shipping configuration.
Check package identity, provenance and resolved version against the
approved graph, including native artifacts outside the package manager.
An unrecognized dependency or missing evidence fails verification.

### Contract checks

Build every Tsonic entry and run the common globals-js clients against
this package. Compare results, errors and callback traces. Exercise
delivery after main, refresh versus an already posted wake, cancellation
inside a callback, observer batching and early termination of streams.
Run `test/architecture/structure.mjs` and `test/architecture/limits` against the pinned inputs and
both platform selections.

### Native controls

The probes under `test/native` cover Numbers, Output, Clock, Timers,
Signal, Blob, Compression, WebCrypto, UrlHost, Frame, Pool, Network, Tls,
Datagram and Pressure. The Intl probes exercise the service families,
locale errors, part offsets, date and range results. Check partial
writes, interruption on close and failure during acquisition as well as
success. `test/architecture/package.mjs` checks the package-specific release inventory
in `native/releases.json`, required architectures, source and binary
stamps and licence digests for the staged assets.

### Paired measurements

Use `test/cost/web.cs` with identical inputs and equivalent observable
results. Count all generated parts of a client module together. Keep
runtime, provider and common helper files separate from that count.
