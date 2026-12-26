namespace tsonic.globals_csharp;
using System;
internal static class FrameProbe
{
    internal static void Main()
    {
        byte[] mask = [1, 2, 3, 4];
        foreach (int size in new[] {0, 125, 126, 65535, 65536})
        {
            byte[] input = new byte[size]; Array.Fill(input, (byte)7);
            byte[] frame = websocket_frames.frame(2, input, mask);
            int start = size <= 125 ? 6 : size <= 65535 ? 8 : 14;
            if (frame.Length != start + size) throw new Exception("frame length");
            for (int i = 0; i < size; i++) if ((frame[start+i] ^ mask[i & 3]) != 7) throw new Exception("frame mask");
        }
    }
}
