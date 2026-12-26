using System;
using System.Globalization;

public static unsafe class intl_display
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
                ((delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("uldn_close"))(Handle);
                Handle = 0;
            }

            GC.SuppressFinalize(this);
        }
    }

    public static NativeNames nativeNames(intl_icu.NativeIntl service, string locale, string style, string languageDisplay)
    {
        byte[] name = IcuLocale.Utf8(locale);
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
            throw new ArgumentException("Display name settings");
        }

        return new(handle, locale, style == "long" ? 0 : style == "short" ? 1 : 2);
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
                    throw new ArgumentException("Invalid calendar");
                foreach (char c in part)
                    if (!char.IsAsciiLetterOrDigit(c))
                        throw new ArgumentException("Invalid calendar");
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
            throw new ArgumentException("Invalid code");
        foreach (char c in code)
            if (digits ? c < '0' || c > '9' : !char.IsAsciiLetter(c))
                throw new ArgumentException("Invalid code");
        return kind == "script" ? char.ToUpperInvariant(code[0]) + code[1..].ToLowerInvariant() : code.ToUpperInvariant();
    }

    private static string Field(NativeNames names, string code)
    {
        string[] fields = ["era", "year", "quarter", "month", "weekOfYear", "", "weekday", "", "", "day", "dayPeriod", "hour", "minute", "second", "", "timeZoneName"];
        int index = Array.IndexOf(fields, code);
        if (index < 0 || code.Length == 0)
            throw new ArgumentException("Invalid date field");
        byte[] locale = IcuLocale.Utf8(names.Locale);
        int status = 0;
        nint pattern;
        fixed (byte* p = locale)
            pattern = ((delegate* unmanaged[Cdecl]<byte*, int*, nint> )HostIcu.Symbol("udatpg_open"))(p, &status);
        if (status > 0 || pattern == 0)
        {
            if (pattern != 0)
                ((delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("udatpg_close"))(pattern);
            throw new ArgumentException("Date labels");
        }

        var close = (delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("udatpg_close");
        try
        {
            var read = (delegate* unmanaged[Cdecl]<nint, int, int, char*, int, int*, int> )HostIcu.Symbol("udatpg_getFieldDisplayName");
            status = 0;
            int size = read(pattern, index, names.Width, null, 0, &status);
            if (size < 0 || status > 0 && status != 15)
                throw new ArgumentException("Date field");
            char[] output = new char[checked(size + 1)];
            status = 0;
            fixed (char* p = output)
                size = read(pattern, index, names.Width, p, output.Length, &status);
            if (status > 0 || size < 0 || size > output.Length)
                throw new ArgumentException("Date field");
            return new string (output, 0, size);
        }
        finally
        {
            close(pattern);
        }
    }

    private static int Read(NativeNames names, string kind, byte* id, char* output, int capacity, int* status)
    {
        if (kind is "calendar" or "currency")
        {
            byte[] key = IcuLocale.Utf8(kind);
            fixed (byte* p = key)
                return ((delegate* unmanaged[Cdecl]<nint, byte*, byte*, char*, int, int*, int> )HostIcu.Symbol("uldn_keyValueDisplayName"))(names.Handle, p, id, output, capacity, status);
        }

        string symbol = "uldn_" + (kind == "language" ? "locale" : kind) + "DisplayName";
        return ((delegate* unmanaged[Cdecl]<nint, byte*, char*, int, int*, int> )HostIcu.Symbol(symbol))(names.Handle, id, output, capacity, status);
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
            fixed (byte* p = id)
                size = Read(names, kind, p, null, 0, &status);
            if (status is 1 or 2 || size < 0)
                return fallback == "none" ? null : kind is "language" or "calendar" ? code : key;
            if (status > 0 && status != 15)
                throw new ArgumentException("Display name");
            char[] result = new char[checked(size + 1)];
            status = 0;
            fixed (byte* p = id)
            fixed (char* output = result)
                size = Read(names, kind, p, output, result.Length, &status);
            if (status > 0 || size < 0 || size > result.Length)
                throw new ArgumentException("Display name");
            return new string (result, 0, size);
        }
        finally
        {
            GC.KeepAlive(names);
        }
    }
}
