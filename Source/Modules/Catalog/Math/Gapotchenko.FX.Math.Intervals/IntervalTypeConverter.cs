// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Math.Intervals.Properties;
using Gapotchenko.FX.Math.Intervals.Utils;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;

using static Gapotchenko.FX.Math.Intervals.Utils.ReflectionHelper;

namespace Gapotchenko.FX.Math.Intervals;

/// <summary>
/// Provides a type converter to convert <see cref="Interval{T}"/> objects to and from other representations.
/// </summary>
public class IntervalTypeConverter : IntervalTypeConverterBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="IntervalTypeConverter"/> class.
    /// </summary>
    public IntervalTypeConverter() :
        base(typeof(Interval<>), typeof(ValueInterval<>), null)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="IntervalTypeConverter"/> class for the specified type.
    /// </summary>
    /// <param name="type">
    /// The type to convert, such as <see cref="Interval{T}"/> of <see cref="int"/>.
    /// Conversion from a string is supported only when the type is a specialization of <see cref="Interval{T}"/>.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <see langword="null"/>.</exception>
    public IntervalTypeConverter(Type type) :
        base(typeof(Interval<>), typeof(ValueInterval<>), type ?? throw new ArgumentNullException(nameof(type)))
    {
    }

    private protected sealed override object Parse(Type specializingType, string s, IFormatProvider? provider)
    {
        MethodInfo parseMethodDefinition = (MethodOf<Func<string, IFormatProvider, IComparer<Unit>, Interval<Unit>>>)Interval.Parse;
        parseMethodDefinition = parseMethodDefinition.GetGenericMethodDefinition();
        var parseMethod = parseMethodDefinition.MakeGenericMethod(specializingType);
        return parseMethod.InvokeUnwrapped(null, [s, provider, null])!;
    }

    private protected sealed override MethodInfo GetFactoryMethod(IntervalBoundaryKind from, IntervalBoundaryKind to)
    {
        var method =
            (from, to) switch
            {
                (IntervalBoundaryKind.Inclusive, IntervalBoundaryKind.Inclusive) => (MethodOf<Func<Unit, Unit, IComparer<Unit>, Interval<Unit>>>)Interval.Inclusive,
                (IntervalBoundaryKind.Exclusive, IntervalBoundaryKind.Exclusive) => (MethodOf<Func<Unit, Unit, IComparer<Unit>, Interval<Unit>>>)Interval.Exclusive,
                (IntervalBoundaryKind.Inclusive, IntervalBoundaryKind.Exclusive) => (MethodOf<Func<Unit, Unit, IComparer<Unit>, Interval<Unit>>>)Interval.InclusiveExclusive,
                (IntervalBoundaryKind.Exclusive, IntervalBoundaryKind.Inclusive) => (MethodOf<Func<Unit, Unit, IComparer<Unit>, Interval<Unit>>>)Interval.ExclusiveInclusive,
                (IntervalBoundaryKind.NegativeInfinity, IntervalBoundaryKind.PositiveInfinity) => MethodOf(() => Interval.Infinite<Unit>()),
                (IntervalBoundaryKind.Inclusive, IntervalBoundaryKind.PositiveInfinity) => (MethodOf<Func<Unit, IComparer<Unit>, Interval<Unit>>>)Interval.FromInclusive,
                (IntervalBoundaryKind.Exclusive, IntervalBoundaryKind.PositiveInfinity) => (MethodOf<Func<Unit, IComparer<Unit>, Interval<Unit>>>)Interval.FromExclusive,
                (IntervalBoundaryKind.NegativeInfinity, IntervalBoundaryKind.Inclusive) => (MethodOf<Func<Unit, IComparer<Unit>, Interval<Unit>>>)Interval.ToInclusive,
                (IntervalBoundaryKind.NegativeInfinity, IntervalBoundaryKind.Exclusive) => (MethodOf<Func<Unit, IComparer<Unit>, Interval<Unit>>>)Interval.ToExclusive,
                (IntervalBoundaryKind.Empty, IntervalBoundaryKind.Empty) => MethodOf(() => Interval.Empty<Unit>()),
                _ => throw new NotSupportedException(Resources.UnsupportedBoundaryKindCombination)
            };
        return method.GetGenericMethodDefinition();
    }
}

