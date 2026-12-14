// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals;

partial class MultiInterval<T>
{
    /// <inheritdoc/>
    public bool SetEquals([NotNullWhen(true)] IIntervalSet<T>? other)
    {
        return
            other is not null &&
            SetEqualsCore(other, other.Components);
    }

    /// <inheritdoc cref="SetEquals(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of components in the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool SetEquals<TInterval>([NotNullWhen(true)] IIntervalSet<T, TInterval>? other)
        where TInterval : IInterval<T>
    {
        return
            other is not null &&
            SetEqualsCore(other, other.Components);
    }

    /// <inheritdoc cref="SetEquals(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of the specified interval.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool SetEquals<TInterval>([NotNullWhen(true)] in TInterval? other)
        where TInterval : IInterval<T>
    {
        return
            other is not null &&
            SetEqualsCore<TInterval, TInterval>(other, other.IsEmpty ? [] : [other]);
    }

    private protected abstract bool SetEqualsCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents)
        where TIntervalSet : IIntervalSet<T>
        where TInterval : IInterval<T>;

    /// <inheritdoc/>
    /// <remarks>
    /// Supports comparison with <see cref="MultiInterval{T}"/>
    /// and <see cref="ValueInterval{T}"/> objects by component boundaries.
    /// </remarks>
    public sealed override bool Equals([NotNullWhen(true)] object? obj) =>
        obj is IIntervalSet<T> other &&
        other is MultiInterval<T> or ValueInterval<T> &&
        Equals(other);

    /// <inheritdoc cref="Equals(IIntervalSet{T}?)"/>
    public bool Equals([NotNullWhen(true)] MultiInterval<T>? other) =>
        Equals((IIntervalSet<T>?)other);

    /// <summary>
    /// Determines whether the specified interval set uses the same comparer and has equal component boundaries.
    /// </summary>
    /// <param name="other">The interval set to compare with this multi-interval.</param>
    /// <returns><see langword="true"/> if the shapes are equal; otherwise, <see langword="false"/>.</returns>
    /// <seealso cref="SetEquals(IIntervalSet{T})"/>
    public bool Equals([NotNullWhen(true)] IIntervalSet<T>? other) =>
        ReferenceEquals(this, other) ||
        other is not null && Comparer.Equals(other.Comparer) && EqualsCore(other);

    private protected abstract bool EqualsCore(IIntervalSet<T> other);

    /// <inheritdoc/>
    public abstract override int GetHashCode();

    /// <summary>
    /// Determines whether the operands have equal interval set shapes or both are <see langword="null"/>.
    /// </summary>
    /// <param name="x">The first multi-interval.</param>
    /// <param name="y">The second interval set.</param>
    /// <returns><see langword="true"/> if the specified interval sets are equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator ==(MultiInterval<T>? x, IIntervalSet<T>? y) => EqualityOperator(x, y);

    /// <summary>
    /// Determines whether the operands differ according to interval set shape equality.
    /// </summary>
    /// <param name="x">The first multi-interval.</param>
    /// <param name="y">The second interval set.</param>
    /// <returns><see langword="true"/> if the specified interval sets are not equal; otherwise, <see langword="false"/>.</returns>
    public static bool operator !=(MultiInterval<T>? x, IIntervalSet<T>? y) => !EqualityOperator(x, y);

    static bool EqualityOperator(MultiInterval<T>? x, IIntervalSet<T>? y) =>
        ReferenceEquals(x, y) ||
        x is not null && x.Equals(y);
}
