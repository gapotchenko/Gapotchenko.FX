// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Math.Intervals.Engines;
using System.Diagnostics;

namespace Gapotchenko.FX.Math.Intervals;

/// <summary>
/// Represents an immutable multi-interval.
/// </summary>
/// <typeparam name="T">The type of values in the multi-interval.</typeparam>
/// <remarks>
/// With the default comparer, the fixed-width integer types from <see cref="sbyte"/> through
/// <see cref="ulong"/>, as well as character and enumeration types, are treated as discrete.
/// Adjacent values coalesce. Component boundaries participate in object equality.
/// </remarks>
[ImmutableObject(true)]
[DebuggerDisplay("{ToString(),nq}")]
public abstract partial class MultiInterval<T> : IMultiInterval<T>, IEquatable<MultiInterval<T>>
{
    private protected MultiInterval()
    {
    }

    /// <inheritdoc/>
    public abstract IComparer<T> Comparer { get; }

    /// <inheritdoc cref="IIntervalSet{T}.Components"/>
    public abstract IEnumerable<IInterval<T>> Components { get; }

    IEnumerable<IInterval> IIntervalSet.Components => Components;

    /// <summary>
    /// Gets a value indicating whether the multi-interval is empty.
    /// </summary>
    public abstract bool IsEmpty { get; }

    /// <inheritdoc/>
    public abstract bool IsInfinite { get; }

    /// <inheritdoc/>
    public abstract bool IsDegenerate { get; }

    /// <inheritdoc/>
    public abstract bool Contains(T value);

#if !TFF_DEFAULT_INTERFACE
    bool IIntervalSet.Contains(object? value) => IntervalEngine.ContainsUntyped<MultiInterval<T>, T>(this, value);
#endif

    /// <inheritdoc/>
    public MultiInterval<T> Union(IIntervalSet<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return UnionCore(other, other.Components);
    }

    /// <inheritdoc cref="Union(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of components in the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public MultiInterval<T> Union<TInterval>(IIntervalSet<T, TInterval> other)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(other);

