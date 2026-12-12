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

namespace Gapotchenko.FX.Math.Intervals;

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
        return CompareBoundaries(BoundaryDirection.From, interval.From, BoundaryDirection.To, interval.To, comparer) > 0;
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
            CompareBoundaries(BoundaryDirection.From, interval.From, value, comparer) <= 0 &&
            CompareBoundaries(BoundaryDirection.To, interval.To, value, comparer) >= 0;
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
        else if (CompareBoundaries(BoundaryDirection.From, interval.From, value, comparer) > 0)
            return 1; // before the left interval boundary
        else if (CompareBoundaries(BoundaryDirection.To, interval.To, value, comparer) < 0)
            return -1; // past the right interval boundary
        else
            return 0; // contained in the interval
    }

    static int CompareBoundaries<TValue>(
        BoundaryDirection direction,
        in IntervalBoundary<TValue> x, TValue? y,
        IComparer<TValue> comparer)
    {
        return
            (direction, x.Kind) switch
            {
                (_, IntervalBoundaryKind.NegativeInfinity or IntervalBoundaryKind.Empty) => -1,
                (_, IntervalBoundaryKind.Inclusive) => comparer.Compare(x.Value, y),
                (BoundaryDirection.From, IntervalBoundaryKind.Exclusive) => comparer.Compare(x.Value, y) >= 0 ? 1 : -1,
                (BoundaryDirection.To, IntervalBoundaryKind.Exclusive) => comparer.Compare(x.Value, y) <= 0 ? -1 : 1,
                (_, IntervalBoundaryKind.PositiveInfinity) => 1
            };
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
        ValidateComparerCompatibility(comparer, other, otherParamName);

        return
            CompareBoundaries(BoundaryDirection.From, interval.From, BoundaryDirection.To, other.To, comparer) <= 0 &&
            CompareBoundaries(BoundaryDirection.To, interval.To, BoundaryDirection.From, other.From, comparer) >= 0;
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

    static int CompareBoundaries<TValue>(
        BoundaryDirection directionX, in IntervalBoundary<TValue> boundaryX,
        BoundaryDirection directionY, in IntervalBoundary<TValue> boundaryY,
        IComparer<TValue> comparer)
    {
        int c =
            boundaryX.HasValue && boundaryY.HasValue ?
                comparer.Compare(boundaryX.Value, boundaryY.Value) :
                0;

        if (c == 0)
        {
            var orderedKindX = GetOrderedBoundaryKind(directionX, boundaryX.Kind);
            var orderedKindY = GetOrderedBoundaryKind(directionY, boundaryY.Kind);
            c = orderedKindX.CompareTo(orderedKindY);
        }

        return c;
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
        ValidateComparerCompatibility(comparer, other, otherParamName);

        return constructor(
            CompareBoundaries(BoundaryDirection.From, interval.From, BoundaryDirection.From, other.From, comparer) >= 0 ? interval.From : other.From,
            CompareBoundaries(BoundaryDirection.To, interval.To, BoundaryDirection.To, other.To, comparer) <= 0 ? interval.To : other.To);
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
        ValidateComparerCompatibility(comparer, other, otherParamName);

        return constructor(
            CompareBoundaries(BoundaryDirection.From, interval.From, BoundaryDirection.From, other.From, comparer) <= 0 ? interval.From : other.From,
            CompareBoundaries(BoundaryDirection.To, interval.To, BoundaryDirection.To, other.To, comparer) >= 0 ? interval.To : other.To);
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
        ValidateComparerCompatibility(comparer, other, otherParamName);

        return
            CompareBoundaries(BoundaryDirection.From, interval.From, BoundaryDirection.From, other.From, comparer) >= 0 &&
            CompareBoundaries(BoundaryDirection.To, interval.To, BoundaryDirection.To, other.To, comparer) <= 0;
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
        ValidateComparerCompatibility(comparer, other, otherParamName);

        return
            CompareBoundaries(BoundaryDirection.From, interval.From, BoundaryDirection.From, other.From, comparer) <= 0 &&
            CompareBoundaries(BoundaryDirection.To, interval.To, BoundaryDirection.To, other.To, comparer) >= 0;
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
        ValidateComparerCompatibility(comparer, other, otherParamName);

        int cFrom = CompareBoundaries(BoundaryDirection.From, interval.From, BoundaryDirection.From, other.From, comparer);
        if (cFrom < 0)
            return false;

        int cTo = CompareBoundaries(BoundaryDirection.To, interval.To, BoundaryDirection.To, other.To, comparer);
        if (cTo > 0)
            return false;

        return cFrom != 0 || cTo != 0;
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
        ValidateComparerCompatibility(comparer, other, otherParamName);

        int cFrom = CompareBoundaries(BoundaryDirection.From, interval.From, BoundaryDirection.From, other.From, comparer);
        if (cFrom > 0)
            return false;

        int cTo = CompareBoundaries(BoundaryDirection.To, interval.To, BoundaryDirection.To, other.To, comparer);
        if (cTo < 0)
            return false;

        return cFrom != 0 || cTo != 0;
    }

    static void ValidateComparerCompatibility<TOther, TValue>(
        IComparer<TValue> comparer,
        in TOther other,
        [CallerArgumentExpression(nameof(other))] string? paramName = null)
        where TOther : IIntervalOperations<TValue>
    {
        if (!comparer.Equals(other.Comparer))
        {
            throw new ArgumentException(
                "The specified interval uses an incompatible comparer.",
                paramName);
        }
    }

    static OrderedBoundaryKind GetOrderedBoundaryKind(BoundaryDirection direction, IntervalBoundaryKind kind)
    {
        return
            (direction, kind) switch
            {
                (BoundaryDirection.To, IntervalBoundaryKind.Empty) => OrderedBoundaryKind.ToEmpty,
                (_, IntervalBoundaryKind.NegativeInfinity) => OrderedBoundaryKind.NegativeInfinity,
                (BoundaryDirection.To, IntervalBoundaryKind.Exclusive) => OrderedBoundaryKind.ToExclusive,
                (BoundaryDirection.From, IntervalBoundaryKind.Inclusive) => OrderedBoundaryKind.FromInclusive,
                (BoundaryDirection.To, IntervalBoundaryKind.Inclusive) => OrderedBoundaryKind.ToInclusive,
                (BoundaryDirection.From, IntervalBoundaryKind.Exclusive) => OrderedBoundaryKind.FromExclusive,
                (_, IntervalBoundaryKind.PositiveInfinity) => OrderedBoundaryKind.PositiveInfinity,
                (BoundaryDirection.From, IntervalBoundaryKind.Empty) => OrderedBoundaryKind.FromEmpty
            };
    }

    enum BoundaryDirection
    {
        From,
        To
    }

    enum OrderedBoundaryKind
    {
        ToEmpty,
        NegativeInfinity,
        ToExclusive,
        FromInclusive,
        ToInclusive,
        FromExclusive,
        PositiveInfinity,
        FromEmpty
    }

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

    public static bool AreAdjacent<TValue>(
        TValue left,
        TValue right,
        IComparer<TValue> comparer)
    {
        return
            IsAdjacent(left, right, comparer, ValueDomain<TValue>.NextUp) ||
            IsAdjacent(left, right, comparer, ValueDomain<TValue>.NextDown);
    }

    static bool IsAdjacent<TValue>(
        TValue value,
        TValue expectedAdjacent,
        IComparer<TValue> comparer,
        Func<TValue, TValue>? step)
    {
        return
            TryStep(value, comparer, direction: 1, step, out var adjacent) &&
            comparer.Compare(adjacent, expectedAdjacent) == 0;
    }

    static bool TryStep<TValue>(
        TValue value,
        IComparer<TValue> comparer,
        int direction,
        Func<TValue, TValue>? step,
        [MaybeNullWhen(false)] out TValue result)
    {
        if (step is not null)
        {
            result = step(value);
            int c = comparer.Compare(result, value);
            if (direction > 0 ? c > 0 : c < 0)
                return true;
        }

        result = default;
        return false;
    }

    static class ValueDomain<T>
    {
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
}
