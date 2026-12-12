// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals;

/// <summary>
/// Provides a compact interval implementation for internal use.
/// </summary>
readonly struct CompactValueInterval<T>(IntervalBoundary<T> from, IntervalBoundary<T> to) :
    IInterval<T>,
    IEquatable<CompactValueInterval<T>>
{
    public IntervalBoundary<T> From { get; } = from;

    public IntervalBoundary<T> To { get; } = to;

    IIntervalBoundary IIntervalModel.From => From;

    IIntervalBoundary IIntervalModel.To => To;

    public IComparer<T> Comparer => System.Collections.Generic.Comparer<T>.Default;

    public bool IsBounded => IntervalEngine.IsBounded<CompactValueInterval<T>, T>(this);

    public bool IsHalfBounded => IntervalEngine.IsHalfBounded<CompactValueInterval<T>, T>(this);

    public bool IsOpen => IntervalEngine.IsOpen<CompactValueInterval<T>, T>(this);

    public bool IsClosed => IntervalEngine.IsClosed<CompactValueInterval<T>, T>(this);

    public bool IsHalfOpen => IntervalEngine.IsHalfOpen<CompactValueInterval<T>, T>(this);

    public bool IsEmpty => IntervalEngine.IsEmpty(this, Comparer);

    public bool IsInfinite => IntervalEngine.IsInfinite<CompactValueInterval<T>, T>(this);

    public bool IsDegenerate => IntervalEngine.IsDegenerate(this, Comparer);

    IEnumerable<IInterval<T>> IIntervalSet<T>.Components => IsEmpty ? [] : [this];

    IEnumerable<IInterval> IIntervalSet.Components => IsEmpty ? [] : [this];

    public bool Contains(T value) => IntervalEngine.Contains(this, value, Comparer);

#if !TFF_DEFAULT_INTERFACE
    bool IIntervalSet.Contains(object? value) =>
        IntervalEngine.ContainsUntyped<CompactValueInterval<T>, T>(this, value);
#endif

    public int CompareTo(T? value) => IntervalEngine.CompareTo(this, value, Comparer);

#if SOURCE_COMPATIBILITY || BINARY_COMPATIBILITY // 2025
    [Obsolete("Use a negated value returned by CompareTo(value) method, or one of the relation operators: >, >=, <, <=.", true)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public int Zone(T value) => -CompareTo(value);
#endif

    public IInterval<T> Interior => IntervalEngine.Interior<CompactValueInterval<T>, T>(this, Construct);

    public IInterval<T> Enclosure => IntervalEngine.Enclosure<CompactValueInterval<T>, T>(this, Construct);

    public IInterval<T> Intersect(IInterval<T> other) =>
        IntervalEngine.Intersect(
            this,
            other ?? throw new ArgumentNullException(nameof(other)),
            Comparer,
            Construct,
            nameof(other));

    public IInterval<T> Hull(IInterval<T> other) =>
        IntervalEngine.Hull(
            this,
            other ?? throw new ArgumentNullException(nameof(other)),
            Comparer,
            Construct,
            nameof(other));

#if SOURCE_COMPATIBILITY || BINARY_COMPATIBILITY // 2026
    [Obsolete("Use Hull method instead.")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public IInterval<T> Union(IInterval<T> other) => Hull(other);
#endif

    public bool Overlaps(IInterval<T> other) =>
        IntervalEngine.Overlaps(
            this,
            other ?? throw new ArgumentNullException(nameof(other)),
            Comparer,
            nameof(other));

    public bool IsSubintervalOf(IInterval<T> other) =>
        IntervalEngine.IsSubintervalOf(
            this,
            other ?? throw new ArgumentNullException(nameof(other)),
            Comparer,
            nameof(other));

    public bool IsSuperintervalOf(IInterval<T> other) =>
        IntervalEngine.IsSuperintervalOf(
            this,
            other ?? throw new ArgumentNullException(nameof(other)),
            Comparer,
            nameof(other));

    public bool IsProperSubintervalOf(IInterval<T> other) =>
        IntervalEngine.IsProperSubintervalOf(
            this,
            other ?? throw new ArgumentNullException(nameof(other)),
            Comparer,
            nameof(other));

    public bool IsProperSuperintervalOf(IInterval<T> other) =>
        IntervalEngine.IsProperSuperintervalOf(
            this,
            other ?? throw new ArgumentNullException(nameof(other)),
            Comparer,
            nameof(other));

    public bool IntervalEquals([NotNullWhen(true)] IInterval? other) =>
        other is IInterval<T> typed &&
        IntervalEquals(typed);

    public bool IntervalEquals([NotNullWhen(true)] IInterval<T>? other) =>
        other is not null &&
        Comparer.Equals(other.Comparer) &&
        IntervalEngine.IntervalsEqual(this, other, Comparer);

    public bool Equals(CompactValueInterval<T> other) =>
        IntervalEngine.IntervalsEqual(this, other, Comparer);

    public override bool Equals(object? obj) =>
        obj is CompactValueInterval<T> other &&
        Equals(other);

    public override int GetHashCode() =>
        IntervalEngine.GetIntervalHashCode<CompactValueInterval<T>, T>(this, null);

    public override string ToString() =>
        IntervalEngine.ToString<CompactValueInterval<T>, T>(this);

    public string ToString(string? format) => ToString(format, null);

    public string ToString(string? format, IFormatProvider? formatProvider) =>
        IntervalEngine.ToString<CompactValueInterval<T>, T>(this, format, formatProvider);

    static CompactValueInterval<T> Construct(in IntervalBoundary<T> from, in IntervalBoundary<T> to) => new(from, to);
}
