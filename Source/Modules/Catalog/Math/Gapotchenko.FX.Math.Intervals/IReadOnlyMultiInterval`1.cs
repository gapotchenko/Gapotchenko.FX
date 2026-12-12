// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals;

/// <summary>
/// Provides a read-only multi-interval abstraction and its set algebra.
/// </summary>
/// <remarks>
/// A multi-interval is an interval set represented as a finite union of
/// pairwise disjoint continuous intervals. It may have zero or one component;
/// “multi” describes the construction and does not impose a minimum number of components.
/// </remarks>
/// <typeparam name="T">The type of values in the interval set.</typeparam>
public interface IReadOnlyMultiInterval<T> : IIntervalSet<T>
{
    /// <summary>
    /// Produces the union of the current and specified interval sets.
    /// </summary>
    IReadOnlyMultiInterval<T> Union(IIntervalSet<T> other);

    /// <summary>
    /// Produces the intersection of the current and specified interval sets.
    /// </summary>
    IReadOnlyMultiInterval<T> Intersect(IIntervalSet<T> other);

    /// <summary>
    /// Produces the set difference between the current and specified interval sets.
    /// </summary>
    IReadOnlyMultiInterval<T> Except(IIntervalSet<T> other);

    /// <summary>
    /// Produces the symmetric difference of the current and specified interval sets.
    /// </summary>
    IReadOnlyMultiInterval<T> SymmetricExcept(IIntervalSet<T> other);

    /// <summary>
    /// Produces the complement of the current interval set.
    /// </summary>
    IReadOnlyMultiInterval<T> Complement();

    /// <summary>
    /// Determines whether the current interval set is a subset of the specified interval set.
    /// </summary>
    bool IsSubsetOf(IIntervalSet<T> other);

    /// <summary>
    /// Determines whether the current interval set is a proper subset of the specified interval set.
    /// </summary>
    bool IsProperSubsetOf(IIntervalSet<T> other);

    /// <summary>
    /// Determines whether the current interval set is a superset of the specified interval set.
    /// </summary>
    bool IsSupersetOf(IIntervalSet<T> other);

    /// <summary>
    /// Determines whether the current interval set is a proper superset of the specified interval set.
    /// </summary>
    bool IsProperSupersetOf(IIntervalSet<T> other);

    /// <summary>
    /// Determines whether the current and specified interval sets overlap.
    /// </summary>
    bool Overlaps(IIntervalSet<T> other);

    /// <summary>
    /// Determines whether the current and specified interval sets represent the same set of values.
    /// </summary>
    bool SetEquals(IIntervalSet<T> other);
}
