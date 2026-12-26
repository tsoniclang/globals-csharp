using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.IO;
using System.Text;

static class WebHand
{
    static (nint, string) Icu()
    {
        if (OperatingSystem.IsMacOS()) return (NativeLibrary.Load("/usr/lib/libicucore.A.dylib"), "");
        for (int major = 99; major >= 74; --major)
            if (NativeLibrary.TryLoad($"libicui18n.so.{major}", out nint library)) return (library, $"_{major}");
        throw new DllNotFoundException("ICU4C");
    }

    static unsafe (long, long) Numbers()
    {
        var (library, suffix) = Icu();
        nint Symbol(string name) => NativeLibrary.GetExport(library, "unumf_" + name + suffix);
        try
        {
            var open = (delegate* unmanaged[Cdecl]<char*, int, byte*, int*, nint>)Symbol("openForSkeletonAndLocale");
            var openResult = (delegate* unmanaged[Cdecl]<int*, nint>)Symbol("openResult");
            var format = (delegate* unmanaged[Cdecl]<nint, double, nint, int*, void>)Symbol("formatDouble");
            var text = (delegate* unmanaged[Cdecl]<nint, char*, int, int*, int>)Symbol("resultToString");
            var close = (delegate* unmanaged[Cdecl]<nint, void>)Symbol("close");
            var release = (delegate* unmanaged[Cdecl]<nint, void>)Symbol("closeResult");
            nint formatter = 0, result = 0;
            try
            {
                int status = 0;
                char empty = default;
                fixed (byte* locale = "en-US\0"u8) formatter = open(&empty, 0, locale, &status);
                result = openResult(&status);
                if (status > 0 || formatter == 0 || result == 0) throw new InvalidDataException();
                char* buffer = stackalloc char[64];
                long total = 0;
                long start = Stopwatch.GetTimestamp();
                for (int i = 0; i < 20000; ++i)
                {
                    status = 0;
                    format(formatter, i + 0.25, result, &status);
                    int length = text(result, buffer, 64, &status);
                    if (status > 0 || (uint)length > 64) throw new InvalidDataException();
                    string value = new string(buffer, 0, length);
                    if (i == 1234 && value != "1,234.25") throw new InvalidDataException();
                    total += Encoding.UTF8.GetByteCount(value);
                }
                return ((long)Stopwatch.GetElapsedTime(start).TotalNanoseconds, total);
            }
            finally
            {
                if (result != 0) release(result);
                if (formatter != 0) close(formatter);
            }
        }
        finally { NativeLibrary.Free(library); }
    }

    internal static (long, long) Bench(string name)
    {
        if (name == "intl") return Numbers();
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
        else throw new ArgumentException(name);
        return ((long)Stopwatch.GetElapsedTime(start).TotalNanoseconds, total);
    }
}
