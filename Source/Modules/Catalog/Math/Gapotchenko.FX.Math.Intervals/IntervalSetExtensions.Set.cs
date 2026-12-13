// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2025

namespace Gapotchenko.FX.Math.Intervals;

partial class IntervalSetExtensions
{
    /// <summary>
    /// Modifies the current set so that it contains only elements that are also in a specified interval set.
    /// </summary>
    /// <typeparam name="T">The type of elements in the set.</typeparam>
    /// <param name="set">The set.</param>
    /// <param name="intervalSet">The interval set to compare to the current set.</param>
    /// <exception cref="ArgumentNullException"><paramref name="set"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="intervalSet"/> is <see langword="null"/>.</exception>
    public static void IntersectWith<T>(this ISet<T> set, IIntervalSet<T> intervalSet) =>
        IntersectWith<T, IIntervalSet<T>>(set, intervalSet);

    /// <inheritdoc cref="IntersectWith{T}(ISet{T}, IIntervalSet{T})"/>
    /// <typeparam name="TElement">The type of elements in the set.</typeparam>
    /// <typeparam name="TIntervalSet">The type of interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)] // this is an optimization method which is hidden to not drain cognitive energy of a user
    public static void IntersectWith<TElement, TIntervalSet>(this ISet<TElement> set, TIntervalSet intervalSet)
        where TIntervalSet : IIntervalSet<TElement>
    {
        ArgumentNullException.ThrowIfNull(set);
        if (intervalSet == null)
            throw new ArgumentNullException(nameof(intervalSet));

        if (intervalSet.IsInfinite)
            return;
        else if (intervalSet.IsEmpty)
            set.Clear();
        else
            set.ExceptWith([.. set.Except(intervalSet)]);
    }

    /// <summary>
    /// Removes all elements contained in the specified interval set from the current set.
    /// </summary>
    /// <typeparam name="T">The type of elements in the set.</typeparam>
    /// <param name="set">The set.</param>
    /// <param name="intervalSet">The interval set of items to remove from the set.</param>
    /// <exception cref="ArgumentNullException"><paramref name="set"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="intervalSet"/> is <see langword="null"/>.</exception>
    public static void ExceptWith<T>(this ISet<T> set, IIntervalSet<T> intervalSet) =>
        ExceptWith<T, IIntervalSet<T>>(set, intervalSet);

    /// <inheritdoc cref="ExceptWith{T}(ISet{T}, IIntervalSet{T})"/>
    /// <typeparam name="TElement">The type of elements in the set.</typeparam>
    /// <typeparam name="TIntervalSet">The type of interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)] // this is an optimization method which is hidden to not drain cognitive energy of a user
    public static void ExceptWith<TElement, TIntervalSet>(this ISet<TElement> set, TIntervalSet intervalSet)
        where TIntervalSet : IIntervalSet<TElement>
    {
        ArgumentNullException.ThrowIfNull(set);
        if (intervalSet == null)
            throw new ArgumentNullException(nameof(intervalSet));

        if (intervalSet.IsInfinite)
            set.Clear();
        else if (intervalSet.IsEmpty)
            return;
        else
            set.ExceptWith([.. set.Intersect(intervalSet)]);
    }

    /// <summary>
    /// Determines whether the current set is a subset of a specified interval set.
    /// </summary>
    /// <typeparam name="T">The type of elements in the set.</typeparam>
    /// <param name="set">The set.</param>
    /// <param name="intervalSet">The interval set to compare to the current set.</param>
    /// <returns><see langword="true"/> if the current set is a subset of <paramref name="intervalSet"/>; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="set"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="intervalSet"/> is <see langword="null"/>.</exception>
    public static bool IsSubsetOf<T>(this ISet<T> set, IIntervalSet<T> intervalSet) =>
        IsSubsetOf<T, IIntervalSet<T>>(set, intervalSet);

    /// <inheritdoc cref="IsSubsetOf{T}(ISet{T}, IIntervalSet{T})"/>
    /// <typeparam name="TElement">The type of elements in the set.</typeparam>
    /// <typeparam name="TIntervalSet">The type of interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)] // this is an optimization method which is hidden to not drain cognitive energy of a user
    public static bool IsSubsetOf<TElement, TIntervalSet>(this ISet<TElement> set, TIntervalSet intervalSet)
        where TIntervalSet : IIntervalSet<TElement>
    {
        ArgumentNullException.ThrowIfNull(set);
        if (intervalSet == null)
            throw new ArgumentNullException(nameof(intervalSet));

        if (intervalSet.IsInfinite)
            return true;
        else if (intervalSet.IsEmpty)
            return set.Count == 0;

        foreach (var element in set)
        {
            if (!intervalSet.Contains(element))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Determines whether the current set and a specified interval set overlap.
    /// </summary>
    /// <typeparam name="T">The type of elements in the set.</typeparam>
    /// <param name="set">The set.</param>
    /// <param name="intervalSet">The interval set to compare to the current set.</param>
    /// <returns><see langword="true"/> if the current set and <paramref name="intervalSet"/> overlap; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="set"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="intervalSet"/> is <see langword="null"/>.</exception>
    public static bool Overlaps<T>(this ISet<T> set, IIntervalSet<T> intervalSet) =>
        Overlaps<T, IIntervalSet<T>>(set, intervalSet);

    /// <inheritdoc cref="Overlaps{T}(ISet{T}, IIntervalSet{T})"/>
    /// <typeparam name="TElement">The type of elements in the set.</typeparam>
    /// <typeparam name="TIntervalSet">The type of interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)] // this is an optimization method which is hidden to not drain cognitive energy of a user
    public static bool Overlaps<TElement, TIntervalSet>(this ISet<TElement> set, TIntervalSet intervalSet)
        where TIntervalSet : IIntervalSet<TElement>
    {
        ArgumentNullException.ThrowIfNull(set);
        if (intervalSet == null)
            throw new ArgumentNullException(nameof(intervalSet));

        if (intervalSet.IsEmpty || set.Count == 0)
            return false;
        else if (intervalSet.IsInfinite)
            return true;

        foreach (var element in set)
        {
            if (intervalSet.Contains(element))
                return true;
        }

        return false;
    }
}