/// <summary>
/// Provides a type converter to convert <see cref="ValueInterval{T}"/> objects to and from other representations.
/// </summary>
public class ValueIntervalTypeConverter : IntervalTypeConverterBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ValueIntervalTypeConverter"/> class.
    /// </summary>
    public ValueIntervalTypeConverter() :
        base(typeof(ValueInterval<>), typeof(Interval<>), null)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ValueIntervalTypeConverter"/> class for the specified type.
    /// </summary>
    /// <param name="type">
    /// The type to convert, such as <see cref="ValueInterval{T}"/> of <see cref="int"/>.
    /// Conversion from a string is supported only when the type is a specialization of <see cref="ValueInterval{T}"/>.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <see langword="null"/>.</exception>
    public ValueIntervalTypeConverter(Type type) :
        base(typeof(ValueInterval<>), typeof(Interval<>), type ?? throw new ArgumentNullException(nameof(type)))
    {
    }

    private protected sealed override object Parse(Type specializingType, string s, IFormatProvider? provider)
    {
        // ValueInterval.Parse accepts a span, which cannot be passed through reflection.
        var parseMethodDefinition = MethodOf(() => ParseString<Unit>(string.Empty, null));
        parseMethodDefinition = parseMethodDefinition.GetGenericMethodDefinition();
        var parseMethod = parseMethodDefinition.MakeGenericMethod(specializingType);
        return parseMethod.InvokeUnwrapped(null, [s, provider])!;
    }

    static ValueInterval<T> ParseString<T>(string s, IFormatProvider? provider) => ValueInterval.Parse<T>(s, provider);

    private protected sealed override MethodInfo GetFactoryMethod(IntervalBoundaryKind from, IntervalBoundaryKind to)
    {
        var method =
            (from, to) switch
            {
                (IntervalBoundaryKind.Inclusive, IntervalBoundaryKind.Inclusive) => (MethodOf<Func<Unit, Unit, ValueInterval<Unit>>>)ValueInterval.Inclusive,
                (IntervalBoundaryKind.Exclusive, IntervalBoundaryKind.Exclusive) => (MethodOf<Func<Unit, Unit, ValueInterval<Unit>>>)ValueInterval.Exclusive,
                (IntervalBoundaryKind.Inclusive, IntervalBoundaryKind.Exclusive) => (MethodOf<Func<Unit, Unit, ValueInterval<Unit>>>)ValueInterval.InclusiveExclusive,
                (IntervalBoundaryKind.Exclusive, IntervalBoundaryKind.Inclusive) => (MethodOf<Func<Unit, Unit, ValueInterval<Unit>>>)ValueInterval.ExclusiveInclusive,
                (IntervalBoundaryKind.NegativeInfinity, IntervalBoundaryKind.PositiveInfinity) => MethodOf(() => ValueInterval.Infinite<Unit>()),
                (IntervalBoundaryKind.Inclusive, IntervalBoundaryKind.PositiveInfinity) => (MethodOf<Func<Unit, ValueInterval<Unit>>>)ValueInterval.FromInclusive,
                (IntervalBoundaryKind.Exclusive, IntervalBoundaryKind.PositiveInfinity) => (MethodOf<Func<Unit, ValueInterval<Unit>>>)ValueInterval.FromExclusive,
                (IntervalBoundaryKind.NegativeInfinity, IntervalBoundaryKind.Inclusive) => (MethodOf<Func<Unit, ValueInterval<Unit>>>)ValueInterval.ToInclusive,
                (IntervalBoundaryKind.NegativeInfinity, IntervalBoundaryKind.Exclusive) => (MethodOf<Func<Unit, ValueInterval<Unit>>>)ValueInterval.ToExclusive,
                (IntervalBoundaryKind.Empty, IntervalBoundaryKind.Empty) => MethodOf(() => ValueInterval.Empty<Unit>()),
                _ => throw new NotSupportedException(Resources.UnsupportedBoundaryKindCombination)
            };
        return method.GetGenericMethodDefinition();
    }
}

