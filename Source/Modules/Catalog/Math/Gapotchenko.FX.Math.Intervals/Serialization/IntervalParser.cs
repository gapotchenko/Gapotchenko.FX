// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2025

using Gapotchenko.FX.Math.Intervals.Engines;
using Gapotchenko.FX.Math.Intervals.Properties;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace Gapotchenko.FX.Math.Intervals.Serialization;

static class IntervalParser
{
    public static IntervalModel<T> Parse<T>(ReadOnlySpan<char> input, IFormatProvider? provider)
    {
        input = input.Trim();
        var model = TryParseOneCore<T>(input, provider, out int charsConsumed, out var error);
        return model is { } interval && charsConsumed == input.Length ? interval : throw error.ToException();
    }

    public static IntervalModel<T>? TryParse<T>(ReadOnlySpan<char> input, IFormatProvider? provider)
    {
        input = input.Trim();
        var model = TryParseOneCore<T>(input, provider, out int charsConsumed, out _);
        return charsConsumed == input.Length ? model : null;
    }

    /// <summary>
    /// Tries to read the first interval, consuming any leading whitespace.
    /// </summary>
    public static IntervalModel<T>? TryParseOne<T>(ReadOnlySpan<char> input, IFormatProvider? provider, out int charsConsumed)
    {
        var trimmedInput = input.TrimStart();
        var model = TryParseOneCore<T>(trimmedInput, provider, out charsConsumed, out _);
        if (model is not null)
            charsConsumed += input.Length - trimmedInput.Length;
        return model;
    }

    static IntervalModel<T>? TryParseOneCore<T>(
        ReadOnlySpan<char> input,
        IFormatProvider? provider,
        out int charsConsumed,
        out ParseError error)
    {
        charsConsumed = 0;
        error = default;

        var type = typeof(T);
        var typeConverter = TypeDescriptor.GetConverter(type);
        if (!typeConverter.CanConvertFrom(typeof(string)))
            throw new NotSupportedException(string.Format(Resources.TypeXDoesNotSupportConversionFromString, type));

        var culture = GetCultureInfo(provider);
        if (!TryReadInterval(input, out int tokenLength, out int separator) ||
            ParseModel<T>(input[..tokenLength], separator, typeConverter, culture, ref error) is not { } model)
        {
            return null;
        }

        var (message, _) = IntervalEngine.VerifyBoundaries(model.From, model.To, message: true, null, null);
        if (message is not null)
        {
            error = new(message);
            return null;
        }

        charsConsumed = tokenLength;
        return model;
    }

    static bool TryReadInterval(ReadOnlySpan<char> input, out int tokenLength, out int separator)
    {
        tokenLength = 0;
        separator = -1;
        if (input.IsEmpty)
            return false;

        char opening = input[0];
        if (opening == '∅')
        {
            tokenLength = 1;
            return true;
        }
        if (opening is not ('{' or '(' or '[' or ']'))
            return false;

        int comma = -1;
        int semicolon = -1;
        bool multipleCommas = false;
        for (int i = 1; i < input.Length; ++i)
        {
            char c = input[i];
            if (c == IntervalSerialization.Quote)
            {
                if (!TryReadQuotedValue(input[i..], out int length))
                    return false;
                i += length - 1;
            }
            else if (IntervalSerialization.IsBracket(c))
            {
                if (!IsClosingBracket(opening, c))
                    return false;
                if (opening != '{')
                {
                    // A top-level semicolon permits commas in unquoted endpoint text.
                    separator = semicolon >= 0 ? semicolon : multipleCommas ? -1 : comma;
                    if (separator < 0)
                        return false;
                }

                tokenLength = i + 1;
                return true;
            }
            else if (opening != '{')
            {
                if (c == ';')
                {
                    if (semicolon >= 0)
                        return false;
                    semicolon = i;
                }
                else if (c == ',')
                {
                    if (comma >= 0)
                        multipleCommas = true;
                    else
                        comma = i;
                }
            }
        }

        return false;
    }

    static bool IsClosingBracket(char opening, char closing) =>
        opening switch
        {
            '{' => closing == '}',
            '(' => closing is ')' or ']',
            '[' => closing is ')' or ']' or '[',
            ']' => closing is ']' or '[',
            _ => false
        };

    static CultureInfo? GetCultureInfo(IFormatProvider? provider)
    {
        switch (provider)
        {
            case null:
                return null;

            case CultureInfo cultureInfo:
                return cultureInfo;

            case NumberFormatInfo numberFormatInfo:
                if (numberFormatInfo == NumberFormatInfo.InvariantInfo)
                    return CultureInfo.InvariantCulture;
                else if (numberFormatInfo == NumberFormatInfo.CurrentInfo)
                    return CultureInfo.CurrentCulture;
                break;
        }

        throw new ArgumentException(
            "The specified format provider does not provide culture information.",
            nameof(provider));
    }

