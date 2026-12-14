// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2022

using Gapotchenko.FX.Math.Intervals.Engines;

namespace Gapotchenko.FX.Math.Intervals;

partial record Interval<T>
{
    /// <inheritdoc/>
    public bool IntervalEquals([NotNullWhen(true)] IInterval? other) =>
        other is IInterval<T> typed &&
        IntervalEquals(typed);

    /// <inheritdoc/>
    public bool IntervalEquals([NotNullWhen(true)] IInterval<T>? other) => IntervalEquals<IIntervalModel<T>>(other);

    /// <inheritdoc cref="IntervalEquals(IInterval{T})"/>
    /// <typeparam name="TOther">Type of the interval to compare.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IntervalEquals<TOther>([NotNullWhen(true)] in TOther? other) where TOther : IIntervalModel<T> =>
        IsThis(other) ||
        (other is not IIntervalOperations<T> operations || m_Comparer.Equals(operations.Comparer)) &&
        IntervalEngine.IntervalsEqual(this, other, m_Comparer);

    /// <inheritdoc/>
    public bool Equals([NotNullWhen(true)] Interval<T>? other) => IntervalEquals(other);

    // C# generates Equals(object) for the record class with a type check for Interval<T>.
    // If records gain support for overriding that method, it can also recognize
    // a value interval and a multi-interval with matching component boundaries.

    /// <inheritdoc/>
    public override int GetHashCode() => IntervalEngine.GetIntervalHashCode(this, m_Comparer);

    /// <summary>
    /// Determines whether the specified intervals are equal.
    /// </summary>
    /// <param name="x">The first interval.</param>
    /// <param name="y">The second interval.</param>
    /// <returns><see langword="true"/> if the specified intervals are equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(Interval<T>? x, IInterval<T>? y) => EqualityOperator(x, y);

    /// <summary>
    /// Determines whether the specified intervals are not equal.
    /// </summary>
    /// <param name="x">The first interval.</param>
    /// <param name="y">The second interval.</param>
    /// <returns><see langword="true"/> if the specified intervals are not equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(Interval<T>? x, IInterval<T>? y) => !EqualityOperator(x, y);

    /// <summary>
    /// Determines whether the interval and the interval set use the same comparer and have equal component boundaries,
    /// or whether both operands are <see langword="null"/>.
    /// </summary>
    /// <param name="x">The interval.</param>
    /// <param name="y">The interval set.</param>
    /// <returns><see langword="true"/> if the operands are equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(Interval<T>? x, IIntervalSet<T>? y) =>
        ReferenceEquals(x, y) ||
        x is not null && y is not null && x.m_Comparer.Equals(y.Comparer) &&
        MultiIntervalEngine.ShapeEquals(x.ComponentsCore, y, x.m_Comparer);

    /// <summary>
    /// Determines whether the operands differ according to interval set shape equality.
    /// </summary>
    /// <param name="x">The interval.</param>
    /// <param name="y">The interval set.</param>
    /// <returns><see langword="true"/> if the operands differ; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(Interval<T>? x, IIntervalSet<T>? y) => !(x == y);

    static bool EqualityOperator(Interval<T>? x, IInterval<T>? y) =>
        ReferenceEquals(x, y) ||
        x is not null && x.IntervalEquals(y);
}
