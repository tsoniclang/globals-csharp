using System;
using System.Collections.Generic;

internal static unsafe class IcuFormatted
{
    internal readonly record struct Field(int Category, int Id, int Start, int End);
    internal static string Text(nint value)
    {
        int length = 0, status = 0;
        char* p = ((delegate* unmanaged[Cdecl]<nint, int*, int*, char*> )HostIcu.Symbol("ufmtval_getString"))(value, &length, &status);
        if (status > 0 || length < 0 || p == null && length != 0)
            throw new ArgumentException("Reading formatted text");
        return length == 0 ? "" : new string (p, 0, length);
    }

    internal static List<Field> Fields(nint value)
    {
        var open = (delegate* unmanaged[Cdecl]<int*, nint> )HostIcu.Symbol("ucfpos_open");
        var close = (delegate* unmanaged[Cdecl]<nint, void> )HostIcu.Symbol("ucfpos_close");
        var next = (delegate* unmanaged[Cdecl]<nint, nint, int*, byte> )HostIcu.Symbol("ufmtval_nextPosition");
        var category = (delegate* unmanaged[Cdecl]<nint, int*, int> )HostIcu.Symbol("ucfpos_getCategory");
        var field = (delegate* unmanaged[Cdecl]<nint, int*, int> )HostIcu.Symbol("ucfpos_getField");
        var indexes = (delegate* unmanaged[Cdecl]<nint, int*, int*, int*, void> )HostIcu.Symbol("ucfpos_getIndexes");
        int status = 0;
        nint cursor = open(&status);
        if (status > 0 || cursor == 0)
        {
            if (cursor != 0)
                close(cursor);
            throw new ArgumentException("Formatted field allocation");
        }

        try
        {
            var fields = new List<Field>();
            while (next(value, cursor, &status) != 0)
            {
                int cat = category(cursor, &status), id = field(cursor, &status), start = 0, end = 0;
                indexes(cursor, &start, &end, &status);
                if (status > 0 || start < 0 || end < start)
                    throw new ArgumentException("Reading formatted fields");
                fields.Add(new(cat, id, start, end));
            }

            if (status > 0)
                throw new ArgumentException("Reading formatted fields");
            return fields;
        }
        finally
        {
            close(cursor);
        }
    }
}