    static IntervalModel<T>? ParseModel<T>(
        ReadOnlySpan<char> s,
        int separator,
        TypeConverter typeConverter,
        CultureInfo? culture,
        ref ParseError error)
    {
        if (s[0] == '∅')
            return EmptyModel<T>();

        if (s[0] == '{')
        {
            var token = s[1..^1].Trim();
            if (token.IsEmpty)
                return EmptyModel<T>();

            var value = ParseValue<T>(token, typeConverter, culture, ref error);
            if (!value.HasValue)
                return null;
            var boundary = IntervalBoundary.Inclusive(value.Value);
            return new(boundary, boundary);
        }

        // Left boundary
        var leftToken = s[1..separator].Trim();
        var leftKind = ParseBoundaryKind(s[0], end: false);
        var left = ParseBoundary<T>(leftToken, leftKind, typeConverter, culture, ref error);
        if (!left.HasValue)
            return null;

        // Right boundary
        var rightToken = s[(separator + 1)..^1].Trim();
        var rightKind = ParseBoundaryKind(s[^1], end: true);
        var right = ParseBoundary<T>(rightToken, rightKind, typeConverter, culture, ref error);
        if (!right.HasValue)
            return null;

        return new(left.Value, right.Value);
    }

    static IntervalModel<T> EmptyModel<T>()
    {
        var boundary = IntervalBoundary.Empty<T>();
        return new(boundary, boundary);
    }

    static IntervalBoundaryKind ParseBoundaryKind(char c, bool end)
    {
        return
            (c, end) switch
            {
                // Generic interval form
                ('[', false) or (']', true) => IntervalBoundaryKind.Inclusive,
                ('(' or ')', _) => IntervalBoundaryKind.Exclusive,

                // European regional format
                (']', false) or ('[', true) => IntervalBoundaryKind.Exclusive,

                _ => throw new SwitchExpressionException()
            };
    }

    static IntervalBoundary<T>? ParseBoundary<T>(
        ReadOnlySpan<char> s,
        IntervalBoundaryKind kind,
        TypeConverter typeConverter,
        CultureInfo? culture,
        ref ParseError error)
    {
        int infinitySign = IntervalSerialization.GetInfinitySign(s);
        if (infinitySign != 0)
        {
            if (kind != IntervalBoundaryKind.Exclusive)
            {
                error = new("An infinite interval boundary must be exclusive.");
                return null;
            }
            return infinitySign > 0 ? IntervalBoundary.PositiveInfinity<T>() : IntervalBoundary.NegativeInfinity<T>();
        }

        var value = ParseValue<T>(s, typeConverter, culture, ref error);
        if (!value.HasValue)
            return null;

        return kind switch
        {
            IntervalBoundaryKind.Exclusive => IntervalBoundary.Exclusive(value.Value),
            IntervalBoundaryKind.Inclusive => IntervalBoundary.Inclusive(value.Value),
            _ => throw new SwitchExpressionException(kind)
        };
    }

    static Optional<T> ParseValue<T>(
        ReadOnlySpan<char> s,
        TypeConverter typeConverter,
        CultureInfo? culture,
        ref ParseError error)
    {
        if (s.IsEmpty)
        {
            if (default(T) is null)
                return Optional.Some<T>(default!);

            error = new("A blank interval boundary requires a type that can represent null.");
            return default;
        }

        string text;
        if (s[0] == IntervalSerialization.Quote)
        {
            if (!TryReadQuotedValue(s, out int length) || length != s.Length)
            {
                error = new("Invalid quoted interval boundary value.");
                return default;
            }
            text = UnescapeQuotedValue(s);
        }
        else
        {
            if (s.IndexOf(IntervalSerialization.Quote) >= 0)
            {
                error = new("Unexpected quote in interval boundary value.");
                return default;
            }
            text = s.ToString();
        }

        try
        {
            return (T)typeConverter.ConvertFromString(null, culture, text)!;
        }
        catch (Exception e) when (!e.IsControlFlowException())
        {
            error = new("Invalid interval boundary value.", e);
            return default;
        }
    }

    static bool TryReadQuotedValue(ReadOnlySpan<char> input, out int charsConsumed)
    {
        for (int i = 1; i < input.Length; ++i)
        {
            char c = input[i];
            if (c == IntervalSerialization.Quote)
            {
                charsConsumed = i + 1;
                return true;
            }
            if (c == IntervalSerialization.Escape && (++i == input.Length || !IntervalSerialization.IsEscapable(input[i])))
                break;
        }

        charsConsumed = 0;
        return false;
    }

    static string UnescapeQuotedValue(ReadOnlySpan<char> token)
    {
        var text = token[1..^1];
        if (text.IndexOf(IntervalSerialization.Escape) < 0)
            return text.ToString();

        var builder = new StringBuilder(text.Length);
        for (int i = 0; i < text.Length; ++i)
        {
            if (text[i] == IntervalSerialization.Escape)
                ++i;
            builder.Append(text[i]);
        }
        return builder.ToString();
    }

    readonly struct ParseError(string message, Exception? cause = null)
    {
        public FormatException ToException() => new(message ?? Resources.IntervalHasInvalidFormat, cause);
    }
}