        return UnionCore(other, other.Components);
    }

    /// <inheritdoc cref="Union(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of the specified interval.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public MultiInterval<T> Union<TInterval>(in TInterval other)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(other);

        return UnionCore<TInterval, TInterval>(other, other.IsEmpty ? [] : [other]);
    }

    private protected abstract MultiInterval<T> UnionCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents)
        where TIntervalSet : IIntervalSet<T>
        where TInterval : IInterval<T>;

    /// <inheritdoc/>
    public MultiInterval<T> Intersect(IIntervalSet<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return IntersectCore(other, other.Components);
    }

    /// <inheritdoc cref="Intersect(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of components in the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public MultiInterval<T> Intersect<TInterval>(IIntervalSet<T, TInterval> other)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(other);

        return IntersectCore(other, other.Components);
    }

    /// <inheritdoc cref="Intersect(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of the specified interval.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public MultiInterval<T> Intersect<TInterval>(in TInterval other)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(other);

        return IntersectCore<TInterval, TInterval>(other, other.IsEmpty ? [] : [other]);
    }

    private protected abstract MultiInterval<T> IntersectCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents)
        where TIntervalSet : IIntervalSet<T>
        where TInterval : IInterval<T>;

    /// <inheritdoc/>
    public MultiInterval<T> Except(IIntervalSet<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return ExceptCore(other, other.Components);
    }

    /// <inheritdoc cref="Except(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of components in the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public MultiInterval<T> Except<TInterval>(IIntervalSet<T, TInterval> other)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(other);

        return ExceptCore(other, other.Components);
    }

    /// <inheritdoc cref="Except(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of the specified interval.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public MultiInterval<T> Except<TInterval>(in TInterval other)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(other);

        return ExceptCore<TInterval, TInterval>(other, other.IsEmpty ? [] : [other]);
    }

    private protected abstract MultiInterval<T> ExceptCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents)
        where TIntervalSet : IIntervalSet<T>
        where TInterval : IInterval<T>;

    /// <inheritdoc/>
    public MultiInterval<T> SymmetricExcept(IIntervalSet<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return SymmetricExceptCore(other, other.Components);
    }

    /// <inheritdoc cref="SymmetricExcept(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of components in the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public MultiInterval<T> SymmetricExcept<TInterval>(IIntervalSet<T, TInterval> other)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(other);

        return SymmetricExceptCore(other, other.Components);
    }

    /// <inheritdoc cref="SymmetricExcept(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of the specified interval.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public MultiInterval<T> SymmetricExcept<TInterval>(in TInterval other)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(other);

        return SymmetricExceptCore<TInterval, TInterval>(other, other.IsEmpty ? [] : [other]);
    }

    private protected abstract MultiInterval<T> SymmetricExceptCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents)
        where TIntervalSet : IIntervalSet<T>
        where TInterval : IInterval<T>;

    /// <inheritdoc/>
    public abstract MultiInterval<T> Complement();

    IMultiInterval<T> IMultiInterval<T>.Union(IIntervalSet<T> other) => Union(other);
    IMultiInterval<T> IMultiInterval<T>.Intersect(IIntervalSet<T> other) => Intersect(other);
    IMultiInterval<T> IMultiInterval<T>.Except(IIntervalSet<T> other) => Except(other);
    IMultiInterval<T> IMultiInterval<T>.SymmetricExcept(IIntervalSet<T> other) => SymmetricExcept(other);
    IMultiInterval<T> IMultiInterval<T>.Complement() => Complement();

    /// <inheritdoc/>
    public bool IsSubsetOf(IIntervalSet<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return IsSubsetOfCore(other, other.Components);
    }

    /// <inheritdoc cref="IsSubsetOf(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of components in the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsSubsetOf<TInterval>(IIntervalSet<T, TInterval> other)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(other);

        return IsSubsetOfCore(other, other.Components);
    }

    /// <inheritdoc cref="IsSubsetOf(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of the specified interval.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsSubsetOf<TInterval>(in TInterval other)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(other);

        return IsSubsetOfCore<TInterval, TInterval>(other, other.IsEmpty ? [] : [other]);
    }

    private protected abstract bool IsSubsetOfCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents)
        where TIntervalSet : IIntervalSet<T>
        where TInterval : IInterval<T>;

    /// <inheritdoc/>
    public bool IsProperSubsetOf(IIntervalSet<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return IsProperSubsetOfCore(other, other.Components);
    }

    /// <inheritdoc cref="IsProperSubsetOf(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of components in the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsProperSubsetOf<TInterval>(IIntervalSet<T, TInterval> other)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(other);

        return IsProperSubsetOfCore(other, other.Components);
    }

    /// <inheritdoc cref="IsProperSubsetOf(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of the specified interval.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsProperSubsetOf<TInterval>(in TInterval other)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(other);

        return IsProperSubsetOfCore<TInterval, TInterval>(other, other.IsEmpty ? [] : [other]);
    }

    private protected abstract bool IsProperSubsetOfCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents)
        where TIntervalSet : IIntervalSet<T>
        where TInterval : IInterval<T>;

    /// <inheritdoc/>
    public bool IsSupersetOf(IIntervalSet<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return IsSupersetOfCore(other, other.Components);
    }

    /// <inheritdoc cref="IsSupersetOf(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of components in the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsSupersetOf<TInterval>(IIntervalSet<T, TInterval> other)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(other);

        return IsSupersetOfCore(other, other.Components);
    }

    /// <inheritdoc cref="IsSupersetOf(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of the specified interval.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsSupersetOf<TInterval>(in TInterval other)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(other);

        return IsSupersetOfCore<TInterval, TInterval>(other, other.IsEmpty ? [] : [other]);
    }

    private protected abstract bool IsSupersetOfCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents)
        where TIntervalSet : IIntervalSet<T>
        where TInterval : IInterval<T>;

    /// <inheritdoc/>
    public bool IsProperSupersetOf(IIntervalSet<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return IsProperSupersetOfCore(other, other.Components);
    }

    /// <inheritdoc cref="IsProperSupersetOf(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of components in the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsProperSupersetOf<TInterval>(IIntervalSet<T, TInterval> other)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(other);

        return IsProperSupersetOfCore(other, other.Components);
    }

    /// <inheritdoc cref="IsProperSupersetOf(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of the specified interval.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsProperSupersetOf<TInterval>(in TInterval other)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(other);

        return IsProperSupersetOfCore<TInterval, TInterval>(other, other.IsEmpty ? [] : [other]);
    }

    private protected abstract bool IsProperSupersetOfCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents)
        where TIntervalSet : IIntervalSet<T>
        where TInterval : IInterval<T>;

    /// <inheritdoc/>
    public bool Overlaps(IIntervalSet<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return OverlapsCore(other, other.Components);
    }

    /// <inheritdoc cref="Overlaps(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of components in the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool Overlaps<TInterval>(IIntervalSet<T, TInterval> other)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(other);

        return OverlapsCore(other, other.Components);
    }

    /// <inheritdoc cref="Overlaps(IIntervalSet{T})"/>
    /// <typeparam name="TInterval">The type of the specified interval.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool Overlaps<TInterval>(in TInterval other)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(other);

        return OverlapsCore<TInterval, TInterval>(other, other.IsEmpty ? [] : [other]);
    }

    private protected abstract bool OverlapsCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents)
        where TIntervalSet : IIntervalSet<T>
        where TInterval : IInterval<T>;

    #region Equality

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
    public sealed override bool Equals([NotNullWhen(true)] object? obj) =>
        obj is MultiInterval<T> other &&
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

    #endregion

    #region Formatting

    /// <inheritdoc/>
    public override string ToString() => Format(null, null);

    /// <inheritdoc cref="ToString(string?, IFormatProvider?)"/>
    public string ToString(string? format) => ToString(format, null);

    /// <inheritdoc/>
    public string ToString(string? format, IFormatProvider? formatProvider) => Format(format, formatProvider);

    private protected abstract string Format(string? format, IFormatProvider? formatProvider);

    #endregion
}
