// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals;

/// <summary>
/// Provides a read-only interval set abstraction.
/// </summary>
/// <typeparam name="T">The type of values in the interval set.</typeparam>
public interface IReadOnlyIntervalSet<T> : IIntervalSetView<T>
{
    /// <summary>
    /// Gets a value indicating whether the interval set contains every value.
    /// </summary>
    bool IsInfinite { get; }

    /// <summary>
    /// Produces the union of the current and specified interval sets.
    /// </summary>
    IReadOnlyIntervalSet<T> Union(IIntervalSetView<T> other);

    /// <summary>
    /// Produces the intersection of the current and specified interval sets.
    /// </summary>
    IReadOnlyIntervalSet<T> Intersect(IIntervalSetView<T> other);

    /// <summary>
    /// Produces the set difference between the current and specified interval sets.
    /// </summary>
    IReadOnlyIntervalSet<T> Except(IIntervalSetView<T> other);

    /// <summary>
    /// Produces the symmetric difference of the current and specified interval sets.
    /// </summary>
    IReadOnlyIntervalSet<T> SymmetricExcept(IIntervalSetView<T> other);

    /// <summary>
    /// Produces the complement of the current interval set.
    /// </summary>
    IReadOnlyIntervalSet<T> Complement();

    /// <summary>
    /// Determines whether the current interval set is a subset of the specified interval set.
    /// </summary>
    bool IsSubsetOf(IIntervalSetView<T> other);

    /// <summary>
    /// Determines whether the current interval set is a proper subset of the specified interval set.
    /// </summary>
    bool IsProperSubsetOf(IIntervalSetView<T> other);

    /// <summary>
    /// Determines whether the current interval set is a superset of the specified interval set.
    /// </summary>
    bool IsSupersetOf(IIntervalSetView<T> other);

    /// <summary>
    /// Determines whether the current interval set is a proper superset of the specified interval set.
    /// </summary>
    bool IsProperSupersetOf(IIntervalSetView<T> other);

    /// <summary>
    /// Determines whether the current and specified interval sets overlap.
    /// </summary>
    bool Overlaps(IIntervalSetView<T> other);

    /// <summary>
    /// Determines whether the current and specified interval sets represent the same set of values.
    /// </summary>
    bool SetEquals(IIntervalSetView<T> other);
}
