namespace tsonic.globals_csharp;
using System;
using System.Runtime.InteropServices;

public static class intl_plurals
{
    public sealed class NativePlural : IDisposable
    {
        private readonly IcuCloser release;
        internal nint Rules;
        internal readonly intl_numbers.NativeNumber Numbers;
        internal NativePlural(IcuCloser close, nint rules, intl_numbers.NativeNumber numbers)
        {
            release = close;
            Rules = rules;
            Numbers = numbers;
        }

        ~NativePlural()
        {
            release.Close(ref Rules);
        }

        public void Dispose()
        {
            release.Close(ref Rules);
            Numbers.Dispose();
            GC.SuppressFinalize(this);
        }
    }

    public static NativePlural nativePlural(intl_icu.NativeIntl service, string locale, string type, string skeleton)
    {
        byte[] id = IcuLocale.Utf8(locale);
        int status = 0;
        var release = new IcuCloser("uplrules_close");
        nint rules;
        unsafe
        {
            fixed (byte* p = id)
                rules = ((delegate* unmanaged[Cdecl]<byte*, int, int*, nint> )HostIcu.Symbol("uplrules_openForType"))(p, type == "ordinal" ? 1 : 0, &status);
        }
        if (status > 0 || rules == 0)
        {
            release.Close(ref rules);
            throw intl_icu.Invalid("Invalid plural settings");
        }

        try
        {
            return new(release, rules, intl_numbers.nativeNumber(service, locale, skeleton));
        }
        catch
        {
            release.Close(ref rules);
            throw;
        }
    }

    private static string Select(NativePlural handle, nint result, string operation)
    {
        ObjectDisposedException.ThrowIf(handle.Rules == 0, handle);
        unsafe
        {
            var read = (delegate* unmanaged[Cdecl]<nint, nint, char*, int, int*, int> )HostIcu.Symbol(operation);
            int status = 0, n = read(handle.Rules, result, null, 0, &status);
            if (n < 0 || status > 0 && status != 15)
                throw intl_icu.Invalid("Plural category");
            char[] output = new char[checked(n + 1)];
            status = 0;
            fixed (char* p = output)
                n = read(handle.Rules, result, p, output.Length, &status);
            if (status > 0 || n < 0 || n > output.Length)
                throw intl_icu.Invalid("Plural category");
            return new string (output, 0, n);
        }
    }

    public static string nativeSelect(NativePlural handle, double value)
    {
        try
        {
            return Select(handle, intl_numbers.Format(handle.Numbers, value), "uplrules_selectFormatted");
        }
        finally
        {
            GC.KeepAlive(handle);
        }
    }

    public static string nativeSelectRange(NativePlural handle, double start, double end)
    {
        try
        {
            return Select(handle, intl_numbers.Range(handle.Numbers, start, end), "uplrules_selectForRange");
        }
        finally
        {
            GC.KeepAlive(handle);
        }
    }

    public static string nativePluralLocale(intl_icu.NativeIntl service, string locale)
    {
        unsafe
        {
            var open = (delegate* unmanaged[Cdecl]<byte*, byte*, int*, nint> )HostIcu.Symbol("ures_openDirect");
            var child = (delegate* unmanaged[Cdecl]<nint, byte*, nint, int*, nint> )HostIcu.Symbol("ures_getByKey");
            var close = (delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("ures_close");
            byte[] bundle = IcuLocale.Utf8("plurals"), key = IcuLocale.Utf8("locales");
            int status = 0;
            nint root;
            fixed (byte* p = bundle)
                root = open(null, p, &status);
            if (status > 0 || root == 0)
            {
                if (root != 0)
                    close(root);
                throw intl_icu.Invalid("Plural rules resource");
            }

            try
            {
                nint locales;
                fixed (byte* p = key)
                    locales = child(root, p, 0, &status);
                if (status > 0 || locales == 0)
                {
                    if (locales != 0)
                        close(locales);
                    throw intl_icu.Invalid("Plural locales");
                }

                try
                {
                    return Resolve(locales, locale);
                }
                finally
                {
                    close(locales);
                }
            }
            finally
            {
                close(root);
            }
        }
    }

    private static string Resolve(nint locales, string locale)
    {
        int status;
        unsafe
        {
            var child = (delegate* unmanaged[Cdecl]<nint, byte*, nint, int*, nint> )HostIcu.Symbol("ures_getByKey");
            var close = (delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("ures_close");
            string id = IcuLocale.ToId(locale);
            while (id.Length != 0)
            {
                byte[] text = IcuLocale.Utf8(id);
                nint found;
                status = 0;
                fixed (byte* p = text)
                    found = child(locales, p, 0, &status);
                if (found != 0)
                {
                    close(found);
                    return IcuLocale.ToTag(id);
                }

                if (status != 2 && status > 0)
                    throw intl_icu.Invalid("Plural locale");
                id = IcuLocale.Text("uloc_getParent", id);
            }
        }

        return locale;
    }
}
