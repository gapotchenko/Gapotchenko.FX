// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

#if TFF_JSON
using Gapotchenko.FX.Math.Intervals.Converters.Json;
using System.Text.Json.Serialization;
#endif

namespace Gapotchenko.FX.Math.Intervals;

[TypeConverter(typeof(IntervalTypeConverter))]
#if TFF_JSON
[JsonConverter(typeof(IntervalJsonConverterFactory))]
#endif
partial record Interval<T> : IIntervalTypeConvertible
{
    object IIntervalTypeConvertible.ConvertTo(Type destinationType)
    {
        if (destinationType == typeof(ValueInterval<T>))
            return ConvertToValueInterval();
        else
            throw new NotSupportedException();
    }

    internal ValueInterval<T> ConvertToValueInterval()
    {
        Engines.IntervalEngine.ValidateComparerCompatibility(this, Comparer<T>.Default, null);
        return new(From, To);
    }
}
