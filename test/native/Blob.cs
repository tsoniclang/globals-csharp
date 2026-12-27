namespace tsonic.globals_csharp;
using System;
internal static class BlobProbe
{
    internal static void Main()
    {
        var full = fetch_blob.storeBytes(new byte[] {1, 2, 3, 4}, "x");
        var bytes = fetch_blob.readBytes(full);
        bytes[1] = 0;
        if (fetch_blob.readBytes(full)[1] != 2) throw new Exception("read leaked backing array");
        var view = fetch_blob.byteRange(full, 1, 4, "y");
        var last = fetch_blob.byteRange(view, 1, 3, "z");
        if (!fetch_blob.readBytes(last).AsSpan().SequenceEqual(new byte[] {3, 4}) || fetch_blob.byteCount(last) != 2 || fetch_blob.mediaTypeOf(last) != "z") throw new Exception("nested blob");
    }
}
