namespace tsonic.globals_csharp;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using static intl_parts;

public static class intl_lists
{
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, int*, nint> ulistfmt_resultAsValue = (delegate* unmanaged[Cdecl]<nint, int*, nint>)HostIcu.Symbol("ulistfmt_resultAsValue");
    public static NativeParts nativeList(intl_icu.NativeIntl service, string locale, string kind, string style, ReadOnlySpan<string> items)
    {
        byte[] id = IcuLocale.Utf8(locale);
        int status = 0;
        unsafe
        {
            var open = (delegate* unmanaged[Cdecl]<byte*, int, int, int*, nint> )HostIcu.Symbol("ulistfmt_openForType");
            var close = (delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("ulistfmt_close");
            var make = (delegate* unmanaged[Cdecl]<int*, nint> )HostIcu.Symbol("ulistfmt_openResult");
            var done = (delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("ulistfmt_closeResult");
            nint formatter;
            fixed (byte* p = id)
                formatter = open(p, kind == "conjunction" ? 0 : kind == "disjunction" ? 1 : 2, style == "long" ? 0 : style == "short" ? 1 : 2, &status);
            if (status > 0 || formatter == 0)
            {
                if (formatter != 0)
                    close(formatter);
                throw intl_icu.Invalid("Invalid list format");
            }

            nint result = 0;
            try
            {
                status = 0;
                result = make(&status);
                if (status > 0 || result == 0)
                    throw intl_icu.Invalid("Creating list result");
                Write(formatter, items, result);
                nint value = IcuFormatted.Value(result, ulistfmt_resultAsValue, "Formatted list");
                string text = IcuFormatted.Text(value);
                var parts = new List<Part>();
                foreach (var field in IcuFormatted.Fields(value))
                    if (field.Category == 3)
                    {
                        if (field.End > text.Length)
                            throw intl_icu.Invalid("Invalid formatted field");
                        parts.Add(new(field.Id == 1 ? "element" : "literal", text[field.Start..field.End], null, null));
                    }

                return new(parts);
            }
            finally
            {
                if (result != 0)
                    done(result);
                close(formatter);
            }
        }
    }

    private static void Write(nint formatter, ReadOnlySpan<string> items, nint result)
    {
        int status = 0;
        var pins = new GCHandle[items.Length];
        var addresses = new nint[items.Length];
        var sizes = new int[items.Length];
        try
        {
            for (int i = 0; i < items.Length; i++)
            {
                pins[i] = GCHandle.Alloc(items[i], GCHandleType.Pinned);
                addresses[i] = pins[i].AddrOfPinnedObject();
                sizes[i] = items[i].Length;
            }

            unsafe
            {
                var write = (delegate* unmanaged[Cdecl]<nint, nint*, int*, int, nint, int*, void> )HostIcu.Symbol("ulistfmt_formatStringsToResult");
                fixed (nint* p = addresses)
                fixed (int* lengths = sizes)
                    write(formatter, p, lengths, items.Length, result, &status);
            }
            if (status > 0)
                throw intl_icu.Invalid("Formatting list");
        }
        finally
        {
            foreach (var pin in pins)
                if (pin.IsAllocated)
                    pin.Free();
        }
    }
}
