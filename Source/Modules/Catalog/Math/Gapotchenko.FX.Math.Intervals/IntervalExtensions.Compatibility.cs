// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2022

namespace Gapotchenko.FX.Math.Intervals;

partial class IntervalExtensions
{
    #region Enumerable

#if BINARY_COMPATIBILITY // 2026

    /// <summary>
    /// Produces an <see cref="IEnumerable{T}"/> that contains elements from the input sequence that are contained within a specified interval.
    /// </summary>
    /// <typeparam name="TSource">The type of the elements of source.</typeparam>
    /// <param name="source">The <see cref="IEnumerable{T}"/> to filter.</param>
    /// <param name="interval">The interval.</param>
    /// <returns>An <see cref="IEnumerable{T}"/> that contains elements from the input sequence that are contained within a specified interval.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="interval"/> is <see langword="null"/>.</exception>    
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static IEnumerable<TSource> Intersect<TSource>(IEnumerable<TSource> source, IInterval<TSource> interval) =>
        IntervalSetExtensions.Intersect(source, interval);

    /// <inheritdoc cref="Intersect{TSource}(IEnumerable{TSource}, IInterval{TSource})"/>
    /// <typeparam name="TSource"><inheritdoc/></typeparam>
    /// <typeparam name="TInterval">The type of the interval.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static IEnumerable<TSource> Intersect<TSource, TInterval>(IEnumerable<TSource> source, TInterval interval)
        where TInterval : IInterval<TSource> =>
        IntervalSetExtensions.Intersect(source, interval);

    /// <summary>
    /// Produces an <see cref="IEnumerable{T}"/> that contains elements from the input sequence the keys of which are contained within a specified interval.
    /// </summary>
    /// <typeparam name="TSource">The type of the elements of source.</typeparam>
    /// <typeparam name="TKey">The type of the key returned by <paramref name="keySelector"/>.</typeparam>
    /// <param name="source">The <see cref="IEnumerable{T}"/> to filter.</param>
    /// <param name="interval">The interval.</param>
    /// <param name="keySelector">A function to extract a key from an element.</param>
    /// <returns>An <see cref="IEnumerable{T}"/> that contains elements from the input sequence the keys of which are contained within a specified interval.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="interval"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="keySelector"/> is <see langword="null"/>.</exception>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static IEnumerable<TSource> IntersectBy<TSource, TKey>(
        IEnumerable<TSource> source,
        IInterval<TKey> interval,
        Func<TSource, TKey> keySelector) =>
        IntervalSetExtensions.IntersectBy(source, interval, keySelector);

    /// <inheritdoc cref="IntersectBy{TSource, TKey}(IEnumerable{TSource}, IInterval{TKey}, Func{TSource, TKey})"/>
    /// <typeparam name="TSource"><inheritdoc/></typeparam>
    /// <typeparam name="TInterval">The type of the interval.</typeparam>
    /// <typeparam name="TKey"><inheritdoc/></typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static IEnumerable<TSource> IntersectBy<TSource, TInterval, TKey>(
        IEnumerable<TSource> source,
        TInterval interval,
        Func<TSource, TKey> keySelector)
        where TInterval : IInterval<TKey> =>
        IntervalSetExtensions.IntersectBy(source, interval, keySelector);

    /// <summary>
    /// Produces an <see cref="IEnumerable{T}"/> that contains elements from the input sequence that are not contained within a specified interval.
    /// </summary>
    /// <typeparam name="TSource">The type of the elements of source.</typeparam>
    /// <param name="source">The <see cref="IEnumerable{T}"/> to filter.</param>
    /// <param name="interval">The interval.</param>
    /// <returns>An <see cref="IEnumerable{T}"/> that contains elements from the input sequence that are not contained within a specified interval.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="interval"/> is <see langword="null"/>.</exception>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static IEnumerable<TSource> Except<TSource>(IEnumerable<TSource> source, IInterval<TSource> interval) =>
        IntervalSetExtensions.Except(source, interval);

    /// <inheritdoc cref="Except{TSource}(IEnumerable{TSource}, IInterval{TSource})"/>
    /// <typeparam name="TSource"><inheritdoc/></typeparam>
    /// <typeparam name="TInterval">The type of the interval.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static IEnumerable<TSource> Except<TSource, TInterval>(IEnumerable<TSource> source, TInterval interval)
        where TInterval : IInterval<TSource> =>
        IntervalSetExtensions.Except(source, interval);

    /// <summary>
    /// Produces an <see cref="IEnumerable{T}"/> that contains elements from the input sequence that are not contained within a specified interval.
    /// </summary>
    /// <typeparam name="TSource">The type of the elements of source.</typeparam>
    /// <typeparam name="TKey">The type of the key returned by <paramref name="keySelector"/>.</typeparam>
    /// <param name="source">The <see cref="IEnumerable{T}"/> to filter.</param>
    /// <param name="interval">The interval.</param>
    /// <param name="keySelector">A function to extract a key from an element.</param>
    /// <returns>An <see cref="IEnumerable{T}"/> that contains elements from the input sequence that are not contained within a specified interval.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="interval"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="keySelector"/> is <see langword="null"/>.</exception>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static IEnumerable<TSource> ExceptBy<TSource, TKey>(
        IEnumerable<TSource> source,
        IInterval<TKey> interval,
        Func<TSource, TKey> keySelector) =>
        IntervalSetExtensions.ExceptBy(source, interval, keySelector);

    /// <inheritdoc cref="ExceptBy{TSource, TKey}(IEnumerable{TSource}, IInterval{TKey}, Func{TSource, TKey})"/>
    /// <typeparam name="TSource"><inheritdoc/></typeparam>
    /// <typeparam name="TInterval">The type of the interval.</typeparam>
    /// <typeparam name="TKey"><inheritdoc/></typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static IEnumerable<TSource> ExceptBy<TSource, TInterval, TKey>(
        IEnumerable<TSource> source,
        TInterval interval,
        Func<TSource, TKey> keySelector)
        where TInterval : IInterval<TKey> =>
        IntervalSetExtensions.ExceptBy(source, interval, keySelector);

