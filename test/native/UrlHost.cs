namespace tsonic.globals_csharp;
using System;
internal static class UrlHostProbe
{
    internal static void Main()
    {
        var icu = intl_icu.common();
        if (url_host.nativeDomainToAscii(icu, "faß.de") != "xn--fa-hia.de") throw new Exception("nontransitional conversion");
        if (url_host.nativeDomainToUnicode(icu, "xn--fa-hia.de") != "faß.de") throw new Exception("Unicode conversion");
        if (url_host.nativeDomainToAscii(icu, "a..é") != "a..xn--9ca") throw new Exception("empty labels");
        if (url_host.nativeDomainToAscii(icu, "a\u200db") is not null) throw new Exception("ContextJ");
    }
}
