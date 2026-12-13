// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals;

partial class IntervalSetExtensions
{
    /// <summary>
    /// Produces an <see cref="IEnumerable{T}"/> that contains elements from the input sequence that are contained within a specified interval set.
    /// </summary>
    /// <typeparam name="TSource">The type of the elements of source.</typeparam>
    /// <param name="source">The <see cref="IEnumerable{T}"/> to filter.</param>
    /// <param name="intervalSet">The interval set.</param>
    /// <returns>An <see cref="IEnumerable{T}"/> that contains elements from the input sequence that are contained within a specified interval set.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="intervalSet"/> is <see langword="null"/>.</exception>
    public static IEnumerable<TSource> Intersect<TSource>(this IEnumerable<TSource> source, IIntervalSet<TSource> intervalSet) =>
        Intersect<TSource, IIntervalSet<TSource>>(source, intervalSet);

    /// <inheritdoc cref="Intersect{TSource}(IEnumerable{TSource}, IIntervalSet{TSource})"/>
    /// <typeparam name="TSource"><inheritdoc/></typeparam>
    /// <typeparam name="TIntervalSet">The type of the interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)] // this is an optimization method which is hidden to not drain cognitive energy of a user
    public static IEnumerable<TSource> Intersect<TSource, TIntervalSet>(this IEnumerable<TSource> source, TIntervalSet intervalSet)
        where TIntervalSet : IIntervalSet<TSource> =>
        IntersectBy(source, intervalSet, Fn.Identity);

    /// <summary>
    /// Produces an <see cref="IEnumerable{T}"/> that contains elements from the input sequence the keys of which are contained within a specified interval set.
    /// </summary>
    /// <typeparam name="TSource">The type of the elements of source.</typeparam>
    /// <typeparam name="TKey">The type of the key returned by <paramref name="keySelector"/>.</typeparam>
    /// <param name="source">The <see cref="IEnumerable{T}"/> to filter.</param>
    /// <param name="intervalSet">The interval set.</param>
    /// <param name="keySelector">A function to extract a key from an element.</param>
    /// <returns>An <see cref="IEnumerable{T}"/> that contains elements from the input sequence the keys of which are contained within a specified interval set.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="intervalSet"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="keySelector"/> is <see langword="null"/>.</exception>
    public static IEnumerable<TSource> IntersectBy<TSource, TKey>(
        this IEnumerable<TSource> source,
        IIntervalSet<TKey> intervalSet,
        Func<TSource, TKey> keySelector) =>
        IntersectBy<TSource, IIntervalSet<TKey>, TKey>(source, intervalSet, keySelector);

    /// <inheritdoc cref="IntersectBy{TSource, TKey}(IEnumerable{TSource}, IIntervalSet{TKey}, Func{TSource, TKey})"/>
    /// <typeparam name="TSource"><inheritdoc/></typeparam>
    /// <typeparam name="TIntervalSet">The type of the interval set.</typeparam>
    /// <typeparam name="TKey"><inheritdoc/></typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)] // this is an optimization method which is hidden to not drain cognitive energy of a user
    public static IEnumerable<TSource> IntersectBy<TSource, TIntervalSet, TKey>(
        this IEnumerable<TSource> source,
        TIntervalSet intervalSet,
        Func<TSource, TKey> keySelector)
        where TIntervalSet : IIntervalSet<TKey>
    {
        ArgumentNullException.ThrowIfNull(source);
        if (intervalSet == null)
            throw new ArgumentNullException(nameof(intervalSet));
        ArgumentNullException.ThrowIfNull(keySelector);

        if (intervalSet.IsEmpty)
            return [];
        else if (intervalSet.IsInfinite)
            return source;
        else
            return source.Where(x => intervalSet.Contains(keySelector(x)));
    }

    /// <summary>
    /// Produces an <see cref="IEnumerable{T}"/> that contains elements from the input sequence that are not contained within a specified interval set.
    /// </summary>
    /// <typeparam name="TSource">The type of the elements of source.</typeparam>
    /// <param name="source">The <see cref="IEnumerable{T}"/> to filter.</param>
    /// <param name="intervalSet">The interval set.</param>
    /// <returns>An <see cref="IEnumerable{T}"/> that contains elements from the input sequence that are not contained within a specified interval set.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="intervalSet"/> is <see langword="null"/>.</exception>
    public static IEnumerable<TSource> Except<TSource>(this IEnumerable<TSource> source, IIntervalSet<TSource> intervalSet) =>
        Except<TSource, IIntervalSet<TSource>>(source, intervalSet);

    /// <inheritdoc cref="Except{TSource}(IEnumerable{TSource}, IIntervalSet{TSource})"/>
    /// <typeparam name="TSource"><inheritdoc/></typeparam>
    /// <typeparam name="TIntervalSet">The type of the interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)] // this is an optimization method which is hidden to not drain cognitive energy of a user
    public static IEnumerable<TSource> Except<TSource, TIntervalSet>(this IEnumerable<TSource> source, TIntervalSet intervalSet)
        where TIntervalSet : IIntervalSet<TSource> =>
        ExceptBy(source, intervalSet, Fn.Identity);

    /// <summary>
    /// Produces an <see cref="IEnumerable{T}"/> that contains elements from the input sequence that are not contained within a specified interval set.
    /// </summary>
    /// <typeparam name="TSource">The type of the elements of source.</typeparam>
    /// <typeparam name="TKey">The type of the key returned by <paramref name="keySelector"/>.</typeparam>
    /// <param name="source">The <see cref="IEnumerable{T}"/> to filter.</param>
    /// <param name="intervalSet">The interval set.</param>
    /// <param name="keySelector">A function to extract a key from an element.</param>
    /// <returns>An <see cref="IEnumerable{T}"/> that contains elements from the input sequence that are not contained within a specified interval set.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="intervalSet"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="keySelector"/> is <see langword="null"/>.</exception>
    public static IEnumerable<TSource> ExceptBy<TSource, TKey>(
        this IEnumerable<TSource> source,
        IIntervalSet<TKey> intervalSet,
        Func<TSource, TKey> keySelector) =>
        ExceptBy<TSource, IIntervalSet<TKey>, TKey>(source, intervalSet, keySelector);

    /// <inheritdoc cref="ExceptBy{TSource, TKey}(IEnumerable{TSource}, IIntervalSet{TKey}, Func{TSource, TKey})"/>
    /// <typeparam name="TSource"><inheritdoc/></typeparam>
    /// <typeparam name="TIntervalSet">The type of the interval set.</typeparam>
    /// <typeparam name="TKey"><inheritdoc/></typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)] // this is an optimization method which is hidden to not drain cognitive energy of a user
    public static IEnumerable<TSource> ExceptBy<TSource, TIntervalSet, TKey>(
        this IEnumerable<TSource> source,
        TIntervalSet intervalSet,
        Func<TSource, TKey> keySelector)
        where TIntervalSet : IIntervalSet<TKey>
    {
        ArgumentNullException.ThrowIfNull(source);
        if (intervalSet == null)
            throw new ArgumentNullException(nameof(intervalSet));
        ArgumentNullException.ThrowIfNull(keySelector);

        if (intervalSet.IsInfinite)
            return [];
        else if (intervalSet.IsEmpty)
            return source;
        else
            return source.Where(x => !intervalSet.Contains(keySelector(x)));
    }
}
