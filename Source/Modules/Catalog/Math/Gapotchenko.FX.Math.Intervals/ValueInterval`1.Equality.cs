// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2022

using Gapotchenko.FX.Math.Intervals.Engines;

namespace Gapotchenko.FX.Math.Intervals;

partial struct ValueInterval<T>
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
    public bool IntervalEquals<TOther>([NotNullWhen(true)] in TOther? other) where TOther : IIntervalModel<T>
    {
        var comparer = Comparer<T>.Default;
        return
            (other is not IIntervalOperations<T> operations || comparer.Equals(operations.Comparer)) &&
            IntervalEngine.IntervalsEqual(this, other, comparer);
    }

    /// <summary>
    /// Determines whether the specified intervals are equal.
    /// </summary>
    /// <param name="x">The first interval.</param>
    /// <param name="y">The second interval.</param>
    /// <returns><see langword="true"/> if the specified intervals are equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(in ValueInterval<T> x, IInterval<T>? y) => x.IntervalEquals(y);

    /// <summary>
    /// Determines whether the specified intervals are not equal.
    /// </summary>
    /// <param name="x">The first interval.</param>
    /// <param name="y">The second interval.</param>
    /// <returns><see langword="true"/> if the specified intervals are not equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(in ValueInterval<T> x, IInterval<T>? y) => !x.IntervalEquals(y);

    /// <inheritdoc cref="operator ==(in ValueInterval{T}, IInterval{T}?)"/>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static bool operator ==(in ValueInterval<T> x, Interval<T>? y) => x.IntervalEquals(y);

    /// <inheritdoc cref="operator !=(in ValueInterval{T}, IInterval{T}?)"/>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static bool operator !=(in ValueInterval<T> x, Interval<T>? y) => !x.IntervalEquals(y);

    /// <inheritdoc/>
    public override bool Equals([NotNullWhen(true)] object? obj) =>
        obj is ValueInterval<T> other &&
        Equals(other);

    /// <inheritdoc/>
    public bool Equals(ValueInterval<T> other) => IntervalEngine.IntervalsEqual(this, other, Comparer<T>.Default);

    /// <inheritdoc/>
    public override int GetHashCode() => IntervalEngine.GetIntervalHashCode(this, (IEqualityComparer<T>?)null);
}
