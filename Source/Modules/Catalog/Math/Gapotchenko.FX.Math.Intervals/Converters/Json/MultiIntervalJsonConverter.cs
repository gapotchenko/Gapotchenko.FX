// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

#if TFF_JSON

namespace Gapotchenko.FX.Math.Intervals.Converters.Json;

sealed class MultiIntervalJsonConverterFactory : IntervalJsonConverterFactoryBase
{
    public MultiIntervalJsonConverterFactory() :
        base(typeof(MultiInterval<>), typeof(MultiIntervalJsonConverter<>))
    {
    }

    sealed class MultiIntervalJsonConverter<T> : BaseIntervalJsonConverter<MultiInterval<T>>
    {
        [return: NotNullIfNotNull(nameof(value))]
        protected override MultiInterval<T> ParseInterval(string value, IFormatProvider provider) => MultiInterval.Parse<T>(value, provider);
    }
}

#endif
