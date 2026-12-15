// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Math.Intervals.Engines;

namespace Gapotchenko.FX.Math.Intervals;

/// <summary>
/// Provides an observable abstraction of an interval set:
/// a set of values represented as a finite union of continuous intervals.
/// </summary>
/// <remarks>
/// This foundational interface describes the value and canonical decomposition
/// of an interval set and serves as an operand contract. Algebraic construction
/// operations are provided by multi-interval abstractions.
/// </remarks>
public interface IIntervalSet : IEmptiable
{
    /// <summary>
    /// Gets a value indicating whether the represented interval set contains every value.
    /// </summary>
    bool IsInfinite { get; }

    /// <summary>
    /// Gets a value indicating whether the represented interval set is degenerate.
    /// A degenerate set contains exactly one value.
    /// </summary>
    bool IsDegenerate { get; }

    /// <summary>
    /// Gets a sequence of continuous interval components forming the represented interval set,
    /// ordered by their boundaries in ascending order.
    /// </summary>
    /// <remarks>
    /// The sequence is finite. Its components are non-empty, mutually disjoint,
    /// and maximally coalesced. The sequence is empty when the represented set
    /// is empty.
    /// </remarks>
    IEnumerable<IInterval> Components { get; }

    /// <summary>
    /// Determines whether the specified value belongs to the represented interval set.
    /// </summary>
    /// <param name="value">The value to test for membership.</param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="value"/> is compatible with
    /// the value type of the represented interval set and belongs to that set;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// A value having an incompatible runtime type does not belong to the interval  set.
    /// </para>
    /// <para>
    /// <see langword="null"/> is treated as a value when the specialized value
    /// type can represent it. Its membership is then determined by the comparer
    /// used by the interval set.
    /// </para>
    /// </remarks>
    bool Contains(object? value);
}

/// <inheritdoc/>
/// <typeparam name="T">The type of values in the represented set.</typeparam>
public interface IIntervalSet<T> : IIntervalSet
{
    /// <summary>
    /// Gets the <see cref="IComparer{T}"/> object used to order values and determine membership in the represented set.
    /// </summary>
    IComparer<T> Comparer { get; }

    /// <inheritdoc cref="IIntervalSet.Components"/>
    new IEnumerable<IInterval<T>> Components { get; }

    /// <summary>
    /// Determines whether the specified value belongs to the represented interval set.
    /// </summary>
    /// <param name="value">The value to test for membership.</param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="value"/> belongs to the
    /// represented interval set; otherwise, <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// Membership, including the treatment of <see langword="null"/>, is
    /// determined according to the comparer used by the interval set.
    /// </remarks>
    bool Contains(T value);

#if TFF_DEFAULT_INTERFACE
    bool IIntervalSet.Contains(object? value) =>
        IntervalEngine.ContainsUntyped<IIntervalSet<T>, T>(this, value);
#endif
}

/// <inheritdoc cref="IIntervalSet{T}"/>
/// <typeparam name="TValue">The type of values in the represented set.</typeparam>
/// <typeparam name="TInterval">The type of continuous interval components forming the represented set.</typeparam>
[EditorBrowsable(EditorBrowsableState.Advanced)]
public interface IIntervalSet<TValue, out TInterval> : IIntervalSet<TValue>
    where TInterval : IInterval<TValue>
{
    /// <inheritdoc cref="IIntervalSet.Components"/>
    new IEnumerable<TInterval> Components { get; }
}
