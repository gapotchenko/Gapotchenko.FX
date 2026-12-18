// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Linq;

namespace Gapotchenko.FX.Math.Intervals;

partial class MultiInterval
{
    /// <summary>
    /// Creates an empty multi-interval.
    /// </summary>
    /// <typeparam name="T">The type of values in the multi-interval.</typeparam>
    public static MultiInterval<T> Empty<T>()
    {
        return Backends.Value<T>.Instance.Empty();
    }

    /// <summary>
    /// Creates an empty multi-interval using the specified comparer.
    /// </summary>
    /// <typeparam name="T">The type of values in the multi-interval.</typeparam>
    /// <param name="comparer">
    /// The comparer to use, or <see langword="null"/> to use the default comparer for type <typeparamref name="T"/>.
    /// </param>
    public static MultiInterval<T> Empty<T>(IComparer<T>? comparer = null)
    {
        return CanUseValueBackend(comparer)
            ? Backends.Value<T>.Instance.Empty(comparer)
            : Backends.Reference<T>.Instance.Empty(comparer);
    }

    /// <summary>
    /// Creates an infinite multi-interval.
    /// </summary>
    /// <typeparam name="T">The type of values in the multi-interval.</typeparam>
    public static MultiInterval<T> Infinite<T>()
    {
        return Backends.Value<T>.Instance.Infinite();
    }

    /// <summary>
    /// Creates an infinite multi-interval using the specified comparer.
    /// </summary>
    /// <typeparam name="T">The type of values in the multi-interval.</typeparam>
    /// <param name="comparer">
    /// The comparer to use, or <see langword="null"/> to use the default comparer for type <typeparamref name="T"/>.
    /// </param>
    public static MultiInterval<T> Infinite<T>(IComparer<T>? comparer = null)
    {
        return CanUseValueBackend(comparer)
            ? Backends.Value<T>.Instance.Infinite(comparer)
            : Backends.Reference<T>.Instance.Infinite(comparer);
    }

    /// <inheritdoc cref="From{T}(ReadOnlySpan{T})"/>
    /// <exception cref="ArgumentNullException"><paramref name="values"/> is <see langword="null"/>.</exception>
    public static MultiInterval<T> From<T>(IEnumerable<T> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        return MultiInterval<T, ValueInterval<T>>.FromValues(values, null, Backends.Value<T>.Instance);
    }

    /// <summary>
    /// Creates a multi-interval consisting of the specified values.
    /// </summary>
    /// <typeparam name="T">The type of values in the multi-interval.</typeparam>
    /// <param name="values">The values forming the multi-interval.</param>
    public static MultiInterval<T> From<T>(scoped ReadOnlySpan<T> values)
    {
        return MultiInterval<T, ValueInterval<T>>.FromValues(values, null, Backends.Value<T>.Instance);
    }

    /// <inheritdoc cref="From{T}(ReadOnlySpan{T}, IComparer{T}?)"/>
    /// <exception cref="ArgumentNullException"><paramref name="values"/> is <see langword="null"/>.</exception>
    public static MultiInterval<T> From<T>(IEnumerable<T> values, IComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(values);

        return CanUseValueBackend(comparer)
            ? MultiInterval<T, ValueInterval<T>>.FromValues(
                values,
                comparer,
                Backends.Value<T>.Instance)
            : MultiInterval<T, Interval<T>>.FromValues(
                values,
                comparer,
                Backends.Reference<T>.Instance);
    }

    /// <summary>
    /// Creates a multi-interval consisting of the specified values using the specified comparer.
    /// </summary>
    /// <typeparam name="T">The type of values in the multi-interval.</typeparam>
    /// <param name="values">The values forming the multi-interval.</param>
    /// <param name="comparer">
    /// The comparer to use, or <see langword="null"/> to use the default comparer for type <typeparamref name="T"/>.
    /// </param>
    public static MultiInterval<T> From<T>(scoped ReadOnlySpan<T> values, IComparer<T>? comparer = null)
    {
        return CanUseValueBackend(comparer)
            ? MultiInterval<T, ValueInterval<T>>.FromValues(
                values,
                comparer,
                Backends.Value<T>.Instance)
            : MultiInterval<T, Interval<T>>.FromValues(
                values,
                comparer,
                Backends.Reference<T>.Instance);
    }

    /// <summary>
    /// Creates a multi-interval from <see cref="Interval{T}"/> components.
    /// </summary>
    /// <typeparam name="T">The type of values in the multi-interval.</typeparam>
    public static MultiInterval<T> Create<T>(params IEnumerable<Interval<T>> intervals)
    {
        return Create<T, Interval<T>>(intervals);
    }

    /// <summary>
    /// Creates a multi-interval from <see cref="ValueInterval{T}"/> components.
    /// </summary>
    /// <typeparam name="T">The type of values in the multi-interval.</typeparam>
    public static MultiInterval<T> Create<T>(params IEnumerable<ValueInterval<T>> intervals)
    {
        ArgumentNullException.ThrowIfNull(intervals);

        return MultiInterval<T, ValueInterval<T>>.Create(
            intervals,
            Comparer<T>.Default,
            Backends.Value<T>.Instance);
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

        return
            CanUseValueBackend(comparer) ?
                MultiInterval<TValue, ValueInterval<TValue>>.Create(
                    intervals,
                    comparer,
                    Backends.Value<TValue>.Instance) :
                MultiInterval<TValue, Interval<TValue>>.Create(
                    intervals,
                    comparer,
                    Backends.Reference<TValue>.Instance);
    }

    internal static MultiInterval<T> Create<T>(
        IEnumerable<IntervalModel<T>> intervals,
        IComparer<T> comparer)
    {
        return CanUseValueBackend(comparer) ?
            MultiInterval<T, ValueInterval<T>>.CreateModels(
                intervals,
                comparer,
                Backends.Value<T>.Instance) :
            MultiInterval<T, Interval<T>>.CreateModels(
                intervals,
                comparer,
                Backends.Reference<T>.Instance);
    }

    static bool CanUseValueBackend<T>(IComparer<T>? comparer) =>
        FX.Empty.Nullify(comparer) is null;

    static class Backends
    {
        public static class Reference<T>
        {
            public static MultiInterval<T, Interval<T>>.Backend Instance { get; } =
                new(
                    static (from, to, comparer) => new(from, to, comparer),
                    Interval<T>.GetMemoryCost());
        }

        public static class Value<T>
        {
            public static MultiInterval<T, ValueInterval<T>>.Backend Instance { get; } =
                new(
                    static (from, to, _) => new(from, to),
                    ValueInterval<T>.GetMemoryCost());
        }
    }
}
