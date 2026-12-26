namespace tsonic.globals_csharp;
using System;

public static class subscriptions_report
{
    public static void nativeReport(string text)
    {
        var loop = ProgramDispatch.Current;
        loop.OperationStarted();
        loop.Post(_ =>
        {
            loop.OperationCompleted();
            throw new Exception(text);
        }, null);
    }
}
