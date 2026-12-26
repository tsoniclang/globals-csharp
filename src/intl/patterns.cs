namespace tsonic.globals_csharp;
using System;
using System.Runtime.InteropServices;

internal static class IcuPatterns
{
    internal static int Style(string value) => value switch
    {
        "full" => 0,
        "long" => 1,
        "medium" => 2,
        "short" => 3,
        _ => -1
    };
    internal static string Zone(string? zone)
    {
        if (zone is null)
        {
            unsafe
            {
                var get = (delegate* unmanaged[Cdecl]<char*, int, int*, int> )HostIcu.Symbol("ucal_getDefaultTimeZone");
                int status = 0, n = get(null, 0, &status);
                Check(n, status, "System zone");
                char[] b = new char[checked(n + 1)];
                status = 0;
                fixed (char* p = b)
                    n = get(p, b.Length, &status);
                Check(n, status, "System zone");
                zone = new string (b, 0, n);
            }
        }

        unsafe
        {
            var canonical = (delegate* unmanaged[Cdecl]<char*, int, char*, int, byte*, int*, int> )HostIcu.Symbol("ucal_getCanonicalTimeZoneID");
            int code = 0;
            byte system = 0;
            char first = '\0';
            int length;
            fixed (char* input = zone)
                length = canonical(input, zone.Length, &first, 1, &system, &code);
            Check(length, code, "Invalid time zone");
            char[] output = new char[checked(length + 1)];
            code = 0;
            fixed (char* input = zone)
            fixed (char* p = output)
                length = canonical(input, zone.Length, p, output.Length, &system, &code);
            Check(length, code, "Invalid time zone");
            if (system == 0)
                throw intl_icu.Invalid("Invalid time zone");
            string result = new(output, 0, length);
            return result is "Etc/UTC" or "Etc/GMT" ? "UTC" : result;
        }
    }

    internal static void Check(int length, int status, string text)
    {
        if (length < 0 || status > 0 && status != 15)
            throw intl_icu.Invalid(text);
    }

    internal static string Best(string locale, string skeleton)
    {
        byte[] id = IcuLocale.Utf8(locale);
        int status = 0;
        nint handle;
        unsafe
        {
            fixed (byte* p = id)
                handle = ((delegate* unmanaged[Cdecl]<byte*, int*, nint> )HostIcu.Symbol("udatpg_open"))(p, &status);
            if (status > 0 || handle == 0)
            {
                if (handle != 0)
                    ((delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("udatpg_close"))(handle);
                throw intl_icu.Invalid("Date patterns");
            }

            try
            {
                var get = (delegate* unmanaged[Cdecl]<nint, char*, int, int, char*, int, int*, int> )HostIcu.Symbol("udatpg_getBestPatternWithOptions");
                fixed (char* p = skeleton)
                {
                    status = 0;
                    int n = get(handle, p, skeleton.Length, 1 << 11, null, 0, &status);
                    Check(n, status, "Date pattern");
                    char[] b = new char[checked(n + 1)];
                    status = 0;
                    fixed (char* q = b)
                        n = get(handle, p, skeleton.Length, 1 << 11, q, b.Length, &status);
                    Check(n, status, "Date pattern");
                    return new string (b, 0, n);
                }
            }
            finally
            {
                ((delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("udatpg_close"))(handle);
            }
        }
    }

    internal static string Pattern(nint formatter)
    {
        unsafe
        {
            var get = (delegate* unmanaged[Cdecl]<nint, byte, char*, int, int*, int> )HostIcu.Symbol("udat_toPattern");
            int status = 0, n = get(formatter, 0, null, 0, &status);
            Check(n, status, "Formatter pattern");
            char[] b = new char[checked(n + 1)];
            status = 0;
            fixed (char* p = b)
                n = get(formatter, 0, p, b.Length, &status);
            Check(n, status, "Formatter pattern");
            return new string (b, 0, n);
        }
    }

    internal static string Skeleton(string pattern)
    {
        unsafe
        {
            var get = (delegate* unmanaged[Cdecl]<nint, char*, int, char*, int, int*, int> )HostIcu.Symbol("udatpg_getSkeleton");
            fixed (char* source = pattern)
            {
                int status = 0, n = get(0, source, pattern.Length, null, 0, &status);
                Check(n, status, "Date skeleton");
                char[] b = new char[checked(n + 1)];
                status = 0;
                fixed (char* p = b)
                    n = get(0, source, pattern.Length, p, b.Length, &status);
                Check(n, status, "Date skeleton");
                return new string (b, 0, n);
            }
        }
    }

    internal static string? Cycle(string pattern)
    {
        bool quoted = false;
        foreach (char c in pattern)
        {
            if (c == '\'')
                quoted = !quoted;
            else if (!quoted)
            {
                string? value = c switch
                {
                    'K' => "h11",
                    'h' => "h12",
                    'H' => "h23",
                    'k' => "h24",
                    _ => null
                };
                if (value is not null)
                    return value;
            }
        }

        return null;
    }
}
