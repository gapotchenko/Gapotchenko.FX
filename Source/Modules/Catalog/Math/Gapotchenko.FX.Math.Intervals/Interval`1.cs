// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2022

using Gapotchenko.FX.Math.Intervals.Engines;
using Gapotchenko.FX.Runtime.CompilerServices;
using System.Diagnostics;
using System.Text;

namespace Gapotchenko.FX.Math.Intervals;

/// <summary>
/// Represents a continuous interval.
/// </summary>
/// <typeparam name="T">The type of interval values.</typeparam>
/// <remarks>
/// <para>
/// This type models a mathematical interval as a set of values, rather than
/// merely storing a pair of endpoints. Its value is determined by the ordering,
/// inclusion, and boundedness of its boundaries.
/// </para>
/// <para>
/// Consequently, some boundary combinations naturally denote the empty interval.
/// In particular, an interval is empty when its left boundary follows its right
/// boundary; coincident boundaries denote a singleton only when their common
/// limit point is included by both boundaries. These rules apply uniformly
/// throughout interval construction and operations.
/// </para>
/// </remarks>
[ImmutableObject(true)]
[DebuggerDisplay("{ToString(),nq}")]
public sealed partial record Interval<T> : IConstructibleInterval<T, Interval<T>>, IIntervalSet<T, Interval<T>>
{
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    internal static Interval<T> Empty { get; } = new(IntervalBoundary<T>.Empty, IntervalBoundary<T>.Empty);

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    internal static Interval<T> Infinite { get; } = new(IntervalBoundary<T>.NegativeInfinity, IntervalBoundary<T>.PositiveInfinity);

    /// <inheritdoc/>
    public IntervalBoundary<T> From { get; init; }

    /// <inheritdoc/>
    public IntervalBoundary<T> To { get; init; }

    IIntervalBoundary IIntervalModel.From => From;

    IIntervalBoundary IIntervalModel.To => To;

    /// <inheritdoc/>
    public bool IsBounded => IntervalEngine.IsBounded<Interval<T>, T>(this);

    /// <inheritdoc/>
    public bool IsHalfBounded => IntervalEngine.IsHalfBounded<Interval<T>, T>(this);

    /// <inheritdoc/>
    public bool IsOpen => IntervalEngine.IsOpen<Interval<T>, T>(this);

    /// <inheritdoc/>
    public bool IsClosed => IntervalEngine.IsClosed<Interval<T>, T>(this);

    /// <inheritdoc/>
    public bool IsHalfOpen => IntervalEngine.IsHalfOpen<Interval<T>, T>(this);

    /// <summary>
    /// Gets a value indicating whether the interval is empty.
    /// </summary>
    public bool IsEmpty => IntervalEngine.IsEmpty(this, m_Comparer);

    /// <inheritdoc/>
    public bool IsInfinite => IntervalEngine.IsInfinite<Interval<T>, T>(this);

    /// <inheritdoc/>
    public bool IsDegenerate => IntervalEngine.IsDegenerate(this, m_Comparer);

    IEnumerable<IInterval<T>> IIntervalSet<T>.Components => ComponentsCore;

    IEnumerable<Interval<T>> IIntervalSet<T, Interval<T>>.Components => ComponentsCore;

    IEnumerable<IInterval> IIntervalSet.Components => ComponentsCore;

    IEnumerable<Interval<T>> ComponentsCore => IsEmpty ? [] : [this];

    /// <inheritdoc/>
    public bool Contains(T value) => IntervalEngine.Contains(this, value, m_Comparer);

#if !TFF_DEFAULT_INTERFACE
    bool IIntervalSet.Contains(object? value) => IntervalEngine.ContainsUntyped<Interval<T>, T>(this, value);
#endif

#if SOURCE_COMPATIBILITY || BINARY_COMPATIBILITY // 2025
    /// <inheritdoc/>
    [Obsolete("Use a negated value returned by CompareTo(value) method, or one of the relation operators: >, >=, <, <=.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public int Zone(T value) => -CompareTo(value);
#endif

    /// <inheritdoc cref="IIntervalOperations{T}.Interior"/>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    public Interval<T> Interior => IntervalEngine.Interior<Interval<T>, T>(this, Construct);

    /// <inheritdoc/>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    IInterval<T> IIntervalOperations<T>.Interior => Interior;

    /// <inheritdoc cref="IIntervalOperations{T}.Enclosure"/>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    public Interval<T> Enclosure => IntervalEngine.Enclosure<Interval<T>, T>(this, Construct);

    /// <inheritdoc/>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    IInterval<T> IIntervalOperations<T>.Enclosure => Enclosure;

    /// <inheritdoc cref="IIntervalOperations{T}.Intersect(IInterval{T})"/>
    public Interval<T> Intersect(IInterval<T> other) => Intersect<IIntervalOperations<T>>(other);

    /// <inheritdoc cref="Intersect(IInterval{T})"/>
    /// <typeparam name="TOther">Type of the other interval to produce the intersection with.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public Interval<T> Intersect<TOther>(in TOther other) where TOther : IIntervalOperations<T>
    {
        return IntervalEngine.Intersect(
            this,
            other ?? throw new ArgumentNullException(nameof(other)),
            m_Comparer,
            Construct,
            nameof(other));
    }

    IInterval<T> IIntervalOperations<T>.Intersect(IInterval<T> other) => Intersect<IIntervalOperations<T>>(other);

    /// <inheritdoc cref="IIntervalOperations{T}.Hull(IInterval{T})"/>
    public Interval<T> Hull(IInterval<T> other) => Hull<IIntervalOperations<T>>(other);

    /// <inheritdoc cref="Hull(IInterval{T})"/>
    /// <typeparam name="TOther">Type of the other interval to produce the hull with.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public Interval<T> Hull<TOther>(in TOther other) where TOther : IIntervalOperations<T>
    {
        return IntervalEngine.Hull(
            this,
            other ?? throw new ArgumentNullException(nameof(other)),
            m_Comparer,
            Construct,
            nameof(other));
    }

    IInterval<T> IIntervalOperations<T>.Hull(IInterval<T> other) => Hull<IIntervalOperations<T>>(other);

#if SOURCE_COMPATIBILITY || BINARY_COMPATIBILITY // 2026

    /// <inheritdoc cref="Hull(IInterval{T})"/>
    [Obsolete("Use Hull method instead.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public Interval<T> Union(IInterval<T> other) => Hull<IIntervalOperations<T>>(other);

    /// <inheritdoc cref="Hull(IInterval{T})"/>
    [Obsolete("Use Hull method instead.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public Interval<T> Union<TOther>(in TOther other) where TOther : IIntervalOperations<T> => Hull(other);

#if !TFF_DEFAULT_INTERFACE
    IInterval<T> IIntervalOperations<T>.Union(IInterval<T> other) => Hull<IIntervalOperations<T>>(other);
#endif

#endif

    Interval<T> Construct(in IntervalBoundary<T> from, in IntervalBoundary<T> to) => new(from, to, m_Comparer);

    bool IsThis<TOther>(in TOther? other) =>
        !TypeTraits<TOther>.IsValueType &&
        ReferenceEquals(other, this);

    /// <inheritdoc/>
    public bool Overlaps(IInterval<T> other) => Overlaps<IInterval<T>>(other);

    /// <inheritdoc cref="Overlaps(IInterval{T})"/>
    /// <typeparam name="TOther">Type of the interval to check for overlapping.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool Overlaps<TOther>(in TOther other) where TOther : IIntervalOperations<T> =>
        IsThis(other ?? throw new ArgumentNullException(nameof(other))) ||
        IntervalEngine.Overlaps(this, other, m_Comparer);

    /// <inheritdoc/>
    public bool IsSubintervalOf(IInterval<T> other) => IsSubintervalOf<IInterval<T>>(other);

    /// <inheritdoc cref="IsSubintervalOf(IInterval{T})"/>
    /// <typeparam name="TOther">Type of the other interval.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsSubintervalOf<TOther>(in TOther other) where TOther : IIntervalOperations<T> =>
        IsThis(other ?? throw new ArgumentNullException(nameof(other))) ||
        IntervalEngine.IsSubintervalOf(this, other, m_Comparer);

    /// <inheritdoc/>
    public bool IsSuperintervalOf(IInterval<T> other) => IsSuperintervalOf<IInterval<T>>(other);

    /// <inheritdoc cref="IsSuperintervalOf(IInterval{T})"/>
    /// <typeparam name="TOther">Type of the other interval.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsSuperintervalOf<TOther>(in TOther other) where TOther : IIntervalOperations<T> =>
        IsThis(other ?? throw new ArgumentNullException(nameof(other))) ||
        IntervalEngine.IsSuperintervalOf(this, other, m_Comparer);

    /// <inheritdoc/>
    public bool IsProperSubintervalOf(IInterval<T> other) => IsProperSubintervalOf<IInterval<T>>(other);

    /// <inheritdoc cref="IsProperSubintervalOf(IInterval{T})"/>
    /// <typeparam name="TOther">Type of the other interval.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsProperSubintervalOf<TOther>(in TOther other) where TOther : IIntervalOperations<T> =>
        !IsThis(other ?? throw new ArgumentNullException(nameof(other))) &&
        IntervalEngine.IsProperSubintervalOf(this, other, m_Comparer);

    /// <inheritdoc/>
    public bool IsProperSuperintervalOf(IInterval<T> other) => IsProperSuperintervalOf<IInterval<T>>(other);

    /// <inheritdoc cref="IsProperSuperintervalOf(IInterval{T})"/>
    /// <typeparam name="TOther">Type of the other interval.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsProperSuperintervalOf<TOther>(in TOther other) where TOther : IIntervalOperations<T> =>
        !IsThis(other ?? throw new ArgumentNullException(nameof(other))) &&
        IntervalEngine.IsProperSuperintervalOf(this, other, m_Comparer);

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

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        if (m_Comparer is IEqualityComparer<T> equalityComparer)
        {
            // If a custom IComparer<T> implements IEqualityComparer<T>, it means that both interfaces have a matching behavior. 
            return IntervalEngine.GetIntervalHashCode(this, equalityComparer);
        }
        else if (Comparer<T>.Default.Equals(m_Comparer))
        {
            // Default IComparer<T> matches the default IEqualityComparer<T>.
            return IntervalEngine.GetIntervalHashCode<Interval<T>, T>(this, null);
        }
        else
        {
            // Hash code cannot be calculated without IEqualityComparer<T> instance that matches IComparer<T> of this interval.
            // To workaround that, the fixed value is returned below which is mathematically sound but not optimal.
            // An IntervalEqualityComparer<T> instance must be used for optimal comparison of Interval<T> instances with non-default IComparer<T>. 
            return 0;
        }
    }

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

    static bool EqualityOperator(Interval<T>? x, IInterval<T>? y) =>
        ReferenceEquals(x, y) ||
        x is not null && x.IntervalEquals(y);

    /// <inheritdoc/>
    public override string ToString() => IntervalEngine.ToString<Interval<T>, T>(this);

    /// <inheritdoc cref="ToString(string?, IFormatProvider?)"/>
    public string ToString(string? format) => ToString(format, null);

    /// <inheritdoc/>
    public string ToString(string? format, IFormatProvider? formatProvider) =>
        IntervalEngine.ToString<Interval<T>, T>(this, format, formatProvider);

    // Minify unused record method.
    bool PrintMembers(StringBuilder _) => false;

    #region IConstructibleInterval

#if TFF_STATIC_INTERFACE

    static Interval<T> IEmptiable<Interval<T>>.Empty => Empty;

    static Interval<T> IConstructibleInterval<T, Interval<T>>.Infinite => Infinite;

    static Interval<T> IConstructibleInterval<T, Interval<T>>.Create(IntervalBoundary<T> from, IntervalBoundary<T> to, IComparer<T>? comparer) =>
        new(from, to, comparer);

#endif

    #endregion

    internal static int GetMemoryCost()
    {
        // 2 boundaries + comparer reference + this reference
        return (IntervalBoundary<T>.GetMemoryCost() + IntPtr.Size) * 2;
    }
}
