using System;
using System.Numerics;

public static class @math
{
    public static double nativeRound(double x)
    {
        double low = Math.Floor(x);
        return x - low >= 0.5 ? Math.Ceiling(x) : low;
    }

    public static double nativeSign(double x) => x > 0 ? 1 : x < 0 ? -1 : x;
    public static double nativeHypot(ReadOnlySpan<double> values)
    {
        double length = 0;
        foreach (var item in values) length = double.Hypot(length, item);
        return length;
    }

    public static double nativeMin(ReadOnlySpan<double> values)
    {
        double min = double.PositiveInfinity;
        foreach (var item in values) min = Math.Min(min, item);
        return min;
    }

    public static double nativeMax(ReadOnlySpan<double> values)
    {
        double max = double.NegativeInfinity;
        foreach (var item in values) max = Math.Max(max, item);
        return max;
    }

    public static double nativePow(double x, double y) =>
        Math.Abs(x) == 1 && !double.IsFinite(y) ? double.NaN : Math.Pow(x, y);
    public static double nativeAtan2(double y, double x) => Math.Atan2(y, x);
    public static int nativeClz32(int x) => BitOperations.LeadingZeroCount(unchecked((uint)x));
    public static int nativeImul(int x, int y) => unchecked(x * y);
    public static double nativeFround(double x) => (float)x;
    public static double nativeExpm1(double x)
    {
        if (Math.Abs(x) > 0.5) return Math.Exp(x) - 1;
        double y = Math.Exp(x);
        return y == 1 ? x : (y - 1) * (x / Math.Log(y));
    }
    public static double nativeLog1p(double x)
    {
        double y = 1 + x;
        if (y == 1) return x;
        return Math.Abs(x) > 0.5 ? Math.Log(y) : Math.Log(y) * (x / (y - 1));
    }
    public static double nativeRandom() => Random.Shared.NextDouble();
    public static double nativeAbs(double x) => Math.Abs(x);
    public static double nativeCeil(double x) => Math.Ceiling(x);
    public static double nativeFloor(double x) => Math.Floor(x);
    public static double nativeTrunc(double x) => Math.Truncate(x);
    public static double nativeSqrt(double x) => Math.Sqrt(x);
    public static double nativeCbrt(double x) => Math.Cbrt(x);
    public static double nativeExp(double x) => Math.Exp(x);
    public static double nativeLog(double x) => Math.Log(x);
    public static double nativeLog2(double x) => Math.Log2(x);
    public static double nativeLog10(double x) => Math.Log10(x);
    public static double nativeSin(double x) => Math.Sin(x);
    public static double nativeCos(double x) => Math.Cos(x);
    public static double nativeTan(double x) => Math.Tan(x);
    public static double nativeAsin(double x) => Math.Asin(x);
    public static double nativeAcos(double x) => Math.Acos(x);
    public static double nativeAtan(double x) => Math.Atan(x);
    public static double nativeSinh(double x) => Math.Sinh(x);
    public static double nativeCosh(double x) => Math.Cosh(x);
    public static double nativeTanh(double x) => Math.Tanh(x);
    public static double nativeAcosh(double x) => Math.Acosh(x);
    public static double nativeAsinh(double x) => Math.Asinh(x);
    public static double nativeAtanh(double x) => Math.Atanh(x);
}
