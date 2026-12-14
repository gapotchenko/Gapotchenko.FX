// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals;

/// <summary>
/// Provides an immutable multi-interval abstraction and its set algebra.
/// </summary>
/// <remarks>
/// A multi-interval is an interval set represented as a finite union of
/// pairwise disjoint continuous intervals. It may have zero or one component;
/// “multi” describes the construction and does not impose a minimum number of components.
/// </remarks>
/// <typeparam name="T">The type of values in the multi-interval.</typeparam>
public interface IMultiInterval<T> : IIntervalSet<T>, IFormattable
{
    /// <summary>
    /// Produces the union of the current multi-interval and the specified interval set.
    /// </summary>
    IMultiInterval<T> Union(IIntervalSet<T> other);

    /// <summary>
    /// Produces the intersection of the current multi-interval and the specified interval set.
    /// </summary>
    IMultiInterval<T> Intersect(IIntervalSet<T> other);

    /// <summary>
    /// Produces the set difference between the current multi-interval and the specified interval set.
    /// </summary>
    IMultiInterval<T> Except(IIntervalSet<T> other);

    /// <summary>
    /// Produces the symmetric difference of the current multi-interval and the specified interval set.
    /// </summary>
    IMultiInterval<T> SymmetricExcept(IIntervalSet<T> other);

    /// <summary>
    /// Produces the complement of the current multi-interval.
    /// </summary>
    /// <remarks>
    /// Applying this operation twice restores the original set of values, though component boundaries
    /// at the limits of a discrete domain may change between finite and unbounded.
    /// </remarks>
    IMultiInterval<T> Complement();

    /// <summary>
    /// Determines whether the current multi-interval is a subset of the specified interval set.
    /// </summary>
    bool IsSubsetOf(IIntervalSet<T> other);

    /// <summary>
    /// Determines whether the current multi-interval is a proper subset of the specified interval set.
    /// </summary>
    bool IsProperSubsetOf(IIntervalSet<T> other);

    /// <summary>
    /// Determines whether the current multi-interval is a superset of the specified interval set.
    /// </summary>
    bool IsSupersetOf(IIntervalSet<T> other);

    /// <summary>
    /// Determines whether the current multi-interval is a proper superset of the specified interval set.
    /// </summary>
    bool IsProperSupersetOf(IIntervalSet<T> other);

    /// <summary>
    /// Determines whether the current multi-interval and the specified interval set overlap.
    /// </summary>
    bool Overlaps(IIntervalSet<T> other);

    /// <summary>
    /// Determines whether the current multi-interval and the specified interval set represent the same set of values.
    /// </summary>
    bool SetEquals([NotNullWhen(true)] IIntervalSet<T>? other);
}
