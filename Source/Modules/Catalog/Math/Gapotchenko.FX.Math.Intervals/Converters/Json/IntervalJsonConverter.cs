// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

#if TFF_JSON

using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Gapotchenko.FX.Math.Intervals.Converters.Json;

sealed class IntervalJsonConverterFactory : IntervalJsonConverterFactoryBase
{
    public IntervalJsonConverterFactory() :
        base(typeof(Interval<>), typeof(IntervalJsonConverter<>))
    {
    }

    sealed class IntervalJsonConverter<T> : BaseIntervalJsonConverter<Interval<T>>
    {
        [return: NotNullIfNotNull(nameof(value))]
        protected override Interval<T> ParseInterval(string value, IFormatProvider provider) => Interval.Parse<T>(value, provider);
    }
}

sealed class ValueIntervalJsonConverterFactory : IntervalJsonConverterFactoryBase
{
    public ValueIntervalJsonConverterFactory() :
        base(typeof(ValueInterval<>), typeof(ValueIntervalJsonConverter<>))
    {
    }

    sealed class ValueIntervalJsonConverter<T> : BaseIntervalJsonConverter<ValueInterval<T>>
    {
        [return: NotNullIfNotNull(nameof(value))]
        protected override ValueInterval<T> ParseInterval(string value, IFormatProvider provider) => ValueInterval.Parse<T>(value, provider);
    }
}

abstract class IntervalJsonConverterFactoryBase(Type intervalType, Type intervalConverterType) : JsonConverterFactory
{
    public sealed override bool CanConvert(Type typeToConvert)
    {
        return TryGetSpecializingType(typeToConvert) != null;
    }

    public sealed override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        var t =
            TryGetSpecializingType(typeToConvert) ??
            throw new ArgumentException("The type is not supported by the converter.", nameof(typeToConvert));
        var converterType = intervalConverterType.MakeGenericType(t);
        return (JsonConverter)Activator.CreateInstance(converterType)!;
    }

    // Derived types, such as internal multi-interval representations, use the converter of their public base type.
    Type? TryGetSpecializingType(Type? type)
    {
        for (; type is not null; type = type.BaseType)
        {
            if (type.IsGenericType && type.GetGenericTypeDefinition() == intervalType)
                return type.GetGenericArguments()[0];
        }
        return null;
    }
}

abstract class BaseIntervalJsonConverter<TInterval> : JsonConverter<TInterval>
    where TInterval : IFormattable
{
    public sealed override void Write(Utf8JsonWriter writer, TInterval value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString(null, CultureInfo.InvariantCulture));
    }

    public sealed override TInterval? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (typeToConvert != typeof(TInterval))
        {
            // A derived type is a representation chosen by the parser; it cannot be requested.
            throw new NotSupportedException($"Deserialization to '{typeToConvert}' is not supported. Use '{typeof(TInterval)}' instead.");
        }

        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException("Interval must be a string.");

        string value = reader.GetString()!;
        try
        {
            return ParseInterval(value, CultureInfo.InvariantCulture);
        }
        catch (FormatException e)
        {
            throw new JsonException($"Invalid interval '{value}'.", e);
        }
    }

    [return: NotNullIfNotNull(nameof(value))]
    protected abstract TInterval ParseInterval(string value, IFormatProvider provider);
}

#endif
