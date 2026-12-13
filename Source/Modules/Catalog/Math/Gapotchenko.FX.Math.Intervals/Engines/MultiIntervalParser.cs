// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals.Engines;

static class MultiIntervalParser
{
    public delegate bool ComponentParser<TValue, TInterval>(
        ReadOnlySpan<char> input,
        [NotNullWhen(true)] out TInterval? result,
        IFormatProvider? provider,
        IComparer<TValue>? comparer)
        where TInterval : IInterval<TValue>;

    public delegate TInterval ComponentFactory<TValue, out TInterval>(IComparer<TValue>? comparer)
        where TInterval : IInterval<TValue>;

    public static IReadOnlyList<TInterval>? TryParse<TValue, TInterval>(
        ReadOnlySpan<char> input,
        IFormatProvider? provider,
        ComponentParser<TValue, TInterval> tryParseComponent,
        ComponentFactory<TValue, TInterval> infiniteComponentFactory,
        IComparer<TValue>? comparer)
        where TInterval : IInterval<TValue>
    {
        input = input.Trim();
        if (input.IsEmpty)
            return null;

        var intervals = new List<TInterval>();
        for (; ; )
        {
            int separatorIndex = FindUnionSeparator(
                input,
                provider,
                tryParseComponent,
                infiniteComponentFactory,
                comparer,
                out var interval);
            if (separatorIndex != -1)
            {
                intervals.Add(interval!);
                input = input[(separatorIndex + 1)..];
                if (input.Trim().IsEmpty)
                    return null;
                continue;
            }

            input = input.Trim();
            if (IsInfinity(input))
            {
                interval = infiniteComponentFactory(comparer);
            }
            else if (!tryParseComponent(input, out interval, provider, comparer))
            {
                return null;
            }
            intervals.Add(interval);
            break;
        }

        return intervals;
    }

    static int FindUnionSeparator<TValue, TInterval>(
        ReadOnlySpan<char> input,
        IFormatProvider? provider,
        ComponentParser<TValue, TInterval> tryParseComponent,
        ComponentFactory<TValue, TInterval> infiniteComponentFactory,
        IComparer<TValue>? comparer,
        [NotNullWhen(true)] out TInterval? interval)
        where TInterval : IInterval<TValue>
    {
        for (int i = 0; i < input.Length; ++i)
        {
            if (input[i] is not ('|' or '∪'))
                continue;

            var token = input[..i].Trim();
            if (token.IsEmpty)
                continue;

            if (IsInfinity(token))
            {
                interval = infiniteComponentFactory(comparer);
                return i;
            }
            else if (tryParseComponent(token, out interval, provider, comparer))
            {
                return i;
            }
        }

        interval = default;
        return -1;
    }

    static bool IsInfinity(ReadOnlySpan<char> input) =>
        input is "∞" || input.Equals("inf", StringComparison.OrdinalIgnoreCase);
}
