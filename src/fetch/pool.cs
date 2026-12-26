namespace tsonic.globals_csharp;
using System;

public static class fetch_pool
{
    [ThreadStatic] private static network_pool.NativePool? idle;
    public static network_pool.NativePool fetchPool() => idle ??= new network_pool.NativePool(8, 64, 4_000_000_000, true, true);
}
