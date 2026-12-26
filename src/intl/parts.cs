namespace tsonic.globals_csharp;
using System;
using System.Collections.Generic;
using System.Text;

public static class intl_parts
{
    internal sealed record Part(string Kind, string Text, string? Unit, string? Source);
    public sealed class NativeParts
    {
        internal readonly List<Part> Entries;
        internal NativeParts(List<Part> entries)
        {
            Entries = entries;
        }
    }

    public static uint nativePartsCount(NativeParts parts) => checked((uint)parts.Entries.Count);
    public static string nativePartsText(NativeParts parts)
    {
        var result = new StringBuilder();
        foreach (var part in parts.Entries)
            result.Append(part.Text);
        return result.ToString();
    }

    private static Part At(NativeParts parts, uint index)
    {
        if (index >= parts.Entries.Count)
            throw new ArgumentOutOfRangeException(nameof(index), "Formatted part index");
        return parts.Entries[(int)index];
    }

    public static string nativeType(NativeParts parts, uint index) => At(parts, index).Kind;
    public static string nativeValue(NativeParts parts, uint index) => At(parts, index).Text;
    public static string? nativeUnit(NativeParts parts, uint index) => At(parts, index).Unit;
    public static string? nativeSource(NativeParts parts, uint index) => At(parts, index).Source;
}
