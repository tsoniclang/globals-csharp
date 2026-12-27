namespace tsonic.globals_csharp;
using System;
using System.Runtime.InteropServices;
using System.Text;

public static class intl_tags
{
    public static string nativeOverride(intl_icu.NativeIntl service, string locale, string key, string value)
    {
        if (value.Length == 0 || value.Contains('\0') || key.Contains('\0'))
            throw intl_icu.Invalid("Invalid locale option");
        unsafe
        {
            var open = (delegate* unmanaged[Cdecl]<nint> )HostIcu.Symbol("ulocbld_open");
            var close = (delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("ulocbld_close");
            var begin = (delegate* unmanaged[Cdecl]<nint, byte*, int, void> )HostIcu.Symbol("ulocbld_setLocale");
            var build = (delegate* unmanaged[Cdecl]<nint, byte*, int, int*, int> )HostIcu.Symbol("ulocbld_buildLocaleID");
            nint builder = open();
            if (builder == 0)
                throw intl_icu.Invalid("Locale option allocation");
            try
            {
                byte[] id = IcuLocale.Utf8(locale), k = IcuLocale.Utf8(key), v = IcuLocale.Utf8(value);
                fixed (byte* p = id)
                    begin(builder, p, id.Length - 1);
                fixed (byte* pk = k, pv = v)
                {
                    if (key is "Language" or "Script" or "Region")
                        ((delegate* unmanaged[Cdecl]<nint, byte*, int, void> )HostIcu.Symbol("ulocbld_set" + key))(builder, pv, v.Length - 1);
                    else
                        ((delegate* unmanaged[Cdecl]<nint, byte*, int, byte*, int, void> )HostIcu.Symbol("ulocbld_setUnicodeLocaleKeyword"))(builder, pk, k.Length - 1, pv, v.Length - 1);
                }

                int status = 0, n = build(builder, null, 0, &status);
                if (n < 0 || status > 0 && status != 15)
                    throw intl_icu.Invalid("Invalid locale option");
                byte[] result = new byte[checked(n + 1)];
                status = 0;
                fixed (byte* p = result)
                    n = build(builder, p, result.Length, &status);
                if (status > 0 || n < 0 || n > result.Length)
                    throw intl_icu.Invalid("Invalid locale option");
                return Encoding.UTF8.GetString(result.AsSpan(0, n));
            }
            finally
            {
                close(builder);
            }
        }
    }

    public static string nativeOptions(intl_icu.NativeIntl service, string locale, string? calendar, string? numbers, string? cycle)
    {
        string id = IcuLocale.ToId(locale);
        if (calendar is not null)
            id = nativeOverride(service, id, "ca", calendar);
        if (numbers is not null)
            id = nativeOverride(service, id, "nu", numbers);
        if (cycle is not null)
            id = nativeOverride(service, id, "hc", cycle);
        return id;
    }

    public static string nativeSystem(intl_icu.NativeIntl service, string locale)
    {
        byte[] id = IcuLocale.Utf8(locale);
        int status = 0;
        unsafe
        {
            var open = (delegate* unmanaged[Cdecl]<byte*, int*, nint> )HostIcu.Symbol("unumsys_open");
            var close = (delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("unumsys_close");
            var name = (delegate* unmanaged[Cdecl]<nint, nint> )HostIcu.Symbol("unumsys_getName");
            nint handle;
            fixed (byte* p = id)
                handle = open(p, &status);
            if (status > 0 || handle == 0)
            {
                if (handle != 0)
                    close(handle);
                throw intl_icu.Invalid("Numbering system allocation");
            }

            try
            {
                return Marshal.PtrToStringUTF8(name(handle)) ?? throw intl_icu.Invalid("Missing numbering system");
            }
            finally
            {
                close(handle);
            }
        }
    }
}
