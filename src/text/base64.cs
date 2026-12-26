using System;
using System.Collections.Generic;

public static class text_base64
{
    public static string encodeBytes(ReadOnlySpan<byte> data, bool url)
    {
        return url ? System.Buffers.Text.Base64Url.EncodeToString(data) : Convert.ToBase64String(data);
    }
    public static byte[]? decodeText(string text, bool url)
    {
        var output = new List<byte>(text.Length / 4 * 3);
        int bits = 0, pending = 0, padding = 0;
        foreach (char c in text)
        {
            if (!url && c is '\t' or '\n' or '\f' or '\r' or ' ') continue;
            if (!url && c == '=' && padding < 2) { padding++; continue; }
            int n = c switch
            {
                >= 'A' and <= 'Z' => c - 'A',
                >= 'a' and <= 'z' => c - 'a' + 26,
                >= '0' and <= '9' => c - '0' + 52,
                '+' when !url => 62,
                '-' when url => 62,
                '/' when !url => 63,
                '_' when url => 63,
                _ => -1
            };
            if (n < 0 || padding != 0) return null;
            pending = (pending << 6) | n;
            bits += 6;
            if (bits >= 8)
            {
                bits -= 8;
                output.Add((byte)(pending >> bits));
                pending &= (1 << bits) - 1;
            }
        }
        return bits == 6 || (padding != 0 && bits != padding * 2) || (url && pending != 0)
            ? null : output.ToArray();
    }
}
