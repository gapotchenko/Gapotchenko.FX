// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals;

/// <summary>
/// Provides the abstraction interface for a set of values represented as a union of continuous intervals.
/// </summary>
/// <remarks>
/// This interface defines the common observable representation of an
/// interval set and serves as an operand contract. Algebraic construction
/// operations are provided by concrete implementations.
/// </remarks>
public interface IIntervalSetView : IEmptiable
{
    /// <summary>
    /// Gets a value indicating whether the represented set contains every value.
    /// </summary>
    bool IsInfinite { get; }

    /// <summary>
    /// Gets a sequence of continuous interval components forming the represented set,
    /// ordered by their boundaries in ascending order.
    /// </summary>
    /// <remarks>
    /// The components are non-empty, mutually disjoint, and maximally coalesced.
    /// The sequence is empty when the represented set is empty.
    /// </remarks>
    IEnumerable<IInterval> Components { get; }

    /// <summary>
    /// Determines whether the specified value belongs to the represented set.
    /// </summary>
    /// <param name="value">The value to test for membership.</param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="value"/> is compatible with
    /// the value type of the represented set and belongs to that set;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// <para>
    /// A value having an incompatible runtime type does not belong to the set.
    /// </para>
    /// <para>
    /// <see langword="null"/> is treated as a value when the specialized value
    /// type can represent it. Its membership is then determined by the comparer
    /// used by the set.
    /// </para>
    /// </remarks>
    bool Contains(object? value);
}
