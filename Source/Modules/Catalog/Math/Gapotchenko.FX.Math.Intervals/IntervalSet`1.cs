// Gapotchenko.FX
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Gapotchenko.FX.Math.Intervals;

/// <summary>
/// Represents a mutable interval set in multi-interval form:
/// a finite union of pairwise disjoint continuous intervals.
/// </summary>
/// <typeparam name="T">The type of values in the interval set.</typeparam>
[DebuggerDisplay("{ToString(),nq}")]
public sealed class IntervalSet<T> : IMultiInterval<T>, IEquatable<IntervalSet<T>>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="IntervalSet{T}"/> class
    /// that is empty and uses the default comparer for the interval set type.
    /// </summary>
    public IntervalSet() :
        this([], Comparer<T>.Default)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="IntervalSet{T}"/> class
    /// from the specified sequence of intervals.
    /// </summary>
    /// <param name="intervals">The intervals forming the set.</param>
    /// <exception cref="ArgumentNullException"><paramref name="intervals"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// An interval in the <paramref name="intervals"/> sequence is <see langword="null"/> or uses an incompatible comparer.
    /// </exception>
    public IntervalSet(params IEnumerable<IInterval<T>> intervals)
    {
        ArgumentNullException.ThrowIfNull(intervals);

        var source = new List<IInterval<T>>();
        IComparer<T>? comparer = null;

        foreach (var interval in intervals)
        {
            if (interval is null)
                throw new ArgumentException("The interval sequence contains a null interval.", nameof(intervals));

            if (comparer == null)
                comparer = interval.Comparer;
            else
                ValidateComparerCompatibility(comparer, interval.Comparer, nameof(intervals));

            source.Add(interval);
        }

        Comparer = comparer ?? Comparer<T>.Default;
        m_Components = Normalize(source, Comparer);
    }

    IntervalSet(Interval<T>[] components, IComparer<T> comparer)
    {
        Comparer = comparer;
        m_Components = components;
    }

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    Interval<T>[] m_Components;

    /// <inheritdoc/>
    public IComparer<T> Comparer { get; }

    IEnumerable<IInterval<T>> IIntervalSet<T>.Components => Components;

    IEnumerable<IInterval> IIntervalSet.Components => Components;

    /// <summary>
    /// Gets the continuous interval components forming the set.
    /// </summary>
    public IReadOnlyList<Interval<T>> Components =>
        m_ComponentsView ??= Array.AsReadOnly(m_Components);

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    IReadOnlyList<Interval<T>>? m_ComponentsView;

    /// <inheritdoc/>
    public bool IsEmpty => m_Components.Length == 0;

    /// <summary>
    /// Gets a value indicating whether the interval set contains every value.
    /// </summary>
    public bool IsInfinite =>
        m_Components is [var component] &&
        component.IsInfinite;

    /// <inheritdoc/>
    public bool IsDegenerate =>
        m_Components is [var component] &&
        component.IsDegenerate;

    /// <inheritdoc/>
    public bool Contains(T value)
    {
        var components = m_Components;

        int lo = 0;
        int hi = components.Length - 1;

        while (lo <= hi)
        {
            int i = lo + ((hi - lo) >> 1);
            int c = components[i].CompareTo(value);

            if (c < 0)
                lo = i + 1;
            else if (c > 0)
                hi = i - 1;
            else
                return true;
        }

        return false;
    }

#if !TFF_DEFAULT_INTERFACE
    bool IIntervalSet.Contains(object? value) => IntervalEngine.ContainsUntyped<IntervalSet<T>, T>(this, value);
#endif

    /// <summary>
    /// Creates a copy of the current interval set.
    /// </summary>
    /// <returns>A new interval set equivalent to the current interval set.</returns>
    public IntervalSet<T> Clone() => new(m_Components, Comparer);

    IMultiInterval<T> ICloneable<IMultiInterval<T>>.Clone() => Clone();

    object ICloneable.Clone() => Clone();

    /// <inheritdoc/>
    public void Clear() => ReplaceWith([]);

    /// <inheritdoc/>
    public void UnionWith(IIntervalSet<T> other) => ReplaceWith(Union(other));

    /// <inheritdoc/>
    public void IntersectWith(IIntervalSet<T> other) => ReplaceWith(Intersect(other));

    /// <inheritdoc/>
    public void ExceptWith(IIntervalSet<T> other) => ReplaceWith(Except(other));

    /// <inheritdoc/>
    public void SymmetricExceptWith(IIntervalSet<T> other) => ReplaceWith(SymmetricExcept(other));

    /// <inheritdoc/>
    public void ComplementWith() => ReplaceWith(Complement());

    /// <summary>
    /// Produces the union of the current and specified interval sets.
    /// </summary>
    /// <param name="other">The interval set to produce the union with.</param>
    /// <returns>A new interval set representing the union.</returns>
    public IntervalSet<T> Union(IIntervalSet<T> other)
    {
        ValidateOperand(other);

        if (IsEmpty)
            return Copy(other);
        if (other.IsEmpty || ReferenceEquals(this, other))
            return Clone();

        return Create(
            Components.Cast<IInterval<T>>().Concat(other.Components),
            Comparer);
    }

    /// <summary>
    /// Produces the intersection of the current and specified interval sets.
    /// </summary>
    /// <param name="other">The interval set to produce the intersection with.</param>
    /// <returns>A new interval set representing the intersection.</returns>
    public IntervalSet<T> Intersect(IIntervalSet<T> other)
    {
        ValidateOperand(other);

        if (IsEmpty || other.IsEmpty)
            return Empty(Comparer);
        if (ReferenceEquals(this, other))
            return Clone();

        var x = m_Components;
        var y = Materialize(other);
        var result = new List<IInterval<T>>();

        int i = 0;
        int j = 0;

        while (i < x.Length && j < y.Length)
        {
            var a = x[i];
            var b = y[j];
            var intersection = a.Intersect(b);

            if (!intersection.IsEmpty)
                result.Add(intersection);

            int c = CompareToBoundary(a.To, b.To, Comparer);
            if (c <= 0)
                ++i;
            if (c >= 0)
                ++j;
        }

        return Create(result, Comparer);
    }

    /// <summary>
    /// Produces the set difference between the current and specified interval sets.
    /// </summary>
    /// <param name="other">The interval set whose values are to be removed.</param>
    /// <returns>A new interval set representing the difference.</returns>
    public IntervalSet<T> Except(IIntervalSet<T> other)
    {
        ValidateOperand(other);

        if (IsEmpty || other.IsEmpty)
            return Clone();
        if (ReferenceEquals(this, other))
            return Empty(Comparer);

        var subtractors = Materialize(other);
        var result = new List<IInterval<T>>();

        foreach (var component in m_Components)
        {
            var fragments = new List<Interval<T>> { component };

            foreach (var subtractor in subtractors)
            {
                if (fragments.Count == 0)
                    break;

                var next = new List<Interval<T>>(fragments.Count + 1);
                foreach (var fragment in fragments)
                    Subtract(fragment, subtractor, next);
                fragments = next;
            }

            result.AddRange(fragments);
        }

        return Create(result, Comparer);
    }

    /// <summary>
    /// Produces the symmetric difference of the current and specified interval sets.
    /// </summary>
    /// <param name="other">The interval set to produce the symmetric difference with.</param>
    /// <returns>A new interval set representing the symmetric difference.</returns>
    public IntervalSet<T> SymmetricExcept(IIntervalSet<T> other)
    {
        ValidateOperand(other);

        return Union(other).Except(Intersect(other));
    }

    /// <summary>
    /// Produces the complement of the current interval set.
    /// </summary>
    /// <returns>A new interval set containing every value not present in the current set.</returns>
    public IntervalSet<T> Complement() => Infinite(Comparer).Except(this);

    IReadOnlyMultiInterval<T> IReadOnlyMultiInterval<T>.Union(IIntervalSet<T> other) => Union(other);

    IMultiInterval<T> IMultiInterval<T>.Union(IIntervalSet<T> other) => Union(other);

    IReadOnlyMultiInterval<T> IReadOnlyMultiInterval<T>.Intersect(IIntervalSet<T> other) => Intersect(other);

    IMultiInterval<T> IMultiInterval<T>.Intersect(IIntervalSet<T> other) => Intersect(other);

    IReadOnlyMultiInterval<T> IReadOnlyMultiInterval<T>.Except(IIntervalSet<T> other) => Except(other);

    IMultiInterval<T> IMultiInterval<T>.Except(IIntervalSet<T> other) => Except(other);

    IReadOnlyMultiInterval<T> IReadOnlyMultiInterval<T>.SymmetricExcept(IIntervalSet<T> other) => SymmetricExcept(other);

    IMultiInterval<T> IMultiInterval<T>.SymmetricExcept(IIntervalSet<T> other) => SymmetricExcept(other);

    IReadOnlyMultiInterval<T> IReadOnlyMultiInterval<T>.Complement() => Complement();

    IMultiInterval<T> IMultiInterval<T>.Complement() => Complement();

    /// <inheritdoc/>
    public bool IsSubsetOf(IIntervalSet<T> other) => Except(other).IsEmpty;

    /// <inheritdoc/>
    public bool IsProperSubsetOf(IIntervalSet<T> other) =>
        IsSubsetOf(other) && !SetEquals(other);

    /// <inheritdoc/>
    public bool IsSupersetOf(IIntervalSet<T> other)
    {
        ValidateOperand(other);
        return Copy(other).Except(this).IsEmpty;
    }

    /// <inheritdoc/>
    public bool IsProperSupersetOf(IIntervalSet<T> other) =>
        IsSupersetOf(other) && !SetEquals(other);

    /// <inheritdoc/>
    public bool Overlaps(IIntervalSet<T> other) => !Intersect(other).IsEmpty;

    /// <summary>
    /// Determines whether the current and specified interval sets represent the same set of values.
    /// </summary>
    public bool SetEquals(IIntervalSet<T>? other)
    {
        if (ReferenceEquals(this, other))
            return true;
        if (other is null || !Comparer.Equals(other.Comparer))
            return false;

        using var e = other.Components.GetEnumerator();
        foreach (var component in m_Components)
        {
            if (!e.MoveNext() || !component.IntervalEquals(e.Current))
                return false;
        }

        return !e.MoveNext();
    }

    /// <inheritdoc/>
    public bool Equals(IntervalSet<T>? other) => SetEquals(other);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is IntervalSet<T> other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var component in m_Components)
            hash.Add(component.GetHashCode());
        return hash.ToHashCode();
    }

    /// <inheritdoc/>
    public override string ToString()
    {
        return IsEmpty
            ? "∅"
            : string.Join(" ∪ ", m_Components.AsEnumerable());
    }

    void ValidateOperand(
        IIntervalSet<T>? other,
        [CallerArgumentExpression(nameof(other))] string? parameterName = null)
    {
        ArgumentNullException.ThrowIfNull(other, parameterName);

        ValidateComparerCompatibility(Comparer, other.Comparer, parameterName);
    }

    IntervalSet<T> Copy(IIntervalSet<T> value)
    {
        if (value is IntervalSet<T> set)
            return set.Clone();
        else
            return Create(value.Components, Comparer);
    }

    void ReplaceWith(IntervalSet<T> value) => ReplaceWith(value.m_Components);

    void ReplaceWith(Interval<T>[] components)
    {
        m_Components = components;
        m_ComponentsView = null;
    }

    Interval<T>[] Materialize(IIntervalSet<T> value)
    {
        if (value is IntervalSet<T> set)
            return set.m_Components;
        else
            return Normalize(value.Components, Comparer);
    }

    static IntervalSet<T> Create(IEnumerable<IInterval<T>> intervals, IComparer<T> comparer) =>
        new(Normalize(intervals, comparer), comparer);

    static IntervalSet<T> Empty(IComparer<T> comparer) => new([], comparer);

    static IntervalSet<T> Infinite(IComparer<T> comparer) =>
        new(
            [new Interval<T>(IntervalBoundary<T>.NegativeInfinity, IntervalBoundary<T>.PositiveInfinity, comparer)],
            comparer);

    static Interval<T>[] Normalize(IEnumerable<IInterval<T>> intervals, IComparer<T> comparer)
    {
        var components = new List<Interval<T>>();

        foreach (var interval in intervals)
        {
            if (interval is null)
                throw new ArgumentException("The interval sequence contains a null interval.");

            ValidateComparerCompatibility(comparer, interval.Comparer, null);
            if (!interval.IsEmpty)
            {
                components.Add(
                    interval is Interval<T> concrete && ReferenceEquals(concrete.Comparer, comparer) ?
                        concrete :
                        new Interval<T>(interval.From, interval.To, comparer));
            }
        }

        if (components.Count == 0)
            return [];

        components.Sort(
            (x, y) =>
            {
                int c = CompareFromBoundary(x.From, y.From, comparer);
                return c != 0 ? c : CompareToBoundary(x.To, y.To, comparer);
            });

        var result = new List<Interval<T>>(components.Count);
        var current = components[0];

        for (int i = 1; i < components.Count; ++i)
        {
            var next = components[i];
            if (CanCoalesce(current, next, comparer))
            {
                var to = CompareToBoundary(current.To, next.To, comparer) >= 0 ? current.To : next.To;
                current = new Interval<T>(current.From, to, comparer);
            }
            else
            {
                result.Add(current);
                current = next;
            }
        }

        result.Add(current);
        return [.. result];
    }

    static bool CanCoalesce(Interval<T> left, Interval<T> right, IComparer<T> comparer)
    {
        if (left.To.Kind is IntervalBoundaryKind.PositiveInfinity)
            return true;

        int c = CompareLimit(left.To, right.From, comparer);
        return
            c > 0 ||
            c == 0 &&
            (left.To.Kind is IntervalBoundaryKind.Inclusive || right.From.Kind is IntervalBoundaryKind.Inclusive);
    }

    static void Subtract(Interval<T> source, Interval<T> subtractor, List<Interval<T>> result)
    {
        var intersection = source.Intersect(subtractor);
        if (intersection.IsEmpty)
        {
            result.Add(source);
            return;
        }

        if (intersection.From.Kind is not IntervalBoundaryKind.NegativeInfinity)
        {
            var left = new Interval<T>(source.From, ComplementTo(intersection.From), source.Comparer);
            if (!left.IsEmpty)
                result.Add(left);
        }

        if (intersection.To.Kind is not IntervalBoundaryKind.PositiveInfinity)
        {
            var right = new Interval<T>(ComplementFrom(intersection.To), source.To, source.Comparer);
            if (!right.IsEmpty)
                result.Add(right);
        }
    }

    static IntervalBoundary<T> ComplementFrom(IntervalBoundary<T> boundary) =>
        boundary.Kind switch
        {
            IntervalBoundaryKind.Inclusive => IntervalBoundary.Exclusive(boundary.Value),
            IntervalBoundaryKind.Exclusive => IntervalBoundary.Inclusive(boundary.Value),
            _ => boundary
        };

    static IntervalBoundary<T> ComplementTo(IntervalBoundary<T> boundary) => ComplementFrom(boundary);

    static int CompareFromBoundary(IntervalBoundary<T> x, IntervalBoundary<T> y, IComparer<T> comparer)
    {
        int c = CompareLimit(x, y, comparer);
        if (c != 0)
            return c;

        return CompareFromKind(x.Kind, y.Kind);
    }

    static int CompareToBoundary(IntervalBoundary<T> x, IntervalBoundary<T> y, IComparer<T> comparer)
    {
        int c = CompareLimit(x, y, comparer);
        if (c != 0)
            return c;

        return CompareToKind(x.Kind, y.Kind);
    }

    static int CompareLimit(IntervalBoundary<T> x, IntervalBoundary<T> y, IComparer<T> comparer)
    {
        if (x.Kind == y.Kind && x.Kind is IntervalBoundaryKind.NegativeInfinity or IntervalBoundaryKind.PositiveInfinity)
            return 0;
        if (x.Kind is IntervalBoundaryKind.NegativeInfinity || y.Kind is IntervalBoundaryKind.PositiveInfinity)
            return -1;
        if (x.Kind is IntervalBoundaryKind.PositiveInfinity || y.Kind is IntervalBoundaryKind.NegativeInfinity)
            return 1;
        return comparer.Compare(x.Value, y.Value);
    }

    static int CompareFromKind(IntervalBoundaryKind x, IntervalBoundaryKind y) =>
        GetFromKindOrder(x).CompareTo(GetFromKindOrder(y));

    static int CompareToKind(IntervalBoundaryKind x, IntervalBoundaryKind y) =>
        GetToKindOrder(x).CompareTo(GetToKindOrder(y));

    static int GetFromKindOrder(IntervalBoundaryKind kind) =>
        kind switch
        {
            IntervalBoundaryKind.NegativeInfinity => 0,
            IntervalBoundaryKind.Inclusive => 1,
            IntervalBoundaryKind.Exclusive => 2,
            IntervalBoundaryKind.PositiveInfinity => 3,
            _ => throw new InvalidOperationException()
        };

    static int GetToKindOrder(IntervalBoundaryKind kind) =>
        kind switch
        {
            IntervalBoundaryKind.NegativeInfinity => 0,
            IntervalBoundaryKind.Exclusive => 1,
            IntervalBoundaryKind.Inclusive => 2,
            IntervalBoundaryKind.PositiveInfinity => 3,
            _ => throw new InvalidOperationException()
        };

    static void ValidateComparerCompatibility(
        IComparer<T> comparer,
        IComparer<T> other,
        string? parameterName)
    {
        if (!comparer.Equals(other))
        {
            throw new ArgumentException(
                "The interval uses an incompatible comparer.",
                parameterName);
        }
    }
}
