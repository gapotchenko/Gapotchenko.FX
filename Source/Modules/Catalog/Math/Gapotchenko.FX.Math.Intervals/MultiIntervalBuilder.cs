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
            m_PointList = [];

        Comparer = effectiveComparer;
        m_RangeComparer = new IntervalModelComparer<T>(effectiveComparer);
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
            MultiIntervalEngine.Contains(m_Ranges, value, Comparer);
        return contains ^ m_Inverted;
    }

    /// <summary>
    /// Unites the multi-interval under construction with the specified interval.
    /// </summary>
    /// <typeparam name="TInterval">The type of the specified interval.</typeparam>
    /// <param name="interval">The interval to unite with.</param>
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
    /// Excepts the specified interval from the multi-interval under construction.
    /// </summary>
    /// <typeparam name="TInterval">The type of the specified interval.</typeparam>
    /// <param name="interval">The interval to except.</param>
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
                ClearCore();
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
        {
            IncludePoint(interval.From.Value);
        }
        else
        {
            var range = ExtendThroughPoints(interval);
            AbsorbPoints(range);
            m_Ranges.Add(range);
            NormalizeRanges();
        }
    }

    void IncludePoint(T value)
    {
        var boundary = IntervalBoundary.Inclusive(value);
        var point = new IntervalModel<T>(boundary, boundary);

        int i = m_Ranges.BinarySearch(point, m_RangeComparer);
        if (i >= 0)
            return;
        i = ~i;

        bool canCoalesce =
            i > 0 && MultiIntervalEngine.CanCoalesce(m_Ranges[i - 1], point, Comparer) ||
            i < m_Ranges.Count && MultiIntervalEngine.CanCoalesce(point, m_Ranges[i], Comparer);

        if (!canCoalesce)
        {
            AddPoint(value);
            return;
        }

        RemovePoint(value);
        m_Ranges.Add(ExtendThroughPoints(point));
        NormalizeRanges();
    }

    IntervalModel<T> ExtendThroughPoints(in IntervalModel<T> range)
    {
        if (!IntervalEngine.HasDiscreteOrder(Comparer))
            return range;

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

            while (IntervalEngine.TryStepDiscrete(value, Comparer, forward, out var next) && RemovePoint(next))
            {
                value = next;
                boundary = IntervalBoundary.Inclusive(value);
            }
            return boundary;
        }
    }

    bool StoredCoversDomain =>
        m_Ranges is [var range] && MultiIntervalEngine.CoversDomain(range, Comparer) ||
        IntervalEngine.HasDiscreteOrder(Comparer) && Points.Count == IntervalEngine.GetDiscreteDomainSize<T>();

    void AbsorbPoints<TInterval>(in TInterval interval)
        where TInterval : IIntervalModel<T>
    {
        var model = new IntervalModel<T>(interval.From, interval.To);

        m_PointBuffer.Clear();
        foreach (var point in Points)
        {
            if (Touches(point))
                m_PointBuffer.Add(point);
        }

        foreach (var point in m_PointBuffer)
        {
            RemovePoint(point);

            var boundary = IntervalBoundary.Inclusive(point);
            m_Ranges.Add(new(boundary, boundary));
        }

        m_PointBuffer.Clear();

        bool Touches(T point)
        {
            var boundary = IntervalBoundary.Inclusive(point);
            var pointModel = new IntervalModel<T>(boundary, boundary);

            return
                IntervalEngine.Contains(model, point, Comparer) ||
                IntervalBoundaryEngine.CompareFromBoundaries(model.From, point, Comparer) > 0 &&
                    MultiIntervalEngine.CanCoalesce(pointModel, model, Comparer) ||
                IntervalBoundaryEngine.CompareToBoundaries(model.To, point, Comparer) < 0 &&
                    MultiIntervalEngine.CanCoalesce(model, pointModel, Comparer);
        }
    }

    void Exclude<TInterval>(in TInterval interval)
        where TInterval : IIntervalModel<T>
    {
        if (MultiIntervalEngine.CoversDomain(interval, Comparer))
        {
            ClearModels();
            return;
        }

        RemovePoints(interval);

        m_RangeBuffer.Clear();
        foreach (var range in m_Ranges)
            MultiIntervalEngine.Subtract(range, interval, m_RangeBuffer, Comparer);

        (m_Ranges, m_RangeBuffer) = (m_RangeBuffer, m_Ranges);
        ConvertDegenerateRangesToPoints();
    }

    void NormalizeRanges()
    {
        m_Ranges.Sort(m_RangeComparer);
        if (m_Ranges.Count < 2)
            return;

        int writeIndex = 0;
        var current = m_Ranges[0];
        for (int i = 1; i < m_Ranges.Count; ++i)
        {
            var next = m_Ranges[i];
            if (MultiIntervalEngine.CanCoalesce(current, next, Comparer))
            {
                current = MultiIntervalEngine.Coalesce(current, next, Comparer);
            }
            else
            {
                m_Ranges[writeIndex++] = current;
                current = next;
            }
        }
        m_Ranges[writeIndex++] = current;

        if (writeIndex < m_Ranges.Count)
            m_Ranges.RemoveRange(writeIndex, m_Ranges.Count - writeIndex);
    }

    void ConvertDegenerateRangesToPoints()
    {
        for (int i = m_Ranges.Count - 1; i >= 0; --i)
        {
            var range = m_Ranges[i];
            if (IntervalEngine.IsDegenerate(range, Comparer))
            {
                m_Ranges.RemoveAt(i);
                AddPoint(range.From.Value);
            }
        }
    }

    void AddPoint(T value)
    {
        if (MultiIntervalEngine.Contains(m_Ranges, value, Comparer))
            return;

        if (m_PointSet is not null)
        {
            m_PointSet.Add(value);
        }
        else
        {
            int i = m_PointList!.BinarySearch(value, Comparer);
            if (i < 0)
                m_PointList.Insert(~i, value);
        }
    }

    bool ContainsPoint(T value) =>
        m_PointSet?.Contains(value) ??
        m_PointList!.BinarySearch(value, Comparer) >= 0;

    bool RemovePoint(T value)
    {
        if (m_PointSet is not null)
        {
            return m_PointSet.Remove(value);
        }
        else
        {
            int i = m_PointList!.BinarySearch(value, Comparer);
            if (i < 0)
                return false;
            m_PointList.RemoveAt(i);
            return true;
        }
    }

    void RemovePoints<TInterval>(TInterval interval)
        where TInterval : IIntervalModel<T>
    {
        if (m_PointSet is not null)
            m_PointSet.ExceptWith([.. m_PointSet.Where(IsHit)]);
        else
            m_PointList!.RemoveAll(IsHit);

        bool IsHit(T point) => IntervalEngine.Contains(interval, point, Comparer);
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
            Include(model);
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

    IReadOnlyCollection<T> Points => (IReadOnlyCollection<T>?)m_PointSet ?? m_PointList!;

    void ClearModels()
    {
        m_PointSet?.Clear();
        m_PointList?.Clear();
        m_PointBuffer.Clear();
        m_Ranges.Clear();
        m_RangeBuffer.Clear();
    }

    readonly HashSet<T>? m_PointSet;
    readonly List<T>? m_PointList;
    readonly List<T> m_PointBuffer = [];

    List<IntervalModel<T>> m_Ranges = [];
    List<IntervalModel<T>> m_RangeBuffer = [];

    readonly IComparer<IntervalModel<T>> m_RangeComparer;

    #endregion
}
