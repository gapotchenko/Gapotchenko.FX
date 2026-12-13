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

[TypeConverter(typeof(MultiIntervalTypeConverter))]
#if TFF_JSON
[JsonConverter(typeof(MultiIntervalJsonConverterFactory))]
#endif
partial class MultiInterval<T>
{
}
