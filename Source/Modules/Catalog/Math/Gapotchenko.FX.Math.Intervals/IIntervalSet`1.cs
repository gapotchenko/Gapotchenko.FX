// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals;

/// <summary>
/// Provides a mutable interval set abstraction.
/// </summary>
/// <typeparam name="T">The type of values in the interval set.</typeparam>
public interface IIntervalSet<T> : IReadOnlyIntervalSet<T>, ICloneable<IIntervalSet<T>>
{
    /// <summary>
    /// Removes all values from the interval set.
    /// </summary>
    void Clear();

    /// <summary>
    /// Modifies the current interval set to contain all values present in either interval set.
    /// </summary>
    void UnionWith(IIntervalSetView<T> other);

    /// <summary>
    /// Modifies the current interval set to contain only values present in both interval sets.
    /// </summary>
    void IntersectWith(IIntervalSetView<T> other);

    /// <summary>
    /// Removes all values present in the specified interval set from the current interval set.
    /// </summary>
    void ExceptWith(IIntervalSetView<T> other);

    /// <summary>
    /// Modifies the current interval set to contain values present in either interval set, but not both.
    /// </summary>
    void SymmetricExceptWith(IIntervalSetView<T> other);

    /// <summary>
    /// Replaces the current interval set with its complement.
    /// </summary>
    void ComplementWith();

    /// <inheritdoc cref="IReadOnlyIntervalSet{T}.Union(IIntervalSetView{T})"/>
    new IIntervalSet<T> Union(IIntervalSetView<T> other);

    /// <inheritdoc cref="IReadOnlyIntervalSet{T}.Intersect(IIntervalSetView{T})"/>
    new IIntervalSet<T> Intersect(IIntervalSetView<T> other);

    /// <inheritdoc cref="IReadOnlyIntervalSet{T}.Except(IIntervalSetView{T})"/>
    new IIntervalSet<T> Except(IIntervalSetView<T> other);

    /// <inheritdoc cref="IReadOnlyIntervalSet{T}.SymmetricExcept(IIntervalSetView{T})"/>
    new IIntervalSet<T> SymmetricExcept(IIntervalSetView<T> other);

    /// <inheritdoc cref="IReadOnlyIntervalSet{T}.Complement"/>
    new IIntervalSet<T> Complement();
}
