// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Reflection;

using static Gapotchenko.FX.Math.Intervals.Utils.ReflectionHelper;

namespace Gapotchenko.FX.Math.Intervals;

/// <summary>
/// Provides a type converter to convert <see cref="MultiInterval{T}"/> objects to and from other representations.
/// </summary>
public class MultiIntervalTypeConverter : TypeConverter
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MultiIntervalTypeConverter"/> class.
    /// </summary>
    public MultiIntervalTypeConverter()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MultiIntervalTypeConverter"/> class for the specified type.
    /// </summary>
    /// <param name="type">
    /// The type to convert, such as <see cref="MultiInterval{T}"/> of <see cref="int"/>.
    /// Conversion from a string is supported only when the type is or derives from a specialization of <see cref="MultiInterval{T}"/>.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <see langword="null"/>.</exception>
    public MultiIntervalTypeConverter(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);

        // The type descriptor passes the type that a converter is created for.
        // An unrelated type, such as that of a property declared as object, leaves the specialization unknown.
        m_SpecializingType = TryGetSpecializingType(type);
    }

    readonly Type? m_SpecializingType;

    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
    {
        return
            sourceType == typeof(string) ||
            TryGetIntervalSpecializingType(sourceType) is { } specializingType && IsSpecializationCompatible(specializingType) ||
            base.CanConvertFrom(context, sourceType);
    }

    /// <inheritdoc/>
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        return
            value switch
            {
                // An empty string is the base type converter's representation of null.
                string { Length: 0 } => null,
                string s => Parse(SpecializingType, s, culture),
                // A continuous interval converts to a multi-interval without loss.
                _ when
                    TryGetIntervalSpecializingType(value.GetType()) is { } specializingType &&
                    IsSpecializationCompatible(specializingType)
                    => FromInterval(specializingType, value),
                _ => base.ConvertFrom(context, culture, value)
            };

        static object? Parse(Type specializingType, string s, IFormatProvider? provider) =>
            GetParseMethod(specializingType).InvokeUnwrapped(null, [s, provider, null]);

        static object? FromInterval(Type specializingType, object interval)
        {
            return
                MethodOf(() => CreateFromInterval(Interval.Empty<Unit>()))
                .GetGenericMethodDefinition()
                .MakeGenericMethod(specializingType)
                .InvokeUnwrapped(null, [interval]);
        }
    }

    static MultiInterval<T> CreateFromInterval<T>(IInterval<T> interval) =>
        MultiInterval.Create<T, IInterval<T>>([interval]);

    /// <summary>
    /// Gets the value type of <see cref="Interval{T}"/> or <see cref="ValueInterval{T}"/>.
    /// </summary>
    static Type? TryGetIntervalSpecializingType(Type type)
    {
        return
            type.IsGenericType && type.GetGenericTypeDefinition() is var definition &&
            (definition == typeof(Interval<>) || definition == typeof(ValueInterval<>))
                ? type.GetGenericArguments()[0]
                : null;
    }

    bool IsSpecializationCompatible(Type specializingType)
    {
        return
            m_SpecializingType is null ||
            m_SpecializingType == specializingType;
    }

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
    {
        if (destinationType == typeof(InstanceDescriptor))
            return true;

        return base.CanConvertTo(context, destinationType);
    }

    /// <inheritdoc/>
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        if (value is null && destinationType == typeof(InstanceDescriptor))
        {
            // A descriptor without a member produces null.
            return new InstanceDescriptor(null, null);
        }

        if (destinationType == typeof(InstanceDescriptor) &&
            (TryGetSpecializingType(value?.GetType()) ?? m_SpecializingType) is { } specializingType)
        {
            return new InstanceDescriptor(
                GetParseMethod(specializingType),
                new object?[] { Invariant($"{value}"), CultureInfo.InvariantCulture, null });
        }

        return base.ConvertTo(context, culture, value, destinationType);
    }

    static MethodInfo GetParseMethod(Type specializingType)
    {
        var parseMethodDefinition = MethodOf(() => MultiInterval.Parse<Unit>(string.Empty, null, null));
        parseMethodDefinition = parseMethodDefinition.GetGenericMethodDefinition();
        return parseMethodDefinition.MakeGenericMethod(specializingType);
    }

    Type SpecializingType =>
        m_SpecializingType ??
        throw new NotSupportedException("The converter is not associated with a specialized multi-interval type.");

    static Type? TryGetSpecializingType(Type? type)
    {
        for (var t = type; t != null; t = t.BaseType)
        {
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(MultiInterval<>))
                return t.GetGenericArguments()[0];
        }
        return null;
    }
}
