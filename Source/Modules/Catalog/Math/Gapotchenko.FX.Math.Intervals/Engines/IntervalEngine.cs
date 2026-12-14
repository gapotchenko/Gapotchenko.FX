// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2022

using Gapotchenko.FX.Math.Intervals.Properties;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;

namespace Gapotchenko.FX.Math.Intervals.Engines;

static class IntervalEngine
{
    /// <exception cref="ArgumentException">If one interval boundary is empty, another should be empty too.</exception>
    [StackTraceHidden]
    public static void ValidateBoundaryArguments<T>(
        in IntervalBoundary<T> from,
        in IntervalBoundary<T> to,
        [CallerArgumentExpression(nameof(from))] string? fromParamName = null,
        [CallerArgumentExpression(nameof(to))] string? toParamName = null)
    {
        var (message, paramName) = VerifyBoundaries(from, to, true, fromParamName, toParamName);
        if (message != null)
            throw new ArgumentException(message, paramName);
    }

    public static (string? Message, string? ParamName) VerifyBoundaries<T>(
        in IntervalBoundary<T> left,
        in IntervalBoundary<T> right,
        bool message,
        [CallerArgumentExpression(nameof(left))] string? leftParamName = null,
        [CallerArgumentExpression(nameof(right))] string? rightParamName = null)
    {
        // Presence mismatch.
        if (left.Kind is IntervalBoundaryKind.Empty != right.Kind is IntervalBoundaryKind.Empty)
            return (message ? Resources.OneEmptyBoundaryRequiresAnother : string.Empty, null);

        // Infinity sign violation.
        if (left.Kind is IntervalBoundaryKind.PositiveInfinity)
            return (message ? "The left interval boundary cannot be a positive infinity." : string.Empty, leftParamName);
        if (right.Kind is IntervalBoundaryKind.NegativeInfinity)
            return (message ? "The right interval boundary cannot be a negative infinity." : string.Empty, rightParamName);

        // No errors.
        return (null, null);
    }

