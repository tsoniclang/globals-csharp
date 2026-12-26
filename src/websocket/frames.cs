namespace tsonic.globals_csharp;
using System;
using System.Buffers.Binary;
using System.Numerics;

public static class websocket_frames
{
    public static byte[] frame(byte opcode, ReadOnlySpan<byte> data, ReadOnlySpan<byte> mask)
    {
        if (mask.Length != 4 || data.Length > Array.MaxLength - 14) throw new ArgumentOutOfRangeException(nameof(mask), "ERR_OUT_OF_RANGE: Invalid WebSocket frame size");
        int extra = data.Length <= 125 ? 0 : data.Length <= 65535 ? 2 : 8;
        byte[] result = GC.AllocateUninitializedArray<byte>(data.Length + extra + 6);
        result[0] = (byte)(opcode | 128);
        result[1] = extra == 0 ? (byte)(128 + data.Length) : extra == 2 ? (byte)254 : (byte)255;
        if (extra == 2) BinaryPrimitives.WriteUInt16BigEndian(result.AsSpan(2), (ushort)data.Length);
        if (extra == 8) BinaryPrimitives.WriteUInt64BigEndian(result.AsSpan(2), (ulong)data.Length);
        mask.CopyTo(result.AsSpan(2 + extra));
        Span<byte> target = result.AsSpan(extra + 6);
        int i = 0;
        if (Vector.IsHardwareAccelerated && data.Length >= Vector<byte>.Count)
        {
            Span<byte> key = stackalloc byte[Vector<byte>.Count];
            for (int j = 0; j < key.Length; j++) key[j] = mask[j & 3];
            var vector = new Vector<byte>(key);
            for (; i <= data.Length - Vector<byte>.Count; i += Vector<byte>.Count)
                (new Vector<byte>(data.Slice(i, Vector<byte>.Count)) ^ vector).CopyTo(target.Slice(i));
        }
        for (; i < data.Length; i++) target[i] = (byte)(data[i] ^ mask[i & 3]);
        return result;
    }
}
