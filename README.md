# @tsonic/globals-csharp

This package provides the Tsonic `js:` modules for .NET 11 on Linux x64
and macOS on Apple silicon. Use `js:globals` for the public re-exports.
The .NET project copies the native libraries for the selected runtime
beside the program on build and publish, including NativeAOT.

macOS builds include libcrypto 3 for operations outside .NET cryptography.
Linux uses the system libcrypto.so.3. Install an updated package to receive
fixes for the bundled OpenSSL library. See [host differences](docs/differences.md).
