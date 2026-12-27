namespace tsonic.globals_csharp;
using System;
using System.Collections.Generic;
using static intl_parts;

public static class intl_numbers
{
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, int*, nint> unumf_resultAsValue = (delegate* unmanaged[Cdecl]<nint, int*, nint>)HostIcu.Symbol("unumf_resultAsValue");
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, int*, nint> unumrf_resultAsValue = (delegate* unmanaged[Cdecl]<nint, int*, nint>)HostIcu.Symbol("unumrf_resultAsValue");
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, double, nint, int*, void> unumf_formatDouble = (delegate* unmanaged[Cdecl]<nint, double, nint, int*, void> )HostIcu.Symbol("unumf_formatDouble");
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, double, double, nint, int*, void> unumrf_formatDoubleRange = (delegate* unmanaged[Cdecl]<nint, double, double, nint, int*, void> )HostIcu.Symbol("unumrf_formatDoubleRange");
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, byte*, int, nint, int*, void> unumf_formatDecimal = (delegate* unmanaged[Cdecl]<nint, byte*, int, nint, int*, void> )HostIcu.Symbol("unumf_formatDecimal");

    public sealed class NativeNumber : IDisposable
    {
        private readonly IcuCloser closeSingle = new("unumf_close");
        private readonly IcuCloser closePair = new("unumrf_close");
        private readonly IcuCloser closeNumberResult, closeRangeResult;
        internal nint Single, Pair, NumberResult, RangeResult;
        internal NativeNumber(string locale, string skeleton)
        {
            byte[] id = IcuLocale.Utf8(locale);
            int status = 0;
            try
            {
                unsafe
                {
                    fixed (char* pattern = skeleton)
                    fixed (byte* name = id)
                    {
                        Single = ((delegate* unmanaged[Cdecl]<char*, int, byte*, int*, nint> )HostIcu.Symbol("unumf_openForSkeletonAndLocale"))(pattern, skeleton.Length, name, &status);
                        if (status > 0 || Single == 0)
                            throw intl_icu.Invalid("Invalid number format " + skeleton);
                        status = 0;
                        Pair = ((delegate* unmanaged[Cdecl]<char*, int, int, int, byte*, nint, int*, nint> )HostIcu.Symbol("unumrf_openForSkeletonWithCollapseAndIdentityFallback"))(pattern, skeleton.Length, 0, 2, name, 0, &status);
                        if (status > 0 || Pair == 0)
                            throw intl_icu.Invalid("Invalid number format " + skeleton);
                    }
                }

                NumberResult = OpenResult("unumf", out closeNumberResult);
                RangeResult = OpenResult("unumrf", out closeRangeResult);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        ~NativeNumber()
        {
            Dispose();
        }

        public void Dispose()
        {
            closeNumberResult.Close(ref NumberResult);
            closeRangeResult.Close(ref RangeResult);
            closeSingle.Close(ref Single);
            closePair.Close(ref Pair);
            GC.SuppressFinalize(this);
        }
    }

    internal static nint OpenResult(string prefix, out IcuCloser close)
    {
        close = new(prefix + "_closeResult");
        int status = 0;
        unsafe
        {
            nint result = ((delegate* unmanaged[Cdecl]<int*, nint> )HostIcu.Symbol(prefix + "_openResult"))(&status);
            if (status > 0 || result == 0)
            {
                close.Close(ref result);
                throw intl_icu.Invalid("Formatted result allocation");
            }

            return result;
        }
    }

    internal static nint Format(NativeNumber h, double number)
    {
        ObjectDisposedException.ThrowIf(h.Single == 0, h);
        int status = 0;
        unsafe { unumf_formatDouble(h.Single, number, h.NumberResult, &status); }
        if (status > 0)
            throw intl_icu.Invalid("Formatting number");
        return h.NumberResult;
    }

    internal static nint Range(NativeNumber h, double start, double end)
    {
        ObjectDisposedException.ThrowIf(h.Pair == 0, h);
        if (double.IsNaN(start) || double.IsNaN(end))
            throw intl_icu.Invalid("NaN range endpoint");
        int status = 0;
        unsafe { unumrf_formatDoubleRange(h.Pair, start, end, h.RangeResult, &status); }
        if (status > 0)
            throw intl_icu.Invalid("Formatting range");
        return h.RangeResult;
    }

    public static NativeNumber nativeNumber(intl_icu.NativeIntl service, string locale, string spec) => new(locale, spec);
    public static int nativeCurrencyDigits(intl_icu.NativeIntl service, string code)
    {
        int status = 0;
        unsafe
        {
            fixed (char* name = (code + "\0"))
            {
                int n = ((delegate* unmanaged[Cdecl]<char*, int*, int> )HostIcu.Symbol("ucurr_getDefaultFractionDigits"))(name, &status);
                if (status > 0)
                    throw intl_icu.Invalid("Currency precision");
                return n;
            }
        }
    }

    public static void nativeUnitName(string unit)
    {
        string[] parts = unit.Split("-per-", StringSplitOptions.None);
        if (parts.Length > 2)
            throw intl_icu.Invalid("Invalid unit");
        foreach (string part in parts)
            if (!intl_values.IsUnit(part))
                throw intl_icu.Invalid("Invalid unit");
    }

    internal static NativeParts Parts(nint value, bool range, double start, double end, string? unit)
    {
        string text = IcuFormatted.Text(value);
        var positions = IcuFormatted.Fields(value);
        var output = new List<Part>();
        int at = 0;
        while (at < text.Length)
        {
            int stop = text.Length, owner = -1, width = stop + 1, side = -1;
            foreach (var pos in positions)
            {
                if (pos.Category is not (2 or 4098))
                    continue;
                if (pos.End > text.Length)
                    throw intl_icu.Invalid("Invalid formatted field");
                if (pos.Start > at)
                    stop = Math.Min(stop, pos.Start);
                else if (pos.End > at)
                {
                    stop = Math.Min(stop, pos.End);
                    if (pos.Category == 4098)
                        side = pos.Id;
                    else if (pos.End - pos.Start < width)
                    {
                        owner = pos.Id;
                        width = pos.End - pos.Start;
                    }
                }
            }

            double number = side == 1 ? end : start;
            string? source = range ? side == 0 ? "startRange" : side == 1 ? "endRange" : "shared" : null;
            string? label = owner >= 0 && unit is { Length: > 0 } ? unit : null;
            output.Add(new Part(Kind(owner, unit is not null, number), text[at..stop], label, source));
            at = stop;
        }

        return new(output);
    }

    private static string Kind(int id, bool unit, double value)
    {
        if (id < 0)
            return "literal";
        if (id == 0 && !double.IsFinite(value))
            return double.IsNaN(value) ? "nan" : "infinity";
        if (id == 10)
            return double.IsNegative(value) ? "minusSign" : "plusSign";
        if (id == 8 && unit)
            return "unit";
        string[] kinds = ["integer", "fraction", "decimal", "exponentSeparator", "exponentMinusSign", "exponentInteger", "group", "currency", "percentSign", "permilleSign", "", "unit", "compact", "approximatelySign"];
        if (id >= kinds.Length)
            throw intl_icu.Invalid("Unknown formatted number field");
        return kinds[id];
    }

    public static string nativeFormatNumber(NativeNumber h, double value)
    {
        try
        {
            unsafe { return IcuFormatted.Text(IcuFormatted.Value(Format(h, value), unumf_resultAsValue)); }
        }
        finally
        {
            GC.KeepAlive(h);
        }
    }

    public static string nativeFormatRange(NativeNumber h, double start, double end)
    {
        try
        {
            unsafe { return IcuFormatted.Text(IcuFormatted.Value(Range(h, start, end), unumrf_resultAsValue)); }
        }
        finally
        {
            GC.KeepAlive(h);
        }
    }

    public static NativeParts nativeRender(NativeNumber h, double value, bool unit)
    {
        try
        {
            unsafe { return Parts(IcuFormatted.Value(Format(h, value), unumf_resultAsValue), false, value, value, unit ? "" : null); }
        }
        finally
        {
            GC.KeepAlive(h);
        }
    }

    public static NativeParts nativeRange(NativeNumber h, double start, double end, bool unit)
    {
        try
        {
            unsafe { return Parts(IcuFormatted.Value(Range(h, start, end), unumrf_resultAsValue), true, start, end, unit ? "" : null); }
        }
        finally
        {
            GC.KeepAlive(h);
        }
    }

    public static NativeParts nativeDecimal(intl_icu.NativeIntl service, string locale, string spec, string value)
    {
        using var h = new NativeNumber(locale, spec);
        byte[] text = IcuLocale.Utf8(value);
        int status = 0;
        unsafe
        {
            fixed (byte* p = text)
                unumf_formatDecimal(h.Single, p, text.Length - 1, h.NumberResult, &status);
        }
        if (status > 0)
            throw intl_icu.Invalid("Formatting decimal");
        double sign = value.StartsWith('-') ? -1 : 1;
        unsafe { return Parts(IcuFormatted.Value(h.NumberResult, unumf_resultAsValue), false, sign, sign, null); }
    }
}
