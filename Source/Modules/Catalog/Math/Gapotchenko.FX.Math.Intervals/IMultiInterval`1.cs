// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals;

/// <summary>
/// Provides a mutable multi-interval abstraction and its set algebra.
/// </summary>
/// <remarks>
/// Mutating operations preserve the canonical decomposition into non-empty,
/// mutually disjoint, and maximally coalesced continuous interval components.
/// </remarks>
/// <typeparam name="T">The type of values in the interval set.</typeparam>
public interface IMultiInterval<T> : IReadOnlyMultiInterval<T>, ICloneable<IMultiInterval<T>>
{
    /// <summary>
    /// Removes all values from the interval set.
    /// </summary>
    void Clear();

    /// <summary>
    /// Modifies the current interval set to contain all values present in either interval set.
    /// </summary>
    void UnionWith(IIntervalSet<T> other);

    /// <summary>
    /// Modifies the current interval set to contain only values present in both interval sets.
    /// </summary>
    void IntersectWith(IIntervalSet<T> other);

    /// <summary>
    /// Removes all values present in the specified interval set from the current interval set.
    /// </summary>
    void ExceptWith(IIntervalSet<T> other);

    /// <summary>
    /// Modifies the current interval set to contain values present in either interval set, but not both.
    /// </summary>
    void SymmetricExceptWith(IIntervalSet<T> other);

    /// <summary>
    /// Replaces the current interval set with its complement.
    /// </summary>
    void ComplementWith();

    /// <inheritdoc cref="IReadOnlyMultiInterval{T}.Union(IIntervalSet{T})"/>
    new IMultiInterval<T> Union(IIntervalSet<T> other);

    /// <inheritdoc cref="IReadOnlyMultiInterval{T}.Intersect(IIntervalSet{T})"/>
    new IMultiInterval<T> Intersect(IIntervalSet<T> other);

    /// <inheritdoc cref="IReadOnlyMultiInterval{T}.Except(IIntervalSet{T})"/>
    new IMultiInterval<T> Except(IIntervalSet<T> other);

    /// <inheritdoc cref="IReadOnlyMultiInterval{T}.SymmetricExcept(IIntervalSet{T})"/>
    new IMultiInterval<T> SymmetricExcept(IIntervalSet<T> other);

    /// <inheritdoc cref="IReadOnlyMultiInterval{T}.Complement"/>
    new IMultiInterval<T> Complement();
}
