namespace tsonic.globals_csharp;
using System;
using System.Collections.Generic;

internal static class IcuFormatted
{
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, int*, int*, char*> ufmtval_getString = (delegate* unmanaged[Cdecl]<nint, int*, int*, char*> )HostIcu.Symbol("ufmtval_getString");
    private unsafe static readonly delegate* unmanaged[Cdecl]<int*, nint> ucfpos_open = (delegate* unmanaged[Cdecl]<int*, nint> )HostIcu.Symbol("ucfpos_open");
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, void> ucfpos_close = (delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("ucfpos_close");
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, nint, int*, byte> ufmtval_nextPosition = (delegate* unmanaged[Cdecl]<nint, nint, int*, byte> )HostIcu.Symbol("ufmtval_nextPosition");
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, int*, int> ucfpos_getCategory = (delegate* unmanaged[Cdecl]<nint, int*, int> )HostIcu.Symbol("ucfpos_getCategory");
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, int*, int> ucfpos_getField = (delegate* unmanaged[Cdecl]<nint, int*, int> )HostIcu.Symbol("ucfpos_getField");
    private unsafe static readonly delegate* unmanaged[Cdecl]<nint, int*, int*, int*, void> ucfpos_getIndexes = (delegate* unmanaged[Cdecl]<nint, int*, int*, int*, void> )HostIcu.Symbol("ucfpos_getIndexes");

    internal readonly record struct Field(int Category, int Id, int Start, int End);
    internal unsafe static nint Value(nint result, delegate* unmanaged[Cdecl]<nint, int*, nint> extract, string error = "Missing formatted result")
    {
        int status = 0;
        nint value = extract(result, &status);
        if (status > 0 || value == 0)
            throw intl_icu.Invalid(error);
        return value;
    }

    internal static string Text(nint value)
    {
        int length = 0, status = 0;
        unsafe
        {
            char* p = ufmtval_getString(value, &length, &status);
            if (status > 0 || length < 0 || p == null && length != 0)
                throw intl_icu.Invalid("Reading formatted text");
            return length == 0 ? "" : new string (p, 0, length);
        }
    }

    internal static List<Field> Fields(nint value)
    {
        unsafe
        {
            var open = ucfpos_open;
            var close = ucfpos_close;
            var next = ufmtval_nextPosition;
            var category = ucfpos_getCategory;
            var field = ucfpos_getField;
            var indexes = ucfpos_getIndexes;
            int status = 0;
            nint cursor = open(&status);
            if (status > 0 || cursor == 0)
            {
                if (cursor != 0)
                    close(cursor);
                throw intl_icu.Invalid("Formatted field allocation");
            }

            try
            {
                var fields = new List<Field>();
                while (next(value, cursor, &status) != 0)
                {
                    int cat = category(cursor, &status), id = field(cursor, &status), start = 0, end = 0;
                    indexes(cursor, &start, &end, &status);
                    if (status > 0 || start < 0 || end < start)
                        throw intl_icu.Invalid("Reading formatted fields");
                    fields.Add(new(cat, id, start, end));
                }

                if (status > 0)
                    throw intl_icu.Invalid("Reading formatted fields");
                return fields;
            }
            finally
            {
                close(cursor);
            }
        }
    }
}
