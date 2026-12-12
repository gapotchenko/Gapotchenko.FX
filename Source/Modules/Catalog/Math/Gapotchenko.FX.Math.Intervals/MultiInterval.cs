// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Linq;

namespace Gapotchenko.FX.Math.Intervals;

static class MultiIntervalBackends
{
    public static class Reference<T>
    {
        public static MultiIntervalBackend<T, Interval<T>> Instance { get; } =
            new(static (from, to, comparer) => new(from, to, comparer));
    }

    public static class Value<T>
        where T : IEquatable<T>?, IComparable<T>?
    {
        public static MultiIntervalBackend<T, ValueInterval<T>> Instance { get; } =
            new(static (from, to, _) => new(from, to));
    }

    public static class Compact<T>
    {
        public static MultiIntervalBackend<T, CompactValueInterval<T>> Instance { get; } =
            new(static (from, to, _) => new(from, to));
    }
}

/// <summary>
/// Provides methods for creating multi-intervals.
/// </summary>
public static class MultiInterval
{
    /// <summary>
    /// Creates an empty multi-interval.
    /// </summary>
    /// <typeparam name="T">The type of values in the multi-interval.</typeparam>
    public static MultiInterval<T> Empty<T>()
        where T : struct, IEquatable<T>?, IComparable<T>?
    {
        return MultiInterval<T, ValueInterval<T>>.Empty(
            Comparer<T>.Default,
            MultiIntervalBackends.Value<T>.Instance);
    }

    /// <summary>
    /// Creates an empty multi-interval using the specified comparer.
    /// </summary>
    /// <typeparam name="T">The type of values in the multi-interval.</typeparam>
    public static MultiInterval<T> Empty<T>(IComparer<T>? comparer = null)
    {
        comparer ??= Comparer<T>.Default;

        return CanUseCompactBackend(comparer) ?
            MultiInterval<T, CompactValueInterval<T>>.Empty(
                comparer,
                MultiIntervalBackends.Compact<T>.Instance) :
            MultiInterval<T, Interval<T>>.Empty(
                comparer,
                MultiIntervalBackends.Reference<T>.Instance);
    }

    /// <summary>
    /// Creates an infinite multi-interval.
    /// </summary>
    /// <typeparam name="T">The type of values in the multi-interval.</typeparam>
    public static MultiInterval<T> Infinite<T>()
        where T : struct, IEquatable<T>?, IComparable<T>?
    {
        return MultiInterval<T, ValueInterval<T>>.Infinite(
            Comparer<T>.Default,
            MultiIntervalBackends.Value<T>.Instance);
    }

    /// <summary>
    /// Creates an infinite multi-interval using the specified comparer.
    /// </summary>
    /// <typeparam name="T">The type of values in the multi-interval.</typeparam>
    public static MultiInterval<T> Infinite<T>(IComparer<T>? comparer = null)
    {
        comparer ??= Comparer<T>.Default;

        return CanUseCompactBackend(comparer) ?
            MultiInterval<T, CompactValueInterval<T>>.Infinite(
                comparer,
                MultiIntervalBackends.Compact<T>.Instance) :
            MultiInterval<T, Interval<T>>.Infinite(
                comparer,
                MultiIntervalBackends.Reference<T>.Instance);
    }

    /// <summary>
    /// Creates a multi-interval from <see cref="Interval{T}"/> components.
    /// </summary>
    /// <typeparam name="T">The type of values in the multi-interval.</typeparam>
    public static MultiInterval<T> Create<T>(params IEnumerable<Interval<T>> intervals)
    {
        return MultiInterval<T, Interval<T>>.Create(
            intervals,
            null,
            MultiIntervalBackends.Reference<T>.Instance);
    }

    /// <summary>
    /// Creates a multi-interval from <see cref="ValueInterval{T}"/> components.
    /// </summary>
    /// <typeparam name="T">The type of values in the multi-interval.</typeparam>
    public static MultiInterval<T> Create<T>(params IEnumerable<ValueInterval<T>> intervals)
        where T : IEquatable<T>?, IComparable<T>?
    {
        return MultiInterval<T, ValueInterval<T>>.Create(
            intervals,
            Comparer<T>.Default,
            MultiIntervalBackends.Value<T>.Instance);
    }

    /// <summary>
    /// Creates a multi-interval from components of an arbitrary interval type.
    /// </summary>
    /// <typeparam name="TValue">The type of values in the multi-interval.</typeparam>
    /// <typeparam name="TInterval">The type of interval components.</typeparam>
    public static MultiInterval<TValue> Create<TValue, TInterval>(params IEnumerable<TInterval> intervals)
        where TInterval : IInterval<TValue>
    {
        ArgumentNullException.ThrowIfNull(intervals);

        intervals = intervals.Memoize();

        IComparer<TValue>? comparer = null;
        foreach (var interval in intervals)
        {
            if (interval is not null)
            {
                comparer = interval.Comparer;
                break;
            }
        }
        comparer ??= Comparer<TValue>.Default;

        return
            typeof(TInterval).IsValueType &&
            CanUseCompactBackendForValueInterval(comparer) ?
                MultiInterval<TValue, CompactValueInterval<TValue>>.Create<TInterval>(
                    intervals,
                    comparer,
                    MultiIntervalBackends.Compact<TValue>.Instance) :
                MultiInterval<TValue, Interval<TValue>>.Create<TInterval>(
                    intervals,
                    comparer,
                    MultiIntervalBackends.Reference<TValue>.Instance);
    }

    static bool CanUseCompactBackend<T>(IComparer<T> comparer)
    {
        return
            typeof(T).IsValueType &&
            CanUseCompactBackendForValueInterval(comparer);
    }

    static bool CanUseCompactBackendForValueInterval<T>(IComparer<T> comparer)
    {
        return
            typeof(IComparable<T>).IsAssignableFrom(typeof(T)) &&
            comparer.Equals(Comparer<T>.Default);
    }
}
