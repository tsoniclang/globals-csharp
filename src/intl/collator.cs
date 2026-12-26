namespace tsonic.globals_csharp;
using System;
using System.Runtime.InteropServices;
using System.Text;

public static class intl_collator
{
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, char*, int, char*, int, int> ucol_strcoll = (delegate* unmanaged[Cdecl]<nint, char*, int, char*, int, int> )HostIcu.Symbol("ucol_strcoll");

    public sealed class NativeCollator : IDisposable
    {
        internal nint Handle;
        internal readonly intl_icu.NativeIntl Service;
        internal NativeCollator(intl_icu.NativeIntl service, nint handle)
        {
            Service = service;
            Handle = handle;
        }

        ~NativeCollator()
        {
            Dispose();
        }

        public void Dispose()
        {
            if (Handle != 0)
            {
                unsafe { ((delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("ucol_close"))(Handle); }
                Handle = 0;
            }

            GC.SuppressFinalize(this);
        }

        internal int Attribute(int name)
        {
            try
            {
                ObjectDisposedException.ThrowIf(Handle == 0, this);
                int status = 0;
                unsafe
                {
                    int value = ((delegate* unmanaged[Cdecl]<nint, int, int*, int> )HostIcu.Symbol("ucol_getAttribute"))(Handle, name, &status);
                    if (status > 0)
                        throw intl_icu.Invalid("Reading a collation setting");
                    return value;
                }
            }
            finally
            {
                GC.KeepAlive(this);
            }
        }
    }

    public static NativeCollator nativeCollator(intl_icu.NativeIntl service, string locale, string usage, string? collation)
    {
        string id = IcuLocale.ToId(locale);
        if (collation is not null)
            id = intl_tags.nativeOverride(service, id, "co", collation);
        if (usage == "search")
            id = intl_tags.nativeOverride(service, id, "co", "search");
        byte[] name = IcuLocale.Utf8(id);
        int status = 0;
        nint result;
        unsafe
        {
            fixed (byte* p = name)
                result = ((delegate* unmanaged[Cdecl]<byte*, int*, nint> )HostIcu.Symbol("ucol_open"))(p, &status);
        }
        if (status > 0 || result == 0)
        {
            unsafe
            {
                if (result != 0)
                    ((delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("ucol_close"))(result);
            }
            throw intl_icu.Invalid("Invalid collation");
        }

        return new(service, result);
    }

    public static void nativeAttributes(NativeCollator handle, string sensitivity, bool? numeric, bool? punctuation, string? first)
    {
        try
        {
            ObjectDisposedException.ThrowIf(handle.Handle == 0, handle);
            unsafe
            {
                var set = (delegate* unmanaged[Cdecl]<nint, int, int, int*, void> )HostIcu.Symbol("ucol_setAttribute");
                int status = 0;
                set(handle.Handle, 5, sensitivity == "variant" ? 2 : sensitivity == "accent" ? 1 : 0, &status);
                set(handle.Handle, 3, sensitivity == "case" ? 17 : 16, &status);
                set(handle.Handle, 4, 17, &status);
                if (numeric.HasValue)
                    set(handle.Handle, 7, numeric.Value ? 17 : 16, &status);
                if (punctuation.HasValue)
                    set(handle.Handle, 1, punctuation.Value ? 20 : 21, &status);
                if (first is not null)
                    set(handle.Handle, 2, first == "upper" ? 25 : first == "lower" ? 24 : 16, &status);
                if (status > 0)
                    throw intl_icu.Invalid("Invalid collation settings");
            }
        }
        finally
        {
            GC.KeepAlive(handle);
        }
    }

    public static bool nativeNumeric(NativeCollator handle) => handle.Attribute(7) == 17;
    public static bool nativePunctuation(NativeCollator handle) => handle.Attribute(1) == 20;
    public static string nativeFirst(NativeCollator handle) => handle.Attribute(2) switch
    {
        25 => "upper",
        24 => "lower",
        _ => "false"
    };
    public static string nativeCollation(NativeCollator handle)
    {
        try
        {
            ObjectDisposedException.ThrowIf(handle.Handle == 0, handle);
            int status = 0;
            unsafe
            {
                nint p = ((delegate* unmanaged[Cdecl]<nint, int, int*, nint> )HostIcu.Symbol("ucol_getLocaleByType"))(handle.Handle, 1, &status);
                if (status > 0)
                    throw intl_icu.Invalid("Collation locale");
                string? locale = Marshal.PtrToStringUTF8(p);
                string? key = locale is null ? null : intl_locale.nativeKeyword(handle.Service, locale, "co");
                return key is null or "search" or "standard" ? "default" : key;
            }
        }
        finally
        {
            GC.KeepAlive(handle);
        }
    }

    public static int nativeCompare(NativeCollator handle, string a, string b)
    {
        try
        {
            ObjectDisposedException.ThrowIf(handle.Handle == 0, handle);
            int result;
            unsafe
            {
                fixed (char* pa = a, pb = b)
                    result = ucol_strcoll(handle.Handle, pa, a.Length, pb, b.Length);
            }
            return result;
        }
        finally
        {
            GC.KeepAlive(handle);
        }
    }
}
