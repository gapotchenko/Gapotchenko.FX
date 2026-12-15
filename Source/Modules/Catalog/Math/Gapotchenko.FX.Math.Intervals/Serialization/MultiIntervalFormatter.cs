// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using System.Text;

namespace Gapotchenko.FX.Math.Intervals.Serialization;

static class MultiIntervalFormatter
{
    public static string ToString<TComponent, TValue>(
        IEnumerable<TComponent> components,
        bool isEmpty,
        bool isInfinite,
        string? format,
        IFormatProvider? formatProvider)
        where TComponent : IInterval<TValue>
    {
        return
            format switch
            {
                "G" or "" or null => ToStringCore<TComponent, TValue>(components, isEmpty, isInfinite, "{}", "inf", " | ", "G", formatProvider),
                "U" => ToStringCore<TComponent, TValue>(components, isEmpty, isInfinite, "∅", "∞", " ∪ ", "U", formatProvider),
                _ => throw new FormatException()
            };
    }

    static string ToStringCore<TComponent, TValue>(
        IEnumerable<TComponent> components,
        bool isEmpty,
        bool isInfinite,
        string emptySymbol,
        string infinitySymbol,
        string unionSymbol,
        string componentFormat,
        IFormatProvider? formatProvider)
        where TComponent : IInterval<TValue>
    {
        if (isEmpty)
            return emptySymbol;
        if (isInfinite)
            return infinitySymbol;

        var builder = new StringBuilder();
        foreach (var component in components)
        {
            if (builder.Length != 0)
                builder.Append(unionSymbol);
            builder.Append(IntervalFormatter.ToString<TComponent, TValue>(component, componentFormat, formatProvider));
        }

        return builder.ToString();
    }
}
