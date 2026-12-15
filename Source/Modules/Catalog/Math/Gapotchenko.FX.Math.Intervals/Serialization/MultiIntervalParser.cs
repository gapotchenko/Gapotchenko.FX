// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals.Serialization;

static class MultiIntervalParser
{
    public delegate bool ComponentParser<TValue, TInterval>(
        ReadOnlySpan<char> input,
        [NotNullWhen(true)] out TInterval? result,
        out int charsConsumed,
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
        var intervals = TryParseOne(
            input,
            provider,
            tryParseComponent,
            infiniteComponentFactory,
            comparer,
            out int charsConsumed);

        return
            intervals is not null && input[charsConsumed..].Trim().IsEmpty ?
                intervals :
                null;
    }

    static IReadOnlyList<TInterval>? TryParseOne<TValue, TInterval>(
        ReadOnlySpan<char> input,
        IFormatProvider? provider,
        ComponentParser<TValue, TInterval> tryParseComponent,
        ComponentFactory<TValue, TInterval> infiniteComponentFactory,
        IComparer<TValue>? comparer,
        out int charsConsumed)
        where TInterval : IInterval<TValue>
    {
        if (TryParseInfinity(input, out charsConsumed))
            return [infiniteComponentFactory(comparer)];

        var components = new List<TInterval>();

        for (; ; )
        {
            if (!tryParseComponent(input, out var component, out int componentLength, provider, comparer))
            {
                charsConsumed = 0;
                return null;
            }
            input = input[componentLength..];
            charsConsumed += componentLength;
            components.Add(component);

            if (!TryParseUnionSeparator(input, out int separatorLength))
                break;
            input = input[separatorLength..];
            charsConsumed += separatorLength;
        }

        return components;
    }

    static bool TryParseUnionSeparator(ReadOnlySpan<char> input, out int charsConsumed)
    {
        int leadingWhitespaceLength = 0;
        while (leadingWhitespaceLength < input.Length && char.IsWhiteSpace(input[leadingWhitespaceLength]))
            ++leadingWhitespaceLength;
        input = input[leadingWhitespaceLength..];

        int tokenLength = input is ['|' or '∪', ..] ? 1 : 0;

        bool success = tokenLength != 0;
        charsConsumed = success ? leadingWhitespaceLength + tokenLength : 0;
        return success;
    }

    static bool TryParseInfinity(ReadOnlySpan<char> input, out int charsConsumed)
    {
        int leadingWhitespaceLength = 0;
        while (leadingWhitespaceLength < input.Length && char.IsWhiteSpace(input[leadingWhitespaceLength]))
            ++leadingWhitespaceLength;
        input = input[leadingWhitespaceLength..];

        int tokenLength =
            input.StartsWith("∞", StringComparison.Ordinal) ? 1 :
            input.StartsWith("inf", StringComparison.OrdinalIgnoreCase) ? 3 :
            0;

        bool success = tokenLength != 0;
        charsConsumed = success ? leadingWhitespaceLength + tokenLength : 0;
        return success;
    }
}
