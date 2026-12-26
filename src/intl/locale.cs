namespace tsonic.globals_csharp;
using System;
using System.Text;

internal static class IcuLocale
{
    internal static byte[] Utf8(string text)
    {
        if (text.Contains('\0'))
            throw intl_icu.Invalid("Invalid language tag");
        return Encoding.UTF8.GetBytes(text + "\0");
    }

    internal static string Text(string symbol, string value)
    {
        byte[] source = Utf8(value);
        unsafe
        {
            var call = (delegate* unmanaged[Cdecl]<byte*, byte*, int, int*, int> )HostIcu.Symbol(symbol);
            fixed (byte* src = source)
            {
                int status = 0;
                int n = call(src, null, 0, &status);
                if (n < 0 || status > 0 && status != 15)
                    throw intl_icu.Invalid("Invalid locale field");
                byte[] output = new byte[checked(n + 1)];
                status = 0;
                fixed (byte* dst = output)
                    n = call(src, dst, output.Length, &status);
                if (status > 0 || n < 0 || n > output.Length)
                    throw intl_icu.Invalid("Invalid locale field");
                return Encoding.UTF8.GetString(output.AsSpan(0, n));
            }
        }
    }

    internal static string ToTag(string value)
    {
        byte[] src = Utf8(value);
        unsafe
        {
            var call = (delegate* unmanaged[Cdecl]<byte*, byte*, int, byte, int*, int> )HostIcu.Symbol("uloc_toLanguageTag");
            fixed (byte* p = src)
            {
                int error = 0, n = call(p, null, 0, 1, &error);
                if (n < 0 || error > 0 && error != 15)
                    throw intl_icu.Invalid("Invalid language tag");
                byte[] output = new byte[checked(n + 1)];
                error = 0;
                fixed (byte* dst = output)
                    n = call(p, dst, output.Length, 1, &error);
                if (error > 0 || n < 0 || n > output.Length)
                    throw intl_icu.Invalid("Invalid language tag");
                return Encoding.UTF8.GetString(output.AsSpan(0, n));
            }
        }
    }

    internal static string ToId(string value)
    {
        byte[] src = Utf8(value);
        unsafe
        {
            var call = (delegate* unmanaged[Cdecl]<byte*, byte*, int, int*, int*, int> )HostIcu.Symbol("uloc_forLanguageTag");
            fixed (byte* p = src)
            {
                int parsed = 0, error = 0, n = call(p, null, 0, &parsed, &error);
                if (parsed != src.Length - 1 || parsed == 0 || n < 0 || error > 0 && error != 15)
                    throw intl_icu.Invalid("Invalid language tag");
                byte[] output = new byte[checked(n + 1)];
                error = 0;
                fixed (byte* dst = output)
                    n = call(p, dst, output.Length, &parsed, &error);
                if (error > 0 || n < 0 || n > output.Length || parsed != src.Length - 1)
                    throw intl_icu.Invalid("Invalid language tag");
                return Text("uloc_canonicalize", Encoding.UTF8.GetString(output.AsSpan(0, n)));
            }
        }
    }
}

public static class intl_locale
{
    public static string nativeLocale(intl_icu.NativeIntl service, string tag)
    {
        int n = tag.IndexOf('-');
        n = n < 0 ? tag.Length : n;
        if (n < 2 || n == 4 || n > 8)
            throw intl_icu.Invalid("Invalid language tag");
        return IcuLocale.ToId(IcuLocale.ToTag(IcuLocale.ToId(tag)));
    }

    public static string nativeLocaleTag(intl_icu.NativeIntl service, string locale) => IcuLocale.ToTag(locale);
    public static string nativeBase(intl_icu.NativeIntl service, string locale) => IcuLocale.ToTag(IcuLocale.Text("uloc_getBaseName", locale));
    public static string nativeLanguage(intl_icu.NativeIntl service, string locale)
    {
        string value = IcuLocale.Text("uloc_getLanguage", locale);
        return value.Length == 0 ? "und" : value;
    }

    public static string? nativeScript(intl_icu.NativeIntl service, string locale)
    {
        string value = IcuLocale.Text("uloc_getScript", locale);
        return value.Length == 0 ? null : value;
    }

    public static string? nativeRegion(intl_icu.NativeIntl service, string locale)
    {
        string value = IcuLocale.Text("uloc_getCountry", locale);
        return value.Length == 0 ? null : value;
    }

    public static string nativeLikely(intl_icu.NativeIntl service, string locale, bool add) => IcuLocale.ToTag(IcuLocale.Text(add ? "uloc_addLikelySubtags" : "uloc_minimizeSubtags", locale));
    public static string? nativeKeyword(intl_icu.NativeIntl service, string locale, string key)
    {
        byte[] id = IcuLocale.Utf8(locale), k = IcuLocale.Utf8(key);
        int status = 0;
        unsafe
        {
            var open = (delegate* unmanaged[Cdecl]<byte*, int, int*, nint> )HostIcu.Symbol("ulocale_openForLocaleID");
            var close = (delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("ulocale_close");
            var get = (delegate* unmanaged[Cdecl]<nint, byte*, int, byte*, int, int*, int> )HostIcu.Symbol("ulocale_getUnicodeKeywordValue");
            nint handle;
            fixed (byte* p = id)
                handle = open(p, id.Length - 1, &status);
            if (status > 0 || handle == 0)
            {
                if (handle != 0)
                    close(handle);
                throw intl_icu.Invalid("Invalid locale ID");
            }

            try
            {
                fixed (byte* p = k)
                {
                    status = 0;
                    int n = get(handle, p, k.Length - 1, null, 0, &status);
                    if (n == 0 && status <= 1)
                        return null;
                    if (n < 0 || status > 0 && status != 15)
                        throw intl_icu.Invalid("Invalid locale field");
                    byte[] data = new byte[checked(n + 1)];
                    status = 0;
                    fixed (byte* dst = data)
                        n = get(handle, p, k.Length - 1, dst, data.Length, &status);
                    if (status > 0 || n < 0 || n > data.Length)
                        throw intl_icu.Invalid("Invalid locale field");
                    return Encoding.UTF8.GetString(data.AsSpan(0, n));
                }
            }
            finally
            {
                close(handle);
            }
        }
    }
}
