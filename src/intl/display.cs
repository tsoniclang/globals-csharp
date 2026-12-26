namespace tsonic.globals_csharp;
using System;
using System.Globalization;

public static class intl_display
{
    public sealed class NativeNames : IDisposable
    {
        internal nint Handle;
        internal readonly string Locale;
        internal readonly int Width;
        internal NativeNames(nint handle, string locale, int width)
        {
            Handle = handle;
            Locale = locale;
            Width = width;
        }

        ~NativeNames()
        {
            Dispose();
        }

        public void Dispose()
        {
            if (Handle != 0)
            {
                unsafe { ((delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("uldn_close"))(Handle); }
                Handle = 0;
            }

            GC.SuppressFinalize(this);
        }
    }

    public static NativeNames nativeNames(intl_icu.NativeIntl service, string locale, string style, string languageDisplay)
    {
        byte[] name = IcuLocale.Utf8(locale);
        unsafe
        {
            int* options = stackalloc int[3];
            options[0] = languageDisplay == "dialect" ? 1 : 0;
            options[1] = style == "long" ? 0x200 : 0x201;
            options[2] = 0x301;
            int status = 0;
            nint handle;
            fixed (byte* p = name)
                handle = ((delegate* unmanaged[Cdecl]<byte*, int*, int, int*, nint> )HostIcu.Symbol("uldn_openForContext"))(p, options, 3, &status);
            if (status > 0 || handle == 0)
            {
                if (handle != 0)
                    ((delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("uldn_close"))(handle);
                throw intl_icu.Invalid("Display name settings");
            }

            return new(handle, locale, style == "long" ? 0 : style == "short" ? 1 : 2);
        }
    }

    private static string Identifier(intl_icu.NativeIntl service, string kind, string code)
    {
        if (kind == "language")
            return intl_locale.nativeLocale(service, code);
        if (kind == "calendar")
        {
            foreach (string part in code.Split('-'))
            {
                if (part.Length < 3 || part.Length > 8)
                    throw intl_icu.Invalid("Invalid calendar");
                foreach (char c in part)
                    if (!char.IsAsciiLetterOrDigit(c))
                        throw intl_icu.Invalid("Invalid calendar");
            }

            return code switch
            {
                "gregory" => "gregorian",
                "ethioaa" => "ethiopic-amete-alem",
                _ => code
            };
        }

        bool digits = kind == "region" && code.Length == 3;
        int size = kind == "region" ? 2 : kind == "currency" ? 3 : 4;
        if (!digits && code.Length != size)
            throw intl_icu.Invalid("Invalid code");
        foreach (char c in code)
            if (digits ? c < '0' || c > '9' : !char.IsAsciiLetter(c))
                throw intl_icu.Invalid("Invalid code");
        return kind == "script" ? char.ToUpperInvariant(code[0]) + code[1..].ToLowerInvariant() : code.ToUpperInvariant();
    }

    private static string Field(NativeNames names, string code)
    {
        string[] fields = ["era", "year", "quarter", "month", "weekOfYear", "", "weekday", "", "", "day", "dayPeriod", "hour", "minute", "second", "", "timeZoneName"];
        int index = Array.IndexOf(fields, code);
        if (index < 0 || code.Length == 0)
            throw intl_icu.Invalid("Invalid date field");
        byte[] locale = IcuLocale.Utf8(names.Locale);
        int status = 0;
        nint pattern;
        unsafe
        {
            fixed (byte* p = locale)
                pattern = ((delegate* unmanaged[Cdecl]<byte*, int*, nint> )HostIcu.Symbol("udatpg_open"))(p, &status);
            if (status > 0 || pattern == 0)
            {
                if (pattern != 0)
                    ((delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("udatpg_close"))(pattern);
                throw intl_icu.Invalid("Date labels");
            }

            var close = (delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("udatpg_close");
            try
            {
                var read = (delegate* unmanaged[Cdecl]<nint, int, int, char*, int, int*, int> )HostIcu.Symbol("udatpg_getFieldDisplayName");
                status = 0;
                int size = read(pattern, index, names.Width, null, 0, &status);
                if (size < 0 || status > 0 && status != 15)
                    throw intl_icu.Invalid("Date field");
                char[] output = new char[checked(size + 1)];
                status = 0;
                fixed (char* p = output)
                    size = read(pattern, index, names.Width, p, output.Length, &status);
                if (status > 0 || size < 0 || size > output.Length)
                    throw intl_icu.Invalid("Date field");
                return new string (output, 0, size);
            }
            finally
            {
                close(pattern);
            }
        }
    }

    private unsafe static int Read(NativeNames names, string kind, byte* id, Span<char> output, int* status)
    {
        fixed (char* destination = output)
        {
            if (kind is "calendar" or "currency")
            {
                var read = (delegate* unmanaged[Cdecl]<nint, byte*, byte*, char*, int, int*, int>)HostIcu.Symbol("uldn_keyValueDisplayName");
                fixed (byte* key = IcuLocale.Utf8(kind))
                    return read(names.Handle, key, id, destination, output.Length, status);
            }

            string symbol = "uldn_" + (kind == "language" ? "locale" : kind) + "DisplayName";
            var name = (delegate* unmanaged[Cdecl]<nint, byte*, char*, int, int*, int>)HostIcu.Symbol(symbol);
            return name(names.Handle, id, destination, output.Length, status);
        }
    }

    public static string? nativeDisplay(NativeNames names, string kind, string fallback, string code)
    {
        try
        {
            ObjectDisposedException.ThrowIf(names.Handle == 0, names);
            if (kind == "dateTimeField")
                return Field(names, code);
            string key = Identifier(intl_icu.intl(), kind, code);
            byte[] id = IcuLocale.Utf8(key);
            int status = 0, size;
            unsafe
            {
                fixed (byte* p = id)
                    size = Read(names, kind, p, default, &status);
                if (status is 1 or 2 || size < 0)
                    return fallback == "none" ? null : kind is "language" or "calendar" ? code : key;
                if (status > 0 && status != 15)
                    throw intl_icu.Invalid("Display name");
                char[] result = new char[checked(size + 1)];
                status = 0;
                fixed (byte* p = id)
                    size = Read(names, kind, p, result, &status);
                if (status > 0 || size < 0 || size > result.Length)
                    throw intl_icu.Invalid("Display name");
                return new string (result, 0, size);
            }
        }
        finally
        {
            GC.KeepAlive(names);
        }
    }
}
