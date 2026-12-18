// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using System.Text;

namespace Gapotchenko.FX.Math.Intervals.Serialization;

static class IntervalFormatter
{
    public static string ToString<TInterval, TValue>(in TInterval interval, string? format, IFormatProvider? formatProvider)
        where TInterval : IIntervalOperations<TValue>
    {
        return
            format switch
            {
                "G" or "" or null => ToString<TInterval, TValue>(interval, formatProvider),
                "U" => ToStringCore<TInterval, TValue>(interval, "∅", "∞", formatProvider),
                _ => throw new FormatException()
            };
    }

    public static string ToString<TInterval, TValue>(in TInterval interval, IFormatProvider? formatProvider = null)
        where TInterval : IIntervalOperations<TValue>
    {
        return ToStringCore<TInterval, TValue>(interval, "{}", "inf", formatProvider);
    }

    static string ToStringCore<TInterval, TValue>(in TInterval interval, string emptySymbol, string infinitySymbol, IFormatProvider? formatProvider)
        where TInterval : IIntervalOperations<TValue>
    {
        if (interval.IsEmpty)
            return emptySymbol;

        var from = interval.From;
        var to = interval.To;
        string? fromText = FormatBoundary(from, emptySymbol, infinitySymbol, formatProvider);
        string? toText = FormatBoundary(to, emptySymbol, infinitySymbol, formatProvider);
        char separator = fromText?.IndexOf(',') >= 0 || toText?.IndexOf(',') >= 0 ? ';' : ',';
        var sb = new StringBuilder();

        sb.Append(from.Kind == IntervalBoundaryKind.Inclusive ? '[' : '(');
        if (from.HasValue)
            AppendValue(sb, fromText, separator);
        else
            sb.Append(fromText);

        sb.Append(separator);
        if (to.HasValue)
            AppendValue(sb, toText, separator);
        else
            sb.Append(toText);

        return sb.Append(to.Kind == IntervalBoundaryKind.Inclusive ? ']' : ')').ToString();
    }

    public static string ToString<T>(in IntervalBoundary<T> boundary, string? format, IFormatProvider? formatProvider)
    {
        return
            format switch
            {
                "G" or "" or null => ToStringCore(boundary, "{}", "inf", formatProvider),
                "U" => ToStringCore(boundary, "∅", "∞", formatProvider),
                _ => throw new FormatException()
            };
    }

    static string ToStringCore<T>(in IntervalBoundary<T> boundary, string emptySymbol, string infinitySymbol, IFormatProvider? formatProvider)
    {
        string? text = FormatBoundary(boundary, emptySymbol, infinitySymbol, formatProvider);

        string? description = boundary.Kind switch
        {
            IntervalBoundaryKind.Inclusive => "inclusive",
            IntervalBoundaryKind.Exclusive => "exclusive",
            _ => null
        };

        return description is null ? text ?? string.Empty : $"{text} ({description})";
    }

    static string? FormatBoundary<T>(
        in IntervalBoundary<T> boundary,
        string emptySymbol,
        string infinitySymbol,
        IFormatProvider? formatProvider)
    {
        switch (boundary.Kind)
        {
            case IntervalBoundaryKind.Empty:
                return emptySymbol;

            case IntervalBoundaryKind.NegativeInfinity:
                return "-" + infinitySymbol;

            case IntervalBoundaryKind.PositiveInfinity:
                return infinitySymbol;

            default:
                var value = boundary.Value;
                return formatProvider is not null && value is IFormattable formattableValue
                    ? formattableValue.ToString(null, formatProvider)
                    : value?.ToString();
        }
    }

    static void AppendValue(StringBuilder builder, string? value, char separator)
    {
        if (value is null)
            return;

        if (!NeedsQuotes(value, separator))
        {
            builder.Append(value);
            return;
        }

        builder.Append(IntervalSerialization.Quote);
        foreach (char c in value)
        {
            if (IntervalSerialization.IsEscapable(c))
                builder.Append(IntervalSerialization.Escape);
            builder.Append(c);
        }
        builder.Append(IntervalSerialization.Quote);
    }

    static bool NeedsQuotes(string value, char separator)
    {
        if (value.Length == 0 ||
            char.IsWhiteSpace(value[0]) ||
            char.IsWhiteSpace(value[^1]) ||
            IntervalSerialization.GetInfinitySign(value) != 0)
        {
            return true;
        }

        foreach (char c in value)
        {
            // A bare semicolon takes precedence over commas when parsing the interval.
            if (c == separator || c is ';' or '|' or '∪' || IntervalSerialization.IsBracket(c) || IntervalSerialization.IsEscapable(c))
                return true;
        }
        return false;
    }
}
