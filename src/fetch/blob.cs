namespace tsonic.globals_csharp;
using System;

public static class fetch_blob
{
    public sealed class NativeBlob : IEquatable<NativeBlob>
    {
        internal readonly byte[] Data;
        internal readonly int Start, End;
        internal readonly string Media;
        internal NativeBlob(byte[] data, int start, int end, string media)
        { Data = data; Start = start; End = end; Media = media; }
        public bool Equals(NativeBlob? other) => other is not null && ReferenceEquals(Data, other.Data) && Start == other.Start && End == other.End && Media == other.Media;
        public override bool Equals(object? other) => Equals(other as NativeBlob);
        public override int GetHashCode() => HashCode.Combine(Data, Start, End, Media);
    }
    public static NativeBlob storeBytes(ReadOnlySpan<byte> data, string media) => new(data.IsEmpty ? new byte[0] : data.ToArray(), 0, data.Length, media);
    public static NativeBlob byteRange(NativeBlob blob, long start, long end, string media) =>
        new(blob.Data, checked(blob.Start + (int)start), checked(blob.Start + (int)end), media);
    public static byte[] readBytes(NativeBlob blob) => blob.Data.AsSpan(blob.Start, blob.End - blob.Start).ToArray();
    public static long byteCount(NativeBlob blob) => blob.End - blob.Start;
    public static string mediaTypeOf(NativeBlob blob) => blob.Media;
}
