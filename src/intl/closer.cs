namespace tsonic.globals_csharp;

// Resolve before acquisition. HostIcu keeps the library loaded for the
// lifetime of the process, including the lifetime of any finalizer.
internal readonly struct IcuCloser(string symbol)
{
    private readonly nint address = HostIcu.Symbol(symbol);

    internal void Close(ref nint handle)
    {
        if (handle == 0) return;
        unsafe { ((delegate* unmanaged[Cdecl]<nint, void>)address)(handle); }
        handle = 0;
    }
}
