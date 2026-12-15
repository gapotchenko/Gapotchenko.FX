// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals.Serialization;

static class IntervalSerialization
{
    public const char Quote = '"';
    public const char Escape = '\\';

    public static bool IsBracket(char c) => c is '(' or ')' or '[' or ']' or '{' or '}';

    public static int GetInfinitySign(ReadOnlySpan<char> text)
    {
        if (text is "∞" or "+∞" ||
            text.Equals("inf", StringComparison.OrdinalIgnoreCase) ||
            text.Equals("+inf", StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }

        return text is "-∞" || text.Equals("-inf", StringComparison.OrdinalIgnoreCase) ? -1 : 0;
    }

    public static bool IsEscapable(char c) => c is Quote or Escape;
}
