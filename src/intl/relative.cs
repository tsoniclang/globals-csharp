namespace tsonic.globals_csharp;
using System;
using static intl_parts;

public static class intl_relative
{
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, int*, nint> ureldatefmt_resultAsValue = (delegate* unmanaged[Cdecl]<nint, int*, nint>)HostIcu.Symbol("ureldatefmt_resultAsValue");
    public sealed class NativeRelative : IDisposable
    {
        private readonly IcuCloser release;
        internal nint Handle;
        internal NativeRelative(IcuCloser close, nint handle)
        {
            release = close;
            Handle = handle;
        }

        ~NativeRelative()
        {
            Dispose();
        }

        public void Dispose()
        {
            release.Close(ref Handle);
            GC.SuppressFinalize(this);
        }
    }

    public static NativeRelative nativeRelative(intl_icu.NativeIntl service, string locale, string style)
    {
        byte[] id = IcuLocale.Utf8(locale);
        int status = 0;
        var release = new IcuCloser("ureldatefmt_close");
        nint handle;
        unsafe
        {
            fixed (byte* p = id)
                handle = ((delegate* unmanaged[Cdecl]<byte*, nint, int, int, int*, nint> )HostIcu.Symbol("ureldatefmt_open"))(p, 0, style == "long" ? 0 : style == "short" ? 1 : 2, 256, &status);
        }
        if (status > 0 || handle == 0)
        {
            release.Close(ref handle);
            throw intl_icu.Invalid("Relative time");
        }

        return new(release, handle);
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
            nint result = intl_numbers.OpenResult("ureldatefmt", out var closeResult);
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
                closeResult.Close(ref result);
            }
        }
        finally
        {
            GC.KeepAlive(handle);
        }
    }
}
