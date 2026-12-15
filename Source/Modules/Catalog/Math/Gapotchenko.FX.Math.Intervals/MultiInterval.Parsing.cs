// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Math.Intervals.Properties;
using Gapotchenko.FX.Math.Intervals.Serialization;

namespace Gapotchenko.FX.Math.Intervals;

partial class MultiInterval
{
    /// <summary>
    /// Converts the string representation of a multi-interval to an equivalent <see cref="MultiInterval{T}"/> object.
    /// </summary>
    /// <inheritdoc cref="Parse{T}(ReadOnlySpan{char}, IFormatProvider?, IComparer{T}?)"/>
    /// <param name="input">A string that contains a multi-interval to convert.</param>
    /// <param name="provider"><inheritdoc/></param>
    /// <param name="comparer"><inheritdoc/></param>
    [return: NotNullIfNotNull(nameof(input))]
    public static MultiInterval<T>? Parse<T>(string? input, IFormatProvider? provider = null, IComparer<T>? comparer = null) =>
        input is null ?
            null :
            Parse(input.AsSpan(), provider, comparer);

    /// <summary>
    /// Converts the specified read-only span of characters that represents a multi-interval to an equivalent <see cref="MultiInterval{T}"/> object.
    /// </summary>
    /// <typeparam name="T">The type of values in the multi-interval.</typeparam>
    /// <param name="input">A read-only span of characters that contains a multi-interval to convert.</param>
    /// <param name="provider">An object that supplies culture-specific formatting information about <paramref name="input"/>.</param>
    /// <param name="comparer">
    /// An <see cref="IComparer{T}"/> implementation to use when comparing values in the multi-interval,
    /// or <see langword="null"/> to use the default <see cref="IComparer{T}"/> implementation for the type <typeparamref name="T"/>.
    /// </param>
    /// <returns>An object that is equivalent to the multi-interval specified in the <paramref name="input"/> parameter.</returns>
    /// <exception cref="ArgumentException"><paramref name="provider"/> does not provide culture information.</exception>
    /// <exception cref="FormatException"><paramref name="input"/> has an invalid format.</exception>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> type does not support conversion from string.</exception>
    public static MultiInterval<T> Parse<T>(ReadOnlySpan<char> input, IFormatProvider? provider = null, IComparer<T>? comparer = null) =>
        TryParseCore(input, provider, comparer) ??
        throw new FormatException(Resources.MultiIntervalHasInvalidFormat);

    // ------------------------------------------------------------------------

    /// <summary>
    /// Tries to convert the specified read-only span of characters that represents a multi-interval to an equivalent <see cref="MultiInterval{T}"/> object,
    /// and returns a value that indicates whether the conversion succeeded.
    /// </summary>
    /// <inheritdoc cref="TryParse{T}(ReadOnlySpan{char}, IFormatProvider?, IComparer{T}?)"/>
    /// <param name="input"><inheritdoc/></param>
    /// <param name="result">
    /// When this method returns, contains the <see cref="MultiInterval{T}"/> equivalent of the multi-interval that is contained in <paramref name="input"/>, if the conversion succeeded;
    /// or <see langword="null"/> if the conversion failed.
    /// </param>
    /// <param name="provider"><inheritdoc/></param>
    /// <param name="comparer"><inheritdoc/></param>
    /// <returns><see langword="true"/> if the <paramref name="input"/> parameter was converted successfully; otherwise, <see langword="false"/>.</returns>
    public static bool TryParse<T>(
        ReadOnlySpan<char> input,
        [NotNullWhen(true)] out MultiInterval<T>? result,
        IFormatProvider? provider = null,
        IComparer<T>? comparer = null) =>
        (result = TryParse(input, provider, comparer)) is not null;

    // ------------------------------------------------------------------------

    /// <summary>
    /// Tries to convert the specified read-only span of characters that represents a multi-interval to an equivalent <see cref="MultiInterval{T}"/> object.
    /// </summary>
    /// <typeparam name="T">The type of values in the multi-interval.</typeparam>
    /// <param name="input">A read-only span of characters that contains a multi-interval to convert.</param>
    /// <param name="provider">An object that supplies culture-specific formatting information about <paramref name="input"/>.</param>
    /// <param name="comparer">
    /// An <see cref="IComparer{T}"/> implementation to use when comparing values in the multi-interval,
    /// or <see langword="null"/> to use the default <see cref="IComparer{T}"/> implementation for the type <typeparamref name="T"/>.
    /// </param>
    /// <returns>
    /// An object that is equivalent to the multi-interval specified in the <paramref name="input"/> parameter if conversion was successful;
    /// otherwise, <see langword="null"/>.
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="provider"/> does not provide culture information.</exception>
    /// <exception cref="NotSupportedException"><typeparamref name="T"/> type does not support conversion from string.</exception>
    public static MultiInterval<T>? TryParse<T>(ReadOnlySpan<char> input, IFormatProvider? provider = null, IComparer<T>? comparer = null) =>
        TryParseCore(input, provider, comparer);

    // ------------------------------------------------------------------------

    static MultiInterval<T>? TryParseCore<T>(ReadOnlySpan<char> input, IFormatProvider? provider, IComparer<T>? comparer)
    {
        if (CanUseValueBackend(comparer))
        {
            var intervals = MultiIntervalParser.TryParse(
                input,
                provider,
                static (input, out result, out charsConsumed, provider, comparer) => ValueInterval.TryParseOne(input, out result, out charsConsumed, provider),
                static comparer => ValueInterval.Infinite<T>(),
                comparer);
            return intervals is null ? null : Create<T, ValueInterval<T>>(intervals);
        }
        else
        {
            var intervals = MultiIntervalParser.TryParse(
                input,
                provider,
                Interval.TryParseOne,
                Interval.Infinite,
                comparer);
            return intervals is null ? null : Create<T, Interval<T>>(intervals);
        }
    }
}