/// <summary>
/// This is an infrastructure type that should never be used by user code.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public abstract class IntervalTypeConverterBase : TypeConverter
{
    private protected IntervalTypeConverterBase(Type intervalType, Type convertibleIntervalType, Type? type)
    {
        m_IntervalType = intervalType;
        m_ConvertibleIntervalType = convertibleIntervalType;

        // The type descriptor passes the type that a converter is created for.
        // An unrelated type, such as that of a property declared as object, leaves the specialization unknown.
        m_SpecializingType = TryGetSpecializingType(type);
    }

    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType)
    {
        return
            sourceType == typeof(string) ||
            IsConvertibleType(sourceType) && IsSpecializationCompatible(sourceType) ||
            base.CanConvertFrom(context, sourceType);
    }

    /// <inheritdoc/>
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        // An empty string is the base type converter's representation of null.
        if (IsNullable && value is string { Length: 0 })
            return null;

        if (value is IIntervalTypeConvertible interval)
        {
            var sourceType = interval.GetType();
            if (IsConvertibleType(sourceType) && IsSpecializationCompatible(sourceType))
            {
                var destinationType = m_IntervalType.MakeGenericType(sourceType.GetGenericArguments()[0]);
                return interval.ConvertTo(destinationType);
            }
        }

        return
            value switch
            {
                string s => Parse(SpecializingType, s, culture),
                _ => base.ConvertFrom(context, culture, value)
            };
    }

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
    {
        if (destinationType is not null)
        {
            if (destinationType == typeof(InstanceDescriptor) ||
                IsConvertibleType(destinationType) && IsSpecializationCompatible(destinationType))
            {
                return true;
            }
        }

        return base.CanConvertTo(context, destinationType);
    }

    /// <inheritdoc/>
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        if (value is null && IsNullable && destinationType == typeof(InstanceDescriptor))
        {
            // A descriptor without a member produces null.
            return new InstanceDescriptor(null, null);
        }

        if (value is IInterval interval)
        {
            if (value is IIntervalTypeConvertible convertibleInterval &&
                IsCompatibleType(interval.GetType()) &&
                IsConvertibleType(destinationType) &&
                HaveSameSpecialization(interval.GetType(), destinationType))
            {
                return convertibleInterval.ConvertTo(destinationType);
            }

            if (destinationType == typeof(InstanceDescriptor))
            {
                var method = GetFactoryMethod(interval.From.Kind, interval.To.Kind);

                var parameters = method.GetParameters();
                bool hasComparer =
                    parameters is [.., var last] &&
                    last.ParameterType is { IsGenericType: true } pt &&
                    pt.GetGenericTypeDefinition() == typeof(IComparer<>);

                var arguments = new List<object?>(3);
                switch (parameters.Length - (hasComparer ? 1 : 0))
                {
                    case 0:
                        break;
                    case 1:
                        arguments.Add(interval.From.HasValue ? interval.From.Value : interval.To.Value);
                        break;
                    case 2:
                        arguments.Add(interval.From.Value);
                        arguments.Add(interval.To.Value);
                        break;
                    default:
                        throw new NotSupportedException("Cannot construct interval method arguments.");
                }
                if (hasComparer)
                    arguments.Add(null);

                method = method.MakeGenericMethod(TryGetSpecializingType(interval.GetType()) ?? SpecializingType);

                return new InstanceDescriptor(method, arguments);
            }
        }

        return base.ConvertTo(context, culture, value, destinationType);
    }

    Type SpecializingType =>
        m_SpecializingType ??
        throw new NotSupportedException("The converter is not associated with a specialized interval type.");

    bool IsNullable => !m_IntervalType.IsValueType;

    Type? TryGetSpecializingType(Type? type)
    {
        // Interval types cannot be derived from:
        // Interval<T> is sealed and ValueInterval<T> is a struct.
        return type is not null && IsCompatibleType(type)
            ? type.GetGenericArguments()[0]
            : null;
    }

    bool IsCompatibleType(Type type)
    {
        return type.IsGenericType && type.GetGenericTypeDefinition() == m_IntervalType;
    }

    bool IsConvertibleType(Type type)
    {
        return type.IsGenericType && type.GetGenericTypeDefinition() == m_ConvertibleIntervalType;
    }

    bool IsSpecializationCompatible(Type type) =>
        m_SpecializingType is null || m_SpecializingType == type.GetGenericArguments()[0];

    static bool HaveSameSpecialization(Type x, Type y) =>
        x.GetGenericArguments()[0] == y.GetGenericArguments()[0];

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    readonly Type m_IntervalType;

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    readonly Type m_ConvertibleIntervalType;

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    readonly Type? m_SpecializingType;

    private protected abstract object Parse(Type specializingType, string s, IFormatProvider? provider);

    private protected abstract MethodInfo GetFactoryMethod(IntervalBoundaryKind from, IntervalBoundaryKind to);
}
