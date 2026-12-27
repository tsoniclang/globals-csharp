# @tsonic/globals-csharp

This package provides the Tsonic `js:` modules for .NET 11 on Linux x64
and macOS on Apple silicon. Use `js:globals` for the public re-exports.
The .NET project copies the native libraries for the selected runtime
beside the program on build and publish, including NativeAOT.

Start in a [C# application](https://github.com/tsoniclang/tsonic/blob/main/docs/handbook/csharp/build.md) with SDK `11.0.100`
and target framework `net11.0`. Keep the `js:globals` import when switching targets. Install the
[matching package for JavaScript, Mojo, C# or Rust](https://github.com/tsoniclang/tsonic/blob/main/docs/handbook/modules/packages.md#match-the-import-to-the-package)
for Tsonic 0.3.0.

```sh
npm install @tsonic/globals-csharp
dotnet add reference node_modules/@tsonic/globals-csharp/globals-csharp.csproj
dotnet restore
```

## Native dependencies

For `js:intl` on Linux, .NET must load `libicuuc` and `libicui18n`
with the same major version from 74 through 99. On Apple silicon the
adapter loads `/usr/lib/libicucore.A.dylib`. Compression loads
`libz.so.1` on Linux or `libz.1.dylib` on macOS.

macOS builds include libcrypto 3 for operations outside .NET cryptography.
Linux uses the system libcrypto.so.3. Install an updated package to receive
fixes for the bundled OpenSSL library. See [host differences](docs/differences.md).
Keep `licenses/openssl.txt` with the bundled libcrypto when redistributing it.

## Prepare the npm package

Use adjacent checkouts of `globals-csharp` and
[`node-csharp`](https://github.com/tsoniclang/node-csharp#prepare-the-npm-package).
Run `npm run build:native` from `node-csharp` on each supported host.
Collect both runtime folders with the binaries and their JSON stamps,
then run `node test/architecture/package.mjs` in each checkout.
