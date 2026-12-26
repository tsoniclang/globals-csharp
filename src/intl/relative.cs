namespace tsonic.globals_csharp;
using System;
using static intl_parts;

public static class intl_relative
{
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, int*, nint> ureldatefmt_resultAsValue = (delegate* unmanaged[Cdecl]<nint, int*, nint>)HostIcu.Symbol("ureldatefmt_resultAsValue");
    public sealed class NativeRelative : IDisposable
    {
        internal nint Handle;
        internal NativeRelative(nint handle)
        {
            Handle = handle;
        }

        ~NativeRelative()
        {
            Dispose();
        }

        public void Dispose()
        {
            intl_numbers.Close(ref Handle, "ureldatefmt_close");
            GC.SuppressFinalize(this);
        }
    }

    public static NativeRelative nativeRelative(intl_icu.NativeIntl service, string locale, string style)
    {
        byte[] id = IcuLocale.Utf8(locale);
        int status = 0;
        nint handle;
        unsafe
        {
            fixed (byte* p = id)
                handle = ((delegate* unmanaged[Cdecl]<byte*, nint, int, int, int*, nint> )HostIcu.Symbol("ureldatefmt_open"))(p, 0, style == "long" ? 0 : style == "short" ? 1 : 2, 256, &status);
        }
        if (status > 0 || handle == 0)
        {
            intl_numbers.Close(ref handle, "ureldatefmt_close");
            throw intl_icu.Invalid("Relative time");
        }

        return new(handle);
    }

    public static NativeParts nativeRender(NativeRelative handle, string numeric, double value, string unit)
    {
        try
        {
            ObjectDisposedException.ThrowIf(handle.Handle == 0, handle);
            if (!double.IsFinite(value))
                throw intl_icu.Invalid("Non-finite relative time");
            int id = unit switch
            {
                "year" => 0,
                "quarter" => 1,
                "month" => 2,
                "week" => 3,
                "day" => 4,
                "hour" => 5,
                "minute" => 6,
                "second" => 7,
                _ => -1
            };
            if (id < 0)
                throw intl_icu.Invalid("Invalid relative time unit");
            nint result = intl_numbers.OpenResult("ureldatefmt");
            try
            {
                int status = 0;
                string name = numeric == "always" ? "ureldatefmt_formatNumericToResult" : "ureldatefmt_formatToResult";
                unsafe { ((delegate* unmanaged[Cdecl]<nint, double, int, nint, int*, void> )HostIcu.Symbol(name))(handle.Handle, value, id, result, &status); }
                if (status > 0)
                    throw intl_icu.Invalid("Relative time");
                unsafe { return intl_numbers.Parts(IcuFormatted.Value(result, ureldatefmt_resultAsValue), false, value, value, unit); }
            }
            finally
            {
                intl_numbers.Close(ref result, "ureldatefmt_closeResult");
            }
        }
        finally
        {
            GC.KeepAlive(handle);
        }
    }
}