    public static bool DoesEmptyBoundaryMatchAnother<T>(in IntervalBoundary<T> from, in IntervalBoundary<T> to)
    {
        return from.Kind is IntervalBoundaryKind.Empty == to.Kind is IntervalBoundaryKind.Empty;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsBounded<TInterval, TValue>(in TInterval interval) where TInterval : IIntervalModel<TValue>
    {
        return
            !interval.From.IsInfinity &&
            !interval.To.IsInfinity;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsHalfBounded<TInterval, TValue>(in TInterval interval) where TInterval : IIntervalModel<TValue>
    {
        return
            interval.From.IsInfinity ^
            interval.To.IsInfinity;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsOpen<TInterval, TValue>(in TInterval interval) where TInterval : IIntervalModel<TValue>
    {
        return
            interval.From.Kind == IntervalBoundaryKind.Exclusive &&
            interval.To.Kind == IntervalBoundaryKind.Exclusive;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsClosed<TInterval, TValue>(in TInterval interval) where TInterval : IIntervalModel<TValue>
    {
        return
            interval.From.Kind != IntervalBoundaryKind.Exclusive &&
            interval.To.Kind != IntervalBoundaryKind.Exclusive;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsHalfOpen<TInterval, TValue>(in TInterval interval) where TInterval : IIntervalModel<TValue>
    {
        return
            interval.From.Kind == IntervalBoundaryKind.Exclusive ^
            interval.To.Kind == IntervalBoundaryKind.Exclusive;
    }

    public delegate TInterval Constructor<out TInterval, TValue>(
        in IntervalBoundary<TValue> from,
        in IntervalBoundary<TValue> to)
        where TInterval : IIntervalModel<TValue>;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TInterval Interior<TInterval, TValue>(in TInterval interval, Constructor<TInterval, TValue> constructor)
        where TInterval : IIntervalModel<TValue>
    {
        return IsOpen<TInterval, TValue>(interval) ?
            interval :
            WithInclusivity(interval, false, constructor);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TInterval Enclosure<TInterval, TValue>(in TInterval interval, Constructor<TInterval, TValue> constructor)
        where TInterval : IIntervalModel<TValue>
    {
        return IsClosed<TInterval, TValue>(interval) ?
            interval :
            WithInclusivity(interval, true, constructor);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static TInterval WithInclusivity<TInterval, TValue>(
        in TInterval interval,
        bool inclusive,
        Constructor<TInterval, TValue> constructor)
        where TInterval : IIntervalModel<TValue>
    {
        return constructor(
            WithBoundaryInclusivity(interval.From, inclusive),
            WithBoundaryInclusivity(interval.To, inclusive));

        static IntervalBoundary<TValue> WithBoundaryInclusivity(IntervalBoundary<TValue> boundary, bool inclusive)
        {
            if (!boundary.HasValue)
                return boundary;
            else if (inclusive)
                return IntervalBoundary.Inclusive(boundary.Value);
            else
                return IntervalBoundary.Exclusive(boundary.Value);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsEmpty<TInterval, TValue>(in TInterval interval, IComparer<TValue> comparer)
        where TInterval : IIntervalModel<TValue>
    {
        return IntervalBoundaryEngine.CompareBoundaries(interval.From, interval.To, comparer) > 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsInfinite<TInterval, TValue>(in TInterval interval)
        where TInterval : IIntervalModel<TValue>
    {
        return
            interval.From.Kind == IntervalBoundaryKind.NegativeInfinity &&
            interval.To.Kind == IntervalBoundaryKind.PositiveInfinity;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsDegenerate<TInterval, TValue>(in TInterval interval, IComparer<TValue> comparer)
        where TInterval : IIntervalModel<TValue>
    {
        return
            interval.From.Kind == IntervalBoundaryKind.Inclusive &&
            interval.To.Kind == IntervalBoundaryKind.Inclusive &&
            comparer.Compare(interval.From.Value, interval.To.Value) == 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Contains<TInterval, TValue>(in TInterval interval, TValue value, IComparer<TValue> comparer)
        where TInterval : IIntervalModel<TValue>
    {
        return
            IntervalBoundaryEngine.CompareFromBoundaries(interval.From, value, comparer) <= 0 &&
            IntervalBoundaryEngine.CompareToBoundaries(interval.To, value, comparer) >= 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool ContainsUntyped<TInterval, TValue>(in TInterval interval, object? value)
        where TInterval : IIntervalSet<TValue> =>
        value is TValue typedValue
            ? interval.Contains(typedValue)
            : value is null && default(TValue) is null && interval.Contains(default!);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int CompareTo<TInterval, TValue>(in TInterval interval, TValue? value, IComparer<TValue> comparer)
        where TInterval : IIntervalModel<TValue>
    {
        if (IsEmpty(interval, comparer))
            return 0; // undefined relation, result by convention
        else if (IntervalBoundaryEngine.CompareFromBoundaries(interval.From, value, comparer) > 0)
            return 1; // before the left interval boundary
        else if (IntervalBoundaryEngine.CompareToBoundaries(interval.To, value, comparer) < 0)
            return -1; // past the right interval boundary
        else
            return 0; // contained in the interval
    }

    public static int CompareBounds<TInterval, TOther, TValue>(
        in TInterval interval,
        in TOther other,
        IComparer<TValue> comparer)
        where TInterval : IIntervalModel<TValue>
        where TOther : IIntervalModel<TValue>
    {
        int c = IntervalBoundaryEngine.CompareFromBoundaries(interval.From, other.From, comparer);
        return c != 0 ? c : IntervalBoundaryEngine.CompareToBoundaries(interval.To, other.To, comparer);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Overlaps<TInterval, TOther, TValue>(
        in TInterval interval,
        in TOther other,
        IComparer<TValue> comparer,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TInterval : IIntervalModel<TValue>
        where TOther : IIntervalOperations<TValue>
    {
        ValidateComparerCompatibility(other, comparer, otherParamName);

        return IntervalsOverlap(interval, other, comparer);
    }

    public static bool IntervalsOverlap<TInterval, TOther, TValue>(
        in TInterval x,
        in TOther y,
        IComparer<TValue> comparer)
        where TInterval : IIntervalModel<TValue>
        where TOther : IIntervalModel<TValue>
    {
        return
            IntervalBoundaryEngine.CompareBoundaries(x.From, y.To, comparer) <= 0 &&
            IntervalBoundaryEngine.CompareReverseBoundaries(x.To, y.From, comparer) >= 0;
    }

    public static bool IntervalsEqual<TInterval, TOther, TValue>(in TInterval x, in TOther? y, IComparer<TValue> comparer)
        where TInterval : IIntervalModel<TValue>
        where TOther : IIntervalModel<TValue>
    {
        return
            y is not null &&
            (IsEmpty(x, comparer) && IsEmpty(y, comparer) ||
            x.From.Equals(y.From, comparer) && x.To.Equals(y.To, comparer));
    }

    public static int GetIntervalHashCode<TInterval, TValue>(in TInterval interval, IEqualityComparer<TValue>? comparer)
        where TInterval : IInterval<TValue>
    {
        if (interval.IsEmpty)
        {
            return 0;
        }
        else
        {
            return HashCode.Combine(
                interval.From.GetHashCode(comparer),
                interval.To.GetHashCode(comparer));
        }
    }

    public static int GetIntervalHashCode<TInterval, TValue>(in TInterval interval, IComparer<TValue> comparer)
        where TInterval : IInterval<TValue>
    {
        if (comparer is IEqualityComparer<TValue> equalityComparer)
            return GetIntervalHashCode(interval, equalityComparer);
        else if (Comparer<TValue>.Default.Equals(comparer))
            return GetIntervalHashCode(interval, (IEqualityComparer<TValue>?)null);
        else
            return 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TInterval Intersect<TInterval, TOther, TValue>(
        in TInterval interval,
        in TOther other,
        IComparer<TValue> comparer,
        Constructor<TInterval, TValue> constructor,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TInterval : IIntervalModel<TValue>
        where TOther : IIntervalOperations<TValue>
    {
        ValidateComparerCompatibility(other, comparer, otherParamName);

        return constructor(
            IntervalBoundaryEngine.MaxFromBoundary(interval.From, other.From, comparer),
            IntervalBoundaryEngine.MinToBoundary(interval.To, other.To, comparer));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TInterval Hull<TInterval, TOther, TValue>(
        in TInterval interval,
        in TOther other,
        IComparer<TValue> comparer,
        Constructor<TInterval, TValue> constructor,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TInterval : IIntervalModel<TValue>
        where TOther : IIntervalOperations<TValue>
    {
        ValidateComparerCompatibility(other, comparer, otherParamName);

        return constructor(
            IntervalBoundaryEngine.MinFromBoundary(interval.From, other.From, comparer),
            IntervalBoundaryEngine.MaxToBoundary(interval.To, other.To, comparer));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsSubintervalOf<TInterval, TOther, TValue>(
        in TInterval interval,
        in TOther other,
        IComparer<TValue> comparer,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TInterval : IIntervalModel<TValue>
        where TOther : IIntervalOperations<TValue>
    {
        ValidateComparerCompatibility(other, comparer, otherParamName);

        return IsSubintervalOfCore(interval, other, comparer);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsSuperintervalOf<TInterval, TOther, TValue>(
        in TInterval interval,
        in TOther other,
        IComparer<TValue> comparer,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TInterval : IIntervalModel<TValue>
        where TOther : IIntervalOperations<TValue>
    {
        ValidateComparerCompatibility(other, comparer, otherParamName);

        return IsSubintervalOfCore(other, interval, comparer);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsProperSubintervalOf<TInterval, TOther, TValue>(
        in TInterval interval,
        in TOther other,
        IComparer<TValue> comparer,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TInterval : IIntervalModel<TValue>
        where TOther : IIntervalOperations<TValue>
    {
        ValidateComparerCompatibility(other, comparer, otherParamName);

        return IsProperSubintervalOfCore(interval, other, comparer);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool IsProperSuperintervalOf<TInterval, TOther, TValue>(
        in TInterval interval,
        in TOther other,
        IComparer<TValue> comparer,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TInterval : IIntervalModel<TValue>
        where TOther : IIntervalOperations<TValue>
    {
        ValidateComparerCompatibility(other, comparer, otherParamName);

        return IsProperSubintervalOfCore(other, interval, comparer);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static bool IsSubintervalOfCore<TInterval, TOther, TValue>(
        in TInterval interval,
        in TOther other,
        IComparer<TValue> comparer)
        where TInterval : IIntervalModel<TValue>
        where TOther : IIntervalModel<TValue>
    {
        return
            IntervalBoundaryEngine.CompareFromBoundaries(interval.From, other.From, comparer) >= 0 &&
            IntervalBoundaryEngine.CompareToBoundaries(interval.To, other.To, comparer) <= 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static bool IsProperSubintervalOfCore<TInterval, TOther, TValue>(
        in TInterval interval,
        in TOther other,
        IComparer<TValue> comparer)
        where TInterval : IIntervalModel<TValue>
        where TOther : IIntervalModel<TValue>
    {
        int cFrom = IntervalBoundaryEngine.CompareFromBoundaries(interval.From, other.From, comparer);
        if (cFrom < 0)
            return false;

        int cTo = IntervalBoundaryEngine.CompareToBoundaries(interval.To, other.To, comparer);
        if (cTo > 0)
            return false;

        return cFrom != 0 || cTo != 0;
    }

    public static void ValidateComparerCompatibility<TOther, TValue>(
        in TOther other,
        IComparer<TValue> comparer,
        [CallerArgumentExpression(nameof(other))] string? paramName = null)
        where TOther : IIntervalSet<TValue>
    {
        if (!comparer.Equals(other.Comparer))
        {
            throw new ArgumentException(
                "The specified interval uses an incompatible comparer.",
                paramName);
        }
    }

    #region Formatting

    public static string ToString<TInterval, TValue>(in TInterval interval, string? format, IFormatProvider? formatProvider)
        where TInterval : IIntervalOperations<TValue>
    {
        return
            format switch
            {
                "G" or "" or null => ToString<TInterval, TValue>(interval, formatProvider),
                "U" => ToStringCore<TInterval, TValue>(interval, "∅", "∞", formatProvider),
                _ => throw new FormatException()
            };
    }

    public static string ToString<TInterval, TValue>(in TInterval interval, IFormatProvider? formatProvider = null)
        where TInterval : IIntervalOperations<TValue>
    {
        return ToStringCore<TInterval, TValue>(interval, "{}", "inf", formatProvider);
    }

    static string ToStringCore<TInterval, TValue>(in TInterval interval, string emptySymbol, string infinitySymbol, IFormatProvider? formatProvider)
        where TInterval : IIntervalOperations<TValue>
    {
        if (interval.IsEmpty)
            return emptySymbol;

        var sb = new StringBuilder();

        if (interval.From.Kind == IntervalBoundaryKind.Inclusive)
            sb.Append('[');
        else
            sb.Append('(');

        AppendBoundary(sb, interval.From, emptySymbol, infinitySymbol, formatProvider);
        int delimiterIndex = sb.Length;
        sb.Append(',');
        AppendBoundary(sb, interval.To, emptySymbol, infinitySymbol, formatProvider);

        for (int i = 1, n = sb.Length; i < n; ++i)
        {
            if (sb[i] == ',' && i != delimiterIndex)
            {
                // One of the interval bounds has ',' character in its string representation.
                // Change the interval delimiter to ';' to avoid semantic clashing.
                sb[delimiterIndex] = ';';
                break;
            }
        }

        if (interval.To.Kind == IntervalBoundaryKind.Inclusive)
            sb.Append(']');
        else
            sb.Append(')');

        return sb.ToString();
    }

    public static string ToString<T>(in IntervalBoundary<T> boundary, string? format, IFormatProvider? formatProvider)
    {
        return
            format switch
            {
                "G" or "" or null => ToStringCore(boundary, "{}", "inf", formatProvider),
                "U" => ToStringCore(boundary, "∅", "∞", formatProvider),
                _ => throw new FormatException()
            };
    }

    static string ToStringCore<T>(in IntervalBoundary<T> boundary, string emptySymbol, string infinitySymbol, IFormatProvider? formatProvider)
    {
        var sb = new StringBuilder();
        AppendBoundary(sb, boundary, emptySymbol, infinitySymbol, formatProvider);

        string? description = boundary.Kind switch
        {
            IntervalBoundaryKind.Inclusive => "inclusive",
            IntervalBoundaryKind.Exclusive => "exclusive",
            _ => null
        };

        if (description != null)
            sb.AppendFormat(" ({0})", description);

        return sb.ToString();
    }

    static void AppendBoundary<T>(
        StringBuilder sb,
        in IntervalBoundary<T> boundary,
        string emptySymbol,
        string infinitySymbol,
        IFormatProvider? formatProvider)
    {
        switch (boundary.Kind)
        {
            case IntervalBoundaryKind.Empty:
                sb.Append(emptySymbol); // ∅
                break;

            case IntervalBoundaryKind.NegativeInfinity:
                sb.Append('-').Append(infinitySymbol); // -∞
                break;

            case IntervalBoundaryKind.PositiveInfinity:
                sb.Append(infinitySymbol); // ∞
                break;

            default:
                var value = boundary.Value;
                if (formatProvider is not null && value is IFormattable formattableValue)
                    sb.Append(formattableValue.ToString(null, formatProvider));
                else
                    sb.Append(value?.ToString());
                break;
        }
    }

    #endregion

    public static Optional<TValue> Clamp<TValue, TInterval>(
        in TInterval interval,
        TValue value,
        Func<TValue, TValue> nextUp,
        Func<TValue, TValue> nextDown)
        where TInterval : IInterval<TValue>
    {
        if (interval.IsInfinite)
            return value;
        if (interval.IsEmpty)
            return default;

        var comparer = interval.Comparer;
        var allowedMinimum = Optional.None<TValue>();

        switch (interval.From.Kind)
        {
            case IntervalBoundaryKind.Inclusive:
                {
                    var limit = interval.From.Value;
                    if (comparer.Compare(value, limit) < 0)
                        value = limit;
                }
                break;

            case IntervalBoundaryKind.Exclusive:
                {
                    var limit = interval.From.Value;
                    if (!TryStep(limit, comparer, direction: 1, nextUp, out var upperValue))
                    {
                        // Overflow/stall.
                        // Convergence is impossible.
                        return default;
                    }

                    allowedMinimum = upperValue;
                    if (comparer.Compare(value, limit) <= 0)
                        value = allowedMinimum.Value;
                }
                break;
        }

        switch (interval.To.Kind)
        {
            case IntervalBoundaryKind.Inclusive:
                {
                    var limit = interval.To.Value;
                    if (comparer.Compare(value, limit) > 0)
                        value = limit;
                }
                break;

            case IntervalBoundaryKind.Exclusive:
                {
                    var limit = interval.To.Value;
                    if (comparer.Compare(value, limit) >= 0)
                    {
                        if (!TryStep(limit, comparer, direction: -1, nextDown, out var lowerValue))
                        {
                            // Underflow/stall.
                            // Convergence is impossible.
                            return default;
                        }
                        value = lowerValue;

                        if (allowedMinimum.HasValue && comparer.Compare(value, allowedMinimum.Value) < 0)
                        {
                            // Convergence is impossible.
                            // The clamped value cannot be represented by the TValue type.
                            return default;
                        }
                    }
                }
                break;
        }

        return value;
    }

    #region Adjacency

    public static bool HasDiscreteOrder<T>(IComparer<T> comparer) =>
        ValueDomain<T>.IsDiscrete && FX.Empty.Nullify(comparer) is null;

    // Wider domains cannot be covered by a collection of individual points.
    public static int GetDiscreteDomainSize<T>() =>
        Unsafe.SizeOf<T>() switch
        {
            1 => 1 << 8,
            2 => 1 << 16,
            _ => -1
        };

    public static bool TryStepDiscrete<T>(
        T value,
        IComparer<T> comparer,
        bool forward,
        [MaybeNullWhen(false)] out T result) =>
        TryStep(
            value,
            comparer,
            forward ? 1 : -1,
            forward ? ValueDomain<T>.NextUp : ValueDomain<T>.NextDown,
            out result);

    public static bool AreAdjacent<TValue>(
        in TValue left,
        in TValue right,
        IComparer<TValue> comparer)
    {
        return
            HasDiscreteOrder(comparer) &&
            TryStepDiscrete(left, comparer, forward: true, out var adjacent) &&
            comparer.Compare(adjacent, right) == 0;
    }

    static bool TryStep<TValue>(
        in TValue value,
        IComparer<TValue> comparer,
        int direction,
        Func<TValue, TValue>? stepFunc,
        [MaybeNullWhen(false)] out TValue result)
    {
        if (stepFunc is not null)
        {
            result = stepFunc(value);
            int c = comparer.Compare(result, value);
            if (direction > 0 ? c > 0 : c < 0)
                return true;
        }

        result = default;
        return false;
    }

    static class ValueDomain<T>
    {
        public static bool IsDiscrete { get; } =
            Type.GetTypeCode(typeof(T)) is
                TypeCode.SByte or TypeCode.Byte or TypeCode.Int16 or TypeCode.UInt16 or
                TypeCode.Int32 or TypeCode.UInt32 or TypeCode.Int64 or TypeCode.UInt64 or TypeCode.Char;

        public static Func<T, T>? NextUp { get; } = CreateNextUp();

        public static Func<T, T>? NextDown { get; } = CreateNextDown();

        static Func<T, T>? CreateNextUp()
        {
            var type = typeof(T);
            bool reinterpret = type.IsEnum;

            return Type.GetTypeCode(type) switch
            {
                TypeCode.SByte => Specialize<sbyte>(static x => (sbyte)(x + 1), reinterpret),
                TypeCode.Byte => Specialize<byte>(static x => (byte)(x + 1), reinterpret),
                TypeCode.Int16 => Specialize<short>(static x => (short)(x + 1), reinterpret),
                TypeCode.UInt16 => Specialize<ushort>(static x => (ushort)(x + 1), reinterpret),
                TypeCode.Int32 => Specialize<int>(static x => x + 1, reinterpret),
                TypeCode.UInt32 => Specialize<uint>(static x => x + 1, reinterpret),
                TypeCode.Int64 => Specialize<long>(static x => x + 1, reinterpret),
                TypeCode.UInt64 => Specialize<ulong>(static x => x + 1, reinterpret),
                TypeCode.Char => Specialize<char>(static x => (char)(x + 1)),
                TypeCode.Single => Specialize<float>(System.MathF.BitIncrement),
                TypeCode.Double => Specialize<double>(System.Math.BitIncrement),
                _ => null
            };
        }

        static Func<T, T>? CreateNextDown()
        {
            var type = typeof(T);
            bool reinterpret = type.IsEnum;

            return Type.GetTypeCode(type) switch
            {
                TypeCode.SByte => Specialize<sbyte>(static x => (sbyte)(x - 1), reinterpret),
                TypeCode.Byte => Specialize<byte>(static x => (byte)(x - 1), reinterpret),
                TypeCode.Int16 => Specialize<short>(static x => (short)(x - 1), reinterpret),
                TypeCode.UInt16 => Specialize<ushort>(static x => (ushort)(x - 1), reinterpret),
                TypeCode.Int32 => Specialize<int>(static x => x - 1, reinterpret),
                TypeCode.UInt32 => Specialize<uint>(static x => x - 1, reinterpret),
                TypeCode.Int64 => Specialize<long>(static x => x - 1, reinterpret),
                TypeCode.UInt64 => Specialize<ulong>(static x => x - 1, reinterpret),
                TypeCode.Char => Specialize<char>(static x => (char)(x - 1)),
                TypeCode.Single => Specialize<float>(System.MathF.BitDecrement),
                TypeCode.Double => Specialize<double>(System.Math.BitDecrement),
                _ => null
            };
        }

        static Func<T, T> Specialize<TSpecific>(
            Func<TSpecific, TSpecific> operation,
            bool reinterpret = false)
        {
            if (!reinterpret)
                return (Func<T, T>)(object)operation;

            return value =>
            {
                var specificValue = Unsafe.As<T, TSpecific>(ref value);
                specificValue = operation(specificValue);
                return Unsafe.As<TSpecific, T>(ref specificValue);
            };
        }
    }

    #endregion
}
