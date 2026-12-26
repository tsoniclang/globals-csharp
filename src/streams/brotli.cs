using System;
using System.Buffers;
using System.IO;
using System.IO.Compression;

public static class streams_brotli
{
    public sealed class NativeBrotli : IDisposable
    {
        internal BrotliDecoder Decoder;
        internal readonly CodecInput Input = new();
        internal readonly byte[] Block = new byte[65536];
        ~NativeBrotli() { Dispose(); }
        public void Dispose() { Decoder.Dispose(); GC.SuppressFinalize(this); }
    }
    public static NativeBrotli nativeBrotli() => new();
    public static void putBrotli(NativeBrotli decoder, byte[] data, bool finish)
    {
        decoder.Input.Begin(data, finish);
    }
    public static byte[]? nextBrotli(NativeBrotli decoder)
    {
        var input = decoder.Input;
        if (input.Failure is not null) throw new InvalidDataException(input.Failure);
        if (!input.Pending) return null;
        try { return Pull(decoder); }
        catch (Exception error) { input.Fail(error.Message); throw; }
    }

    private static byte[]? Pull(NativeBrotli decoder)
    {
        var input = decoder.Input;
        byte[] block = decoder.Block;
        OperationStatus status = decoder.Decoder.Decompress(input.Data.AsSpan(input.Offset), block, out int read, out int written);
        input.Offset += read;
        if (status == OperationStatus.InvalidData) throw new InvalidDataException("Invalid Brotli data");
        if (status == OperationStatus.Done)
        {
            if (input.Offset != input.Data.Length) throw new InvalidDataException("Unexpected bytes after Brotli data");
            input.Consumed(true);
        }
        else if (status == OperationStatus.NeedMoreData)
        {
            if (input.Final) throw new InvalidDataException("Incomplete Brotli data");
            input.Consumed(false);
        }
        else if (written == 0) throw new InvalidDataException("Brotli decoder made no progress");
        return written == 0 ? null : block.AsSpan(0, written).ToArray();
    }
}
