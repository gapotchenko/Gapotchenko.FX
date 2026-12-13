// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2022

#if TFF_JSON
using Gapotchenko.FX.Math.Intervals.Converters.Json;
using System.Text.Json.Serialization;
#endif

namespace Gapotchenko.FX.Math.Intervals;

[TypeConverter(typeof(ValueIntervalTypeConverter))]
#if TFF_JSON
[JsonConverter(typeof(ValueIntervalJsonConverterFactory))]
#endif
partial struct ValueInterval<T> : IIntervalTypeConvertible
{
    /// <summary>
    /// Converts a specified <see cref="Interval{T}"/> instance to <see cref="ValueInterval{T}"/>.
    /// </summary>
    /// <param name="interval">The <see cref="Interval{T}"/> instance to convert.</param>
    /// <exception cref="ArgumentException"><paramref name="interval"/> uses a comparer incompatible with <see cref="Comparer{T}.Default"/>.</exception>
    public static implicit operator ValueInterval<T>(Interval<T> interval) =>
        interval?.ConvertToValueInterval() ?? default;

    /// <summary>
    /// Converts a specified <see cref="ValueInterval{T}"/> instance to <see cref="Interval{T}"/>.
    /// </summary>
    /// <param name="interval">The <see cref="ValueInterval{T}"/> instance to convert.</param>
    public static implicit operator Interval<T>(ValueInterval<T> interval) =>
        new(interval.From, interval.To);

    readonly object IIntervalTypeConvertible.ConvertTo(Type destinationType)
    {
        if (destinationType == typeof(Interval<T>))
            return new Interval<T>(From, To);
        else
            throw new NotSupportedException();
    }
}
