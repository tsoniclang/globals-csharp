namespace tsonic.globals_csharp;
using System;

internal static class DateProbe
{
    internal static void Run()
    {
        if (@date.nativeToUTCString(0) != "Thu, 01 Jan 1970 00:00:00 GMT")
            throw new Exception("epoch");
        if (@date.nativeToUTCString(-1) != "Wed, 31 Dec 1969 23:59:59 GMT")
            throw new Exception("negative milliseconds");
        if (!@date.nativeToUTCString(8640000000000000).Contains("275760"))
            throw new Exception("upper date bound");
        if (!@date.nativeToUTCString(-8640000000000000).Contains("-271821"))
            throw new Exception("lower date bound");
    }
}
