// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Math.Intervals.Engines;
using Gapotchenko.FX.Math.Intervals.Utils;
using System.Diagnostics;

namespace Gapotchenko.FX.Math.Intervals;

/// <summary>
/// Provides an efficient mutable construction facility for immutable multi-intervals.
/// </summary>
/// <typeparam name="T">The type of values in a multi-interval.</typeparam>
[DebuggerDisplay("{ToMultiInterval(),nq}")]
public sealed class MultiIntervalBuilder<T>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MultiIntervalBuilder{T}"/> class.
    /// </summary>
    /// <param name="comparer">
    /// The comparer to use, or <see langword="null"/> to use the default comparer for type <typeparamref name="T"/>.
    /// </param>
    public MultiIntervalBuilder(IComparer<T>? comparer = null)
    {
        var actualComparer = Empty.Nullify(comparer);
        var effectiveComparer = actualComparer ?? Comparer<T>.Default;

        var equalityComparer = actualComparer is null
            ? EqualityComparer<T>.Default
            : actualComparer as IEqualityComparer<T>;

        if (equalityComparer is not null)
            m_PointSet = [with(equalityComparer)];
        else
            m_OrderedPoints = [with(effectiveComparer)];

        Comparer = effectiveComparer;
        m_Ranges = new(new IntervalModelComparer<T>(effectiveComparer));
    }

    /// <summary>
    /// Gets the comparer used by the builder.
    /// </summary>
    public IComparer<T> Comparer { get; }

    /// <summary>
    /// Gets a value indicating whether the multi-interval under construction is empty.
    /// </summary>
    public bool IsEmpty => !m_Inverted && ModelCount == 0;

    /// <summary>
    /// Determines whether the multi-interval under construction contains the specified value.
    /// </summary>
    /// <param name="value">The value to locate.</param>
    public bool Contains(T value)
    {
        bool contains =
            ContainsPoint(value) ||
            m_Ranges.TryGetFloor(new(IntervalBoundary.Inclusive(value), IntervalBoundary<T>.PositiveInfinity), out var range) &&
                IntervalEngine.Contains(range, value, Comparer);
        return contains ^ m_Inverted;
    }

    /// <summary>
    /// Unites the multi-interval under construction with the specified interval set.
    /// </summary>
    /// <param name="intervalSet">The interval set to unite with.</param>
    public void UnionWith(IIntervalSet<T> intervalSet)
    {
        ArgumentNullException.ThrowIfNull(intervalSet);
        IntervalEngine.ValidateComparerCompatibility(intervalSet, Comparer);

        foreach (var component in intervalSet.Components)
            UnionWith(component);
    }

    /// <summary>
    /// Unites the multi-interval under construction with the specified interval.
    /// </summary>
    /// <typeparam name="TInterval">The type of the specified interval.</typeparam>
    /// <param name="interval">The interval to unite with.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void UnionWith<TInterval>(in TInterval interval)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(interval);
        IntervalEngine.ValidateComparerCompatibility(interval, Comparer, nameof(interval));

        if (!MultiIntervalEngine.TryCreateComponent(interval.From, interval.To, Comparer, out var component))
            return;

        InvalidateSnapshot();
        if (IntervalEngine.IsInfinite<IntervalModel<T>, T>(component))
            MakeInfinite();
        else if (m_Inverted)
            Exclude(component);
        else
            Include(component);
    }

    /// <summary>
    /// Excepts the specified interval set from the multi-interval under construction.
    /// </summary>
    /// <param name="intervalSet">The interval set to except.</param>
    public void ExceptWith(IIntervalSet<T> intervalSet)
    {
        ArgumentNullException.ThrowIfNull(intervalSet);
        IntervalEngine.ValidateComparerCompatibility(intervalSet, Comparer);

        foreach (var component in intervalSet.Components)
            ExceptWith(component);
    }

    /// <summary>
    /// Excepts the specified interval from the multi-interval under construction.
    /// </summary>
    /// <typeparam name="TInterval">The type of the specified interval.</typeparam>
    /// <param name="interval">The interval to except.</param>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void ExceptWith<TInterval>(in TInterval interval)
        where TInterval : IInterval<T>
    {
        ArgumentNullException.ThrowIfNull(interval);
        IntervalEngine.ValidateComparerCompatibility(interval, Comparer, nameof(interval));

        if (!MultiIntervalEngine.TryCreateComponent(interval.From, interval.To, Comparer, out var component))
            return;

        InvalidateSnapshot();
        if (m_Inverted)
        {
            if (MultiIntervalEngine.CoversDomain(component, Comparer))
            {
                ClearCore();
            }
            else
            {
                Include(component);
                if (StoredCoversDomain)
                    ClearCore();
            }
        }
        else
        {
            Exclude(component);
        }
    }

    /// <summary>
    /// Intersects the multi-interval under construction with the specified interval set.
    /// </summary>
    /// <param name="intervalSet">The interval set to intersect with.</param>
    public void IntersectWith(IIntervalSet<T> intervalSet)
    {
        ArgumentNullException.ThrowIfNull(intervalSet);
        IntervalEngine.ValidateComparerCompatibility(intervalSet, Comparer);

        ReplaceWith(ToMultiInterval().Intersect(intervalSet));
    }

    /// <summary>
    /// Modifies the multi-interval under construction to contain only elements present in either it or the specified interval set, but not both.
    /// </summary>
    /// <param name="intervalSet">The interval set to symmetrically except with.</param>
    public void SymmetricExceptWith(IIntervalSet<T> intervalSet)
    {
        ArgumentNullException.ThrowIfNull(intervalSet);
        IntervalEngine.ValidateComparerCompatibility(intervalSet, Comparer);

        ReplaceWith(ToMultiInterval().SymmetricExcept(intervalSet));
    }

    /// <summary>
    /// Complements the multi-interval under construction.
    /// </summary>
    /// <inheritdoc cref="IMultiInterval{T}.Complement" path="/remarks"/>
    public void Complement()
    {
        if (!m_Inverted && StoredCoversDomain)
            ClearCore();
        else
            m_Inverted = !m_Inverted;

        InvalidateSnapshot();
    }

    /// <summary>
    /// Removes all elements from the multi-interval under construction.
    /// </summary>
    public void Clear()
    {
        ClearCore();
        InvalidateSnapshot();
    }

    void Include(in IntervalModel<T> interval)
    {
        if (IntervalEngine.IsDegenerate(interval, Comparer))
            IncludePoint(interval.From.Value);
        else
            IncludeRange(interval);
    }

    void IncludeRange(in IntervalModel<T> interval)
    {
        var merged = interval;
        if (Points.Count != 0)
        {
            GetOrderedPoints();
            merged = ExtendThroughPoints(interval);
            RemovePoints(merged);
        }

        if (m_Ranges.TryGetFloor(merged, out var previous) &&
            MultiIntervalEngine.CanCoalesce(previous, merged, Comparer))
        {
            m_Ranges.Remove(previous);
            merged = MultiIntervalEngine.Coalesce(previous, merged, Comparer);
        }

        while (m_Ranges.TryGetCeiling(merged, out var next) &&
            MultiIntervalEngine.CanCoalesce(merged, next, Comparer))
        {
            m_Ranges.Remove(next);
            merged = MultiIntervalEngine.Coalesce(merged, next, Comparer);
        }

        m_Ranges.Add(merged);
    }

    void IncludePoint(T value)
    {
        var boundary = IntervalBoundary.Inclusive(value);
        var point = new IntervalModel<T>(boundary, boundary);

        bool canCoalesce =
            m_Ranges.TryGetFloor(point, out var previous) && MultiIntervalEngine.CanCoalesce(previous, point, Comparer) ||
            m_Ranges.TryGetCeiling(point, out var next) && MultiIntervalEngine.CanCoalesce(point, next, Comparer) ||
            // Adjacent discrete points coalesce into a range, as they do in a multi-interval.
            IntervalEngine.HasDiscreteOrder(Comparer) &&
                (IntervalEngine.TryStepDiscrete(value, Comparer, forward: false, out var below) && ContainsPoint(below) ||
                IntervalEngine.TryStepDiscrete(value, Comparer, forward: true, out var above) && ContainsPoint(above));

        if (!canCoalesce)
        {
            AddPoint(value);
            return;
        }

        IncludeRange(point);
    }

    IntervalModel<T> ExtendThroughPoints(in IntervalModel<T> range)
    {
        bool discrete = IntervalEngine.HasDiscreteOrder(Comparer);
        var from = ExtendBoundary(range.From, forward: false);
        var to = ExtendBoundary(range.To, forward: true);
        return new(from, to);

        IntervalBoundary<T> ExtendBoundary(IntervalBoundary<T> boundary, bool forward)
        {
            if (!boundary.HasValue)
                return boundary;

            var value = boundary.Value;
            if (boundary.Kind is IntervalBoundaryKind.Exclusive)
            {
                if (!RemovePoint(value))
                    return boundary;
                boundary = IntervalBoundary.Inclusive(value);
            }

            while (discrete && IntervalEngine.TryStepDiscrete(value, Comparer, forward, out var next) && RemovePoint(next))
            {
                value = next;
                boundary = IntervalBoundary.Inclusive(value);
            }
            return boundary;
        }
    }

    // Adjacent discrete points coalesce into ranges, so individual points never cover the domain.
    bool StoredCoversDomain =>
        m_Ranges.Count == 1 && m_Ranges.TryGetFirst(out var range) && MultiIntervalEngine.CoversDomain(range, Comparer);

    void Exclude(in IntervalModel<T> interval)
    {
        if (MultiIntervalEngine.CoversDomain(interval, Comparer))
        {
            ClearModels();
            return;
        }

        RemovePoints(interval);

        if (!m_Ranges.TryGetFloor(interval, out var range) && !m_Ranges.TryGetCeiling(interval, out range))
            return;

        do
        {
            if (IntervalBoundaryEngine.CompareBoundaries(range.From, interval.To, Comparer) > 0)
                break;
            if (!MultiIntervalEngine.TrySubtract(range, interval, Comparer, out var left, out var right))
                continue;

            m_Ranges.Remove(range);
            if (left is { } leading)
                AddComponent(leading);
            if (right is { } trailing)
            {
                AddComponent(trailing);
                break;
            }
        }
        while (m_Ranges.TryGetCeiling(range, out range, inclusive: false));
    }

    void AddComponent(in IntervalModel<T> component)
    {
        if (IntervalEngine.IsDegenerate(component, Comparer))
            AddPoint(component.From.Value);
        else
            m_Ranges.Add(component);
    }

    void AddPoint(T value)
    {
        if (m_PointSet is not null)
            m_PointSet.Add(value);
        else
            m_OrderedPoints!.Add(value);
    }

    bool ContainsPoint(T value) => m_PointSet?.Contains(value) ?? m_OrderedPoints!.Contains(value);

    bool RemovePoint(T value) => m_PointSet?.Remove(value) ?? m_OrderedPoints!.Remove(value);

    SortedSet<T> GetOrderedPoints()
    {
        if (m_OrderedPoints is null)
        {
            m_OrderedPoints = new(m_PointSet!, Comparer);
            m_PointSet = null;
        }
        return m_OrderedPoints;
    }

    void RemovePoints(in IntervalModel<T> interval)
    {
        if (Points.Count == 0)
            return;
        if (IntervalEngine.IsDegenerate(interval, Comparer))
        {
            RemovePoint(interval.From.Value);
            return;
        }

        var orderedPoints = GetOrderedPoints();
        var min = orderedPoints.Min!;
        var max = orderedPoints.Max!;
        if (IntervalBoundaryEngine.CompareFromBoundaries(interval.From, max, Comparer) > 0 ||
            IntervalBoundaryEngine.CompareToBoundaries(interval.To, min, Comparer) < 0)
        {
            return;
        }

        var from = interval.From.HasValue ? interval.From.Value : min;
        var to = interval.To.HasValue ? interval.To.Value : max;
        m_PointBuffer.Clear();
        foreach (var point in orderedPoints.GetViewBetween(from, to))
        {
            if (IntervalEngine.Contains(interval, point, Comparer))
                m_PointBuffer.Add(point);
        }

        foreach (var point in m_PointBuffer)
            orderedPoints.Remove(point);
        m_PointBuffer.Clear();
    }

    void ReplaceWith(MultiInterval<T> value)
    {
        ClearCore();

        foreach (var component in value.Components)
        {
            var model = new IntervalModel<T>(component.From, component.To);
            if (IntervalEngine.IsInfinite<IntervalModel<T>, T>(model))
            {
                MakeInfinite();
                break;
            }
            AddComponent(model);
        }

        InvalidateSnapshot();
    }

    #region Snapshot

    void InvalidateSnapshot()
    {
        m_Snapshot = null;
    }

    /// <summary>
    /// Creates an immutable multi-interval snapshot of the current builder state.
    /// </summary>
    public MultiInterval<T> ToMultiInterval()
    {
        if (m_Snapshot is not null)
            return m_Snapshot;

        MultiInterval<T> result;
        if (ModelCount == 0)
        {
            result = m_Inverted ? MultiInterval.Infinite(Comparer) : MultiInterval.Empty(Comparer);
        }
        else
        {
            result = m_Ranges.Count == 0
                ? MultiInterval.FromValues(Points, Comparer)
                : MultiInterval.Create(EnumerateModels(), Comparer);
            if (m_Inverted)
                result = result.Complement();
        }

        return m_Snapshot = result;
    }

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    MultiInterval<T>? m_Snapshot;

    #endregion

    void MakeInfinite()
    {
        ClearModels();
        m_Inverted = true;
    }

    void ClearCore()
    {
        ClearModels();
        m_Inverted = false;
    }

    bool m_Inverted;

    #region Models

    IEnumerable<IntervalModel<T>> EnumerateModels()
    {
        foreach (var range in m_Ranges)
            yield return range;

        foreach (var point in Points)
        {
            var boundary = IntervalBoundary.Inclusive(point);
            yield return new(boundary, boundary);
        }
    }

    int ModelCount => m_Ranges.Count + Points.Count;

    IReadOnlyCollection<T> Points => (IReadOnlyCollection<T>?)m_PointSet ?? m_OrderedPoints!;

    void ClearModels()
    {
        m_PointSet?.Clear();
        m_OrderedPoints?.Clear();
        m_PointBuffer.Clear();
        m_Ranges.Clear();
    }

    HashSet<T>? m_PointSet;
    SortedSet<T>? m_OrderedPoints;
    readonly List<T> m_PointBuffer = [];

    readonly OrderedSet<IntervalModel<T>> m_Ranges;

    #endregion
}
