// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Math.Intervals.Properties;

namespace Gapotchenko.FX.Math.Intervals.Engines;

static class MultiIntervalParser
{
    public static IReadOnlyList<Interval<T>> Parse<T>(ReadOnlySpan<char> input, IFormatProvider? provider, IComparer<T>? comparer) =>
        ParseCore(input, provider, comparer, true) ??
        throw new FormatException(Resources.MultiIntervalHasInvalidFormat);

    public static IReadOnlyList<Interval<T>>? TryParse<T>(ReadOnlySpan<char> input, IFormatProvider? provider, IComparer<T>? comparer) =>
        ParseCore(input, provider, comparer, false);

    static IReadOnlyList<Interval<T>>? ParseCore<T>(ReadOnlySpan<char> input, IFormatProvider? provider, IComparer<T>? comparer, bool throwOnError)
    {
        input = input.Trim();
        if (input.IsEmpty)
            return InvalidFormat<T>(throwOnError);

        var intervals = new List<Interval<T>>();
        for (; ; )
        {
            int separatorIndex = FindUnionSeparator(input, provider, comparer, out var interval);
            if (separatorIndex != -1)
            {
                intervals.Add(interval!);
                input = input[(separatorIndex + 1)..];
                if (input.Trim().IsEmpty)
                    return InvalidFormat<T>(throwOnError);
                continue;
            }

            input = input.Trim();
            if (IsInfinity(input))
            {
                interval = Interval.Infinite(comparer);
            }
            else if (throwOnError)
            {
                interval = Interval.Parse(input, provider, comparer);
            }
            else
            {
                interval = Interval.TryParse(input, provider, comparer);
                if (interval is null)
                    return null;
            }
            intervals.Add(interval);
            break;
        }

        return intervals;
    }

    static IReadOnlyList<Interval<T>>? InvalidFormat<T>(bool throwOnError) =>
        throwOnError
            ? throw new FormatException(Resources.MultiIntervalHasInvalidFormat)
            : null;

    static int FindUnionSeparator<T>(
        ReadOnlySpan<char> input,
        IFormatProvider? provider,
        IComparer<T>? comparer,
        out Interval<T>? interval)
    {
        for (int i = 0; i < input.Length; ++i)
        {
            if (input[i] is not ('|' or '∪'))
                continue;

            var token = input[..i].Trim();
            if (token.IsEmpty)
                continue;

            interval = IsInfinity(token) ?
                Interval.Infinite(comparer) :
                Interval.TryParse(token, provider, comparer);
            if (interval is not null)
                return i;
        }

        interval = null;
        return -1;
    }

    static bool IsInfinity(ReadOnlySpan<char> input) =>
        input is "∞" ||
        input.Equals("inf", StringComparison.OrdinalIgnoreCase);
}
