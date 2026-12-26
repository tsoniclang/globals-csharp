namespace tsonic.globals_csharp;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public static class intl_values
{
    private static readonly string[] Units = ["acre", "bit", "byte", "celsius", "centimeter", "day", "degree", "fahrenheit", "fluid-ounce", "foot", "gallon", "gigabit", "gigabyte", "gram", "hectare", "hour", "inch", "kilobit", "kilobyte", "kilogram", "kilometer", "liter", "megabit", "megabyte", "meter", "microsecond", "mile", "mile-scandinavian", "milliliter", "millimeter", "millisecond", "minute", "month", "nanosecond", "ounce", "percent", "petabyte", "pound", "second", "stone", "terabit", "terabyte", "week", "yard", "year"];
    internal static bool IsUnit(string name) => Array.IndexOf(Units, name) >= 0;
    public static string[] nativeGetCanonicalLocales(intl_icu.NativeIntl service, ReadOnlySpan<string> locales)
    {
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string locale in locales)
        {
            string tag;
            try { tag = IcuLocale.ToTag(intl_locale.nativeLocale(service, locale)); }
            catch (ArgumentException error)
            {
                // The public locale list distinguishes malformed tags from invalid options.
                throw new ArgumentException("Invalid language tag", error);
            }
            if (seen.Add(tag))
                result.Add(tag);
        }

        return result.ToArray();
    }

    public static string nativeSelected(intl_icu.NativeIntl service, ReadOnlySpan<string> locales)
    {
        unsafe
        {
            var count = (delegate* unmanaged[Cdecl]<int> )HostIcu.Symbol("uloc_countAvailable");
            var available = (delegate* unmanaged[Cdecl]<int, nint> )HostIcu.Symbol("uloc_getAvailable");
            foreach (string tag in nativeGetCanonicalLocales(service, locales))
            {
                string id = IcuLocale.ToId(tag), language = IcuLocale.Text("uloc_getLanguage", id);
                if (language.Length == 0)
                    continue;
                byte[] requested = System.Text.Encoding.UTF8.GetBytes(language);
                for (int i = 0, n = count(); i < n; i++)
                {
                    nint name = available(i);
                    if (name == 0) throw intl_icu.Invalid("Missing ICU locale");
                    if (MemoryMarshal.CreateReadOnlySpanFromNullTerminated((byte*)name).SequenceEqual(requested))
                        return IcuLocale.ToTag(IcuLocale.Text("uloc_getBaseName", id));
                }
            }
        }

        unsafe
        {
            nint fallback = ((delegate* unmanaged[Cdecl]<nint> )HostIcu.Symbol("uloc_getDefault"))();
            return IcuLocale.ToTag(Marshal.PtrToStringUTF8(fallback) ?? throw intl_icu.Invalid("Missing default locale"));
        }
    }

    private unsafe static nint Enumeration(string key, int* status)
    {
        if (key == "calendar")
        {
            byte[] name = IcuLocale.Utf8("calendar"), root = IcuLocale.Utf8("und");
            fixed (byte* n = name, r = root)
                return ((delegate* unmanaged[Cdecl]<byte*, byte*, byte, int*, nint> )HostIcu.Symbol("ucal_getKeywordValuesForLocale"))(n, r, 0, status);
        }

        if (key == "collation")
        {
            byte[] name = IcuLocale.Utf8("collation");
            fixed (byte* n = name)
                return ((delegate* unmanaged[Cdecl]<byte*, int*, nint> )HostIcu.Symbol("ucol_getKeywordValues"))(n, status);
        }

        if (key == "currency")
            return ((delegate* unmanaged[Cdecl]<int, int*, nint> )HostIcu.Symbol("ucurr_openISOCurrencies"))(int.MaxValue, status);
        if (key == "numberingSystem")
            return ((delegate* unmanaged[Cdecl]<int*, nint> )HostIcu.Symbol("unumsys_openAvailableNames"))(status);
        if (key == "timeZone")
            return ((delegate* unmanaged[Cdecl]<int, nint, nint, int*, nint> )HostIcu.Symbol("ucal_openTimeZoneIDEnumeration"))(2, 0, 0, status);
        throw intl_icu.Invalid("Unknown supported values key");
    }

    private static string? Item(string key, string value)
    {
        if (key is "calendar" or "collation")
        {
            if (key == "collation" && value is "search" or "standard")
                return null;
            byte[] k = IcuLocale.Utf8(key), v = IcuLocale.Utf8(value);
            nint result;
            unsafe
            {
                fixed (byte* a = k, b = v)
                {
                    result = ((delegate* unmanaged[Cdecl]<byte*, byte*, nint> )HostIcu.Symbol("uloc_toUnicodeLocaleType"))(a, b);
                    return Marshal.PtrToStringUTF8(result);
                }
            }
        }

        if (key == "numberingSystem")
        {
            byte[] name = IcuLocale.Utf8(value);
            int status = 0;
            nint handle;
            unsafe
            {
                fixed (byte* p = name)
                    handle = ((delegate* unmanaged[Cdecl]<byte*, int*, nint> )HostIcu.Symbol("unumsys_openByName"))(p, &status);
            }
            if (status > 0 || handle == 0)
            {
                unsafe
                {
                    if (handle != 0)
                        ((delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("unumsys_close"))(handle);
                }
                throw intl_icu.Invalid("Numbering system");
            }

            try
            {
                unsafe
                {
                    if (((delegate* unmanaged[Cdecl]<nint, byte> )HostIcu.Symbol("unumsys_isAlgorithmic"))(handle) != 0)
                        return null;
                }
            }
            finally
            {
                unsafe { ((delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("unumsys_close"))(handle); }
            }
        }

        return value;
    }

    public static string[] nativeSupportedValuesOf(intl_icu.NativeIntl service, string key)
    {
        if (key == "unit")
            return (string[])Units.Clone();
        int status = 0;
        unsafe
        {
            nint enumeration = Enumeration(key, &status);
            if (status > 0 || enumeration == 0)
            {
                if (enumeration != 0)
                    ((delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("uenum_close"))(enumeration);
                throw intl_icu.Invalid("No ICU enumeration");
            }

            try
            {
                var result = new List<string>();
                var seen = new HashSet<string>(StringComparer.Ordinal);
                var next = (delegate* unmanaged[Cdecl]<nint, int*, int*, nint> )HostIcu.Symbol("uenum_next");
                while (true)
                {
                    status = 0;
                    int length = 0;
                    nint p = next(enumeration, &length, &status);
                    if (status > 0)
                        throw intl_icu.Invalid("ICU enumeration");
                    if (p == 0)
                        break;
                    string? item = Item(key, Marshal.PtrToStringUTF8(p, length) ?? "");
                    if (item is not null && seen.Add(item))
                        result.Add(item);
                }

                return result.ToArray();
            }
            finally
            {
                ((delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("uenum_close"))(enumeration);
            }
        }
    }
}
