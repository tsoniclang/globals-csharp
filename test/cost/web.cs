using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

static class WebHand
{
    internal static (long, long) Bench(string name)
    {
        var culture = CultureInfo.GetCultureInfo("en-US");
        var data = File.ReadAllBytes("unicode");
        string text = File.ReadAllText("unicode");
        long total = 0;
        long start = Stopwatch.GetTimestamp();
        if (name == "encode")
            for (int i = 0; i < 1000; ++i)
            {
                byte[] bytes = Encoding.UTF8.GetBytes(text);
                if (bytes.Length != data.Length || bytes[i] != data[i]) throw new InvalidDataException();
                total += bytes.Length;
            }
        else if (name == "decode")
            for (int i = 0; i < 1000; ++i)
            {
                if (Encoding.UTF8.GetString(data) != text) throw new InvalidDataException();
                total++;
            }
        else if (name == "intl")
            for (int i = 0; i < 20000; ++i)
            {
                string value = (i + 0.25).ToString("N2", culture);
                if (i == 1234 && value != "1,234.25") throw new InvalidDataException();
                total += Encoding.UTF8.GetByteCount(value);
            }
        else throw new ArgumentException(name);
        return ((long)Stopwatch.GetElapsedTime(start).TotalNanoseconds, total);
    }
}
