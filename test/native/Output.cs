namespace tsonic.globals_csharp;
using System;
using System.IO;

internal static class Output
{
    static void Main()
    {
        var stdout = Console.Out;
        var stderr = Console.Error;
        using var output = new StringWriter();
        using var error = new StringWriter();
        try
        {
            Console.SetOut(output);
            Console.SetError(error);
            console.nativeGroup("g");
            console.nativeCount();
            console.nativeCountReset();
            console.nativeCount();
            console.nativeWarn("a\nb");
            console.nativeGroupEnd();
            console.nativeDir("a'b");
            if (output.ToString() != "g\n  default: 1\n  default: 1\n\"a'b\"\n" ||
                error.ToString() != "  a\n  b\n") throw new Exception("console output");
            error.GetStringBuilder().Clear();
            console.nativeTrace("end here");
            console.nativeTraceEmpty();
            if (!error.ToString().StartsWith("Trace: end here\n    at ", StringComparison.Ordinal) ||
                !error.ToString().Contains("\nTrace\n    at ", StringComparison.Ordinal)) throw new Exception("trace");
        }
        finally { Console.SetOut(stdout); Console.SetError(stderr); }
        if (text_base64.encodeBytes([255, 254], true) != "__4" ||
            text_base64.decodeText("__4", true) is not [255, 254] ||
            text_base64.decodeText("__5", true) != null ||
            text_base64.decodeText("Y\fQ==", false) is not [97] ||
            text_base64.decodeText("YQ=", false) != null ||
            text_base64.decodeText("YR", false) is not [97] ||
            text_base64.decodeText("YQ==", true) != null ||
            text_base64.decodeText(" YQ", true) != null ||
            text_base64.decodeText("YQ==", false) is not [97] ||
            text_join.joinBytes([[1], [], [2, 3]]) is not [1, 2, 3]) throw new Exception("base64");
    }
}
