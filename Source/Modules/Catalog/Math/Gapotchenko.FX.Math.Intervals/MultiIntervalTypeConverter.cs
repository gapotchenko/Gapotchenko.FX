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
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
    {
        return
            sourceType == typeof(string) ||
            base.CanConvertFrom(context, sourceType);
    }

    /// <inheritdoc/>
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        return
            value switch
            {
                string s => Parse(GetSpecializingType(context), s, culture),
                _ => base.ConvertFrom(context, culture, value)
            };

        static object? Parse(Type specializingType, string s, IFormatProvider? provider) =>
            GetParseMethod(specializingType).Invoke(null, [s, provider, null]);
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
        if (destinationType == typeof(InstanceDescriptor) &&
            TryGetSpecializingType(context?.PropertyDescriptor?.PropertyType ?? value?.GetType()) is { } specializingType)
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

    static Type GetSpecializingType(ITypeDescriptorContext? context)
    {
        return
            TryGetSpecializingType(context?.PropertyDescriptor?.PropertyType) ??
            throw new NotSupportedException("No suitable destination type is specified by the context.");
    }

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