#endif

    #endregion

    #region Set

#if BINARY_COMPATIBILITY // 2026

    /// <summary>
    /// Modifies the current set so that it contains only elements that are also in a specified interval.
    /// </summary>
    /// <typeparam name="T">The type of elements in the set.</typeparam>
    /// <param name="set">The set.</param>
    /// <param name="interval">The interval to compare to the current set.</param>
    /// <exception cref="ArgumentNullException"><paramref name="set"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="interval"/> is <see langword="null"/>.</exception>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void IntersectWith<T>(ISet<T> set, IInterval<T> interval) =>
        IntervalSetExtensions.IntersectWith(set, interval);

    /// <inheritdoc cref="IntersectWith{T}(ISet{T}, IInterval{T})"/>
    /// <typeparam name="TElement">The type of elements in the set.</typeparam>
    /// <typeparam name="TInterval">The type of interval.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void IntersectWith<TElement, TInterval>(ISet<TElement> set, TInterval interval)
        where TInterval : IInterval<TElement> =>
        IntervalSetExtensions.IntersectWith(set, interval);

    /// <summary>
    /// Removes all elements contained in the specified interval from the current set.
    /// </summary>
    /// <typeparam name="T">The type of elements in the set.</typeparam>
    /// <param name="set">The set.</param>
    /// <param name="interval">The interval of items to remove from the set.</param>
    /// <exception cref="ArgumentNullException"><paramref name="set"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="interval"/> is <see langword="null"/>.</exception>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void ExceptWith<T>(ISet<T> set, IInterval<T> interval) =>
        IntervalSetExtensions.ExceptWith(set, interval);

    /// <inheritdoc cref="ExceptWith{T}(ISet{T}, IInterval{T})"/>
    /// <typeparam name="TElement">The type of elements in the set.</typeparam>
    /// <typeparam name="TInterval">The type of interval.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void ExceptWith<TElement, TInterval>(ISet<TElement> set, TInterval interval)
        where TInterval : IInterval<TElement> =>
        IntervalSetExtensions.ExceptWith(set, interval);

#endif

    #endregion
}
