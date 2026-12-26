namespace tsonic.globals_csharp;
using System;
using System.IO;
using System.IO.Compression;
using System.Text;
internal static class CompressionProbe
{
    internal static void Run()
    {
        byte[] expected = Encoding.UTF8.GetBytes(new string('x', 100000));
        using var source = new MemoryStream();
        using (var zip = new GZipStream(source, CompressionLevel.Fastest, true)) zip.Write(expected);
        byte[] bytes = source.ToArray();
        using var codec = streams_compression.nativeCodec(31, true, false);
        using var output = new MemoryStream();
        for (int offset = 0; offset < bytes.Length; offset += 3)
        {
            int count = Math.Min(3, bytes.Length - offset);
            streams_compression.nativePut(codec, bytes.AsSpan(offset, count).ToArray(), offset + count == bytes.Length);
            byte[]? next;
            while ((next = streams_compression.nativeNext(codec)) != null) output.Write(next);
        }
        if (!output.ToArray().AsSpan().SequenceEqual(expected)) throw new Exception("gzip incremental read");
    }
}

internal static class CompressionErrorsProbe
{
    internal static void Run()
    {
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Fastest, true)) gzip.WriteByte(42);
        byte[] gzipBytes = output.ToArray();
        using var codec = streams_compression.nativeCodec(31, true, false);
        byte[] trailing = new byte[gzipBytes.Length + 1];
        gzipBytes.CopyTo(trailing, 0); trailing[^1] = 55;
        streams_compression.nativePut(codec, trailing, true);
        try { while (streams_compression.nativeNext(codec) is not null) { } throw new Exception("expected trailing error"); }
        catch (InvalidDataException) { }
        try { streams_compression.nativePut(codec, [], true); throw new Exception("expected latched error"); }
        catch (InvalidDataException) { }
        using var pending = streams_compression.nativeCodec(31, true, false);
        streams_compression.nativePut(pending, gzipBytes, false);
        try { streams_compression.nativePut(pending, [], true); throw new Exception("expected pending error"); }
        catch (InvalidOperationException) { }
        using var members = streams_compression.nativeCodec(31, true, true);
        foreach (byte value in gzipBytes)
        {
            streams_compression.nativePut(members, [value], false);
            while (streams_compression.nativeNext(members) is not null) { }
        }
        streams_compression.nativePut(members, [], true);
        while (streams_compression.nativeNext(members) is not null) { }
    }
}
internal static class BrotliProbe
{
    internal static void Run()
    {
        byte[] input = Encoding.UTF8.GetBytes(new string('a', 80000));
        using var storage = new MemoryStream();
        using (var writer = new BrotliStream(storage, CompressionLevel.Fastest, true)) writer.Write(input);
        byte[] encoded = storage.ToArray();
        using var decoder = streams_brotli.nativeBrotli();
        using var output = new MemoryStream();
        foreach (byte b in encoded)
        {
            streams_brotli.putBrotli(decoder, [b], false);
            byte[]? part;
            while ((part = streams_brotli.nextBrotli(decoder)) is not null) output.Write(part);
        }
        if (!output.ToArray().AsSpan().SequenceEqual(input)) throw new Exception("brotli fragmented input");
        try { streams_brotli.putBrotli(decoder, [0], true); throw new Exception("expected trailing bytes error"); }
        catch (InvalidDataException) { }
    }
}

internal static class CompressionChecks
{
    static void Main()
    {
        foreach (int window in new[] { 31, 15, -15 })
        {
            using var writer = streams_compression.nativeCodec(window, false, false);
            using var reader = streams_compression.nativeCodec(window, true, false);
            using var decoded = new MemoryStream();
            streams_compression.nativePut(writer, [97, 98, 99], true);
            while (streams_compression.nativeNext(writer) is { } encoded)
            {
                streams_compression.nativePut(reader, encoded, false);
                while (streams_compression.nativeNext(reader) is { } bytes) decoded.Write(bytes);
            }
            streams_compression.nativePut(reader, [], true);
            while (streams_compression.nativeNext(reader) is { } rest) decoded.Write(rest);
            if (decoded.ToArray() is not [97, 98, 99]) throw new Exception("codec " + window);
        }
        if (streams_compression.crc32(new byte[1].AsSpan(1), 37) != 37) throw new Exception("empty CRC");
        CompressionProbe.Run();
        CompressionErrorsProbe.Run();
        BrotliProbe.Run();
        using var encoder = streams_compression.nativeCodec(31, false, false);
        streams_compression.nativePut(encoder, [11,12,13], true);
        using var data = new MemoryStream();
        while (streams_compression.nativeNext(encoder) is { } chunk) data.Write(chunk);
        var member = data.ToArray();
        using var decoder = streams_compression.nativeCodec(31, true, true);
        streams_compression.nativePut(decoder, [..member, ..member, 0, 0], true);
        using var result = new MemoryStream();
        while (streams_compression.nativeNext(decoder) is { } chunk) result.Write(chunk);
        if (result.ToArray() is not [11,12,13,11,12,13]) throw new Exception("gzip members");
    }
}
