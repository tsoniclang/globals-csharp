namespace tsonic.globals_csharp;
using System;

internal static class Numbers
{
    static void Main()
    {
        static void Check(bool ok) { if (!ok) throw new Exception("numeric mismatch"); }
        Check(number.nativeParseInteger("-9223372036854775808") == long.MinValue);
        Check(number.nativeParseInteger("9223372036854775807") == long.MaxValue);
        Check(number.nativeParseInteger("9223372036854775808") is null);
        Check(number.nativeParseInteger("-9223372036854775809") is null);
        Check(number.nativeParseRadix("-FF", 16) == -255);
        Check(number.nativeParseRadix("zz", 36) == 1295);
        Check(number.nativeParseRadix("0", 1) is null);
        Check(number.nativeParseInteger("12px") is null);
        Check(number.nativeParseFloat("-.5e2") == -50);
        Check(number.nativeParseFloat("1e+") is null);
        Check(number.nativeParseFloat("1\0") is null);
        Check(number.nativeParseFloat("NaN") is null);
        Check(double.IsNegative(number.nativeParseFloat("-0")!.Value));
        Check(double.IsNegative(math.nativeRound(-.5)));
        Check(math.nativeRound(2.5) == 3 && math.nativeRound(-2.5) == -2);
        Check(math.nativeRound(double.BitDecrement(.5)) == 0);
        Check(double.IsNegative(math.nativeMin([0, -0.0])));
        Check(!double.IsNegative(math.nativeMax([-0.0, 0])));
        Check(double.IsNaN(math.nativeMin([1, double.NaN])));
        Check(math.nativePow(-1, double.PositiveInfinity) == Math.Pow(-1, double.PositiveInfinity));
        Check(math.nativeHypot([3,4]) == 5);
        Check(math.nativeClz32(0) == 32);
        Check(math.nativeImul(int.MaxValue, 2) == -2);
        Check(math.nativeExpm1(1e-20) == 1e-20);
        Check(math.nativeLog1p(1e-20) == 1e-20);
    }
}
