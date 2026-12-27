namespace tsonic.globals_csharp;
using System;

public static class subscriptions_report
{
    public static void nativeReport(string text)
    {
        ProgramDispatch.Current.Post(static state => throw new Exception((string)state!), text);
    }
}
