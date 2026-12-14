// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Collections.Generic;
using Gapotchenko.FX.Math.Intervals.Properties;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;

namespace Gapotchenko.FX.Math.Intervals.Engines;

static partial class MultiIntervalEngine
{
    public delegate TComponent ComponentConstructor<TValue, out TComponent>(
        IntervalBoundary<TValue> from,
        IntervalBoundary<TValue> to,
        IComparer<TValue>? comparer)
        where TComponent : IInterval<TValue>;

    public interface IBackend<TValue, TComponent>
        where TComponent : IInterval<TValue>
    {
        TComponent ConstructComponent(IntervalBoundary<TValue> from, IntervalBoundary<TValue> to, IComparer<TValue>? comparer);

        MultiInterval<TValue> Empty(IComparer<TValue>? comparer);

        MultiInterval<TValue> Infinite(IComparer<TValue>? comparer);

        MultiInterval<TValue> CreateRepresentation(IReadOnlyList<TComponent> components, IComparer<TValue>? comparer);
    }

    #region Normalization

    public static bool TryCreateComponent<T>(
        IntervalBoundary<T> from,
        IntervalBoundary<T> to,
        IComparer<T> comparer,
        out IntervalModel<T> component)
    {
        component = new(from, to);
        return HasValues(from, to, comparer);
    }

    static bool HasValues<T>(IntervalBoundary<T> from, IntervalBoundary<T> to, IComparer<T> comparer)
    {
        return IntervalEngine.HasDiscreteOrder(comparer)
            ? TryGetDiscreteBounds(ref from, ref to, comparer)
            : IntervalBoundaryEngine.CompareBoundaries(from, to, comparer) <= 0;
    }

    /// <summary>
    /// Attempts to produce a canonical multi-interval component from the specified boundaries.
    /// For discrete domains, finite bounds are made inclusive without changing membership.
    /// Returns <see langword="false"/> if the normalized component would be empty.
    /// </summary>
    public static bool TryNormalizeComponent<T>(
        IntervalBoundary<T> from,
        IntervalBoundary<T> to,
        IComparer<T> comparer,
        out IntervalModel<T> component)
    {
        component = default;

        bool discrete = IntervalEngine.HasDiscreteOrder(comparer);
        bool hasValues = discrete
            ? TryGetDiscreteBounds(ref from, ref to, comparer)
            : IntervalBoundaryEngine.CompareBoundaries(from, to, comparer) <= 0;
        if (!hasValues)
            return false;

        if (discrete && !IntervalEngine.IsDegenerate(new IntervalModel<T>(from, to), comparer))
        {
            // A half-infinite interval ending at the first or last value is a singleton.
            if (from.IsInfinity && to.HasValue &&
                !IntervalEngine.TryStepDiscrete(to.Value, comparer, forward: false, out _))
            {
                from = to;
            }
            else if (to.IsInfinity && from.HasValue &&
                !IntervalEngine.TryStepDiscrete(from.Value, comparer, forward: true, out _))
            {
                to = from;
            }
            else
            {
                if (from.HasValue && !IntervalEngine.TryStepDiscrete(from.Value, comparer, forward: false, out _))
                    from = IntervalBoundary<T>.NegativeInfinity;
                if (to.HasValue && !IntervalEngine.TryStepDiscrete(to.Value, comparer, forward: true, out _))
                    to = IntervalBoundary<T>.PositiveInfinity;
            }
        }

        component = new(from, to);
        return true;
    }

    static bool TryGetDiscreteBounds<T>(
        ref IntervalBoundary<T> from,
        ref IntervalBoundary<T> to,
        IComparer<T> comparer)
    {
        if (from.Kind is IntervalBoundaryKind.Exclusive)
        {
            if (!IntervalEngine.TryStepDiscrete(from.Value, comparer, forward: true, out var first))
                return false;
            from = IntervalBoundary.Inclusive(first);
        }
        if (to.Kind is IntervalBoundaryKind.Exclusive)
        {
            if (!IntervalEngine.TryStepDiscrete(to.Value, comparer, forward: false, out var last))
                return false;
            to = IntervalBoundary.Inclusive(last);
        }

        return IntervalBoundaryEngine.CompareBoundaries(from, to, comparer) <= 0;
    }

    public static bool CoversDomain<T, TComponent>(in TComponent component, IComparer<T> comparer)
        where TComponent : IIntervalModel<T>
    {
        return
            IntervalEngine.IsInfinite<TComponent, T>(component) ||
            IntervalEngine.HasDiscreteOrder(comparer) &&
            !HasLeadingValues(component, comparer) &&
            !HasTrailingValues(component, comparer);
    }

    public static bool ContainsSingleValue<T, TComponent>(in TComponent component, IComparer<T> comparer)
        where TComponent : IIntervalModel<T>
    {
        return
            TryNormalizeComponent(component.From, component.To, comparer, out var normalized) &&
            IntervalEngine.IsDegenerate(normalized, comparer);
    }

    static bool HasLeadingValues<T, TComponent>(in TComponent component, IComparer<T> comparer)
        where TComponent : IIntervalModel<T> =>
        !component.From.IsInfinity &&
        HasValues(IntervalBoundary<T>.NegativeInfinity, ComplementBoundary(component.From), comparer);

    static bool HasTrailingValues<T, TComponent>(in TComponent component, IComparer<T> comparer)
        where TComponent : IIntervalModel<T> =>
        !component.To.IsInfinity &&
        HasValues(ComplementBoundary(component.To), IntervalBoundary<T>.PositiveInfinity, comparer);

    public static bool CanInvert<T, TComponent>(IReadOnlyList<TComponent> components, IComparer<T> comparer)
        where TComponent : IIntervalModel<T>
    {
        // An empty exterior hole cannot encode the finite boundary that produced it.
        return
            !IntervalEngine.HasDiscreteOrder(comparer) ||
            (components[0].From.IsInfinity || HasLeadingValues(components[0], comparer)) &&
            (components[^1].To.IsInfinity || HasTrailingValues(components[^1], comparer));
    }

    public static IntervalModel<T> Coalesce<T, TLeft, TRight>(
        in TLeft left,
        in TRight right,
        IComparer<T> comparer)
        where TLeft : IIntervalModel<T>
        where TRight : IIntervalModel<T>
        => new(left.From, IntervalBoundaryEngine.MaxToBoundary(left.To, right.To, comparer));

    public static IReadOnlyList<TComponent> Normalize<TValue, TComponent>(
        IEnumerable<TComponent> components,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
    {
        var source = new List<TComponent>();
        foreach (var component in components)
        {
            if (HasValues(component.From, component.To, comparer))
                source.Add(component);
        }

        if (source.Count == 0)
            return [];

        source.Sort((x, y) => IntervalEngine.CompareBounds(x, y, comparer));

        var result = new List<TComponent>();
        var current = source[0];
        for (int i = 1, n = source.Count; i < n; ++i)
        {
            var next = source[i];
            if (CanCoalesce(current, next, comparer))
            {
                var merged = Coalesce(current, next, comparer);
                current = backend.ConstructComponent(merged.From, merged.To, comparer);
            }
            else
            {
                result.Add(current);
                current = next;
            }
        }
        result.Add(current);

        return result;
    }

    public static IReadOnlyList<TComponent> NormalizeValues<TValue, TComponent>(
        IEnumerable<TValue> values,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
    {
        var source = values.ToList();
        if (source.Count == 0)
            return [];

        source.Sort(comparer);

        var result = new List<TComponent>();
        var from = source[0];
        var to = from;

        for (int i = 1, n = source.Count; i < n; ++i)
        {
            var value = source[i];
            if (comparer.Compare(to, value) == 0)
                continue;

            if (IntervalEngine.AreAdjacent(to, value, comparer))
            {
                to = value;
                continue;
            }

            AddComponent(from, to);
            from = to = value;
        }

        AddComponent(from, to);
        return result;

        void AddComponent(TValue from, TValue to)
        {
            result.Add(
                backend.ConstructComponent(
                    IntervalBoundary.Inclusive(from),
                    IntervalBoundary.Inclusive(to),
                    comparer));
        }
    }

    public static (int DegenerateCount, int RangeCount) GetComplementMetrics<TValue, TComponent>(
        IReadOnlyList<TComponent> components,
        IComparer<TValue> comparer)
        where TComponent : IInterval<TValue>
    {
        int degenerateCount = 0;
        int rangeCount = 0;
        foreach (var component in EnumerateComplementModels(components, comparer))
        {
            if (IntervalEngine.IsDegenerate(component, comparer))
                ++degenerateCount;
            else
                ++rangeCount;
        }

        return (degenerateCount, rangeCount);
    }

    public static IEnumerable<TComponent> EnumerateComplement<TValue, TSource, TComponent>(
        IEnumerable<TSource> components,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TSource : IIntervalModel<TValue>
        where TComponent : IInterval<TValue>
    {
        foreach (var component in EnumerateComplementModels(components, comparer))
            yield return backend.ConstructComponent(component.From, component.To, comparer);
    }

    public static IEnumerable<IntervalModel<TValue>> EnumerateComplementModels<TValue, TSource>(
        IEnumerable<TSource> components,
        IComparer<TValue> comparer)
        where TSource : IIntervalModel<TValue>
    {
        var from = IntervalBoundary<TValue>.NegativeInfinity;
        foreach (var component in components)
        {
            if (component.From.Kind is not IntervalBoundaryKind.NegativeInfinity)
            {
                if (TryCreateComponent(from, ComplementBoundary(component.From), comparer, out var result))
                    yield return result;
            }

            if (component.To.Kind is IntervalBoundaryKind.PositiveInfinity)
                yield break;

            from = ComplementBoundary(component.To);
        }

        if (TryCreateComponent(from, IntervalBoundary<TValue>.PositiveInfinity, comparer, out var last))
            yield return last;
    }

    public static bool CanCoalesce<TValue, TLeft, TRight>(
        in TLeft left,
        in TRight right,
        IComparer<TValue> comparer)
        where TLeft : IIntervalModel<TValue>
        where TRight : IIntervalModel<TValue>
    {
        return
            left.To.Kind is IntervalBoundaryKind.PositiveInfinity ||
            right.From.Kind is IntervalBoundaryKind.NegativeInfinity ||
            !HasValues(ComplementBoundary(left.To), ComplementBoundary(right.From), comparer);
    }

    public static void Subtract<TValue, TInterval, TSubtractor>(
        in TInterval interval,
        in TSubtractor subtractor,
        List<IntervalModel<TValue>> result,
        IComparer<TValue> comparer)
        where TInterval : IIntervalModel<TValue>
        where TSubtractor : IIntervalModel<TValue>
    {
        if (!TrySubtract(interval, subtractor, comparer, out var left, out var right))
        {
            result.Add(new(interval.From, interval.To));
            return;
        }

        if (left is { } leftFragment)
            result.Add(leftFragment);
        if (right is { } rightFragment)
            result.Add(rightFragment);
    }

    static bool TrySubtract<TValue, TInterval, TSubtractor>(
        in TInterval interval,
        in TSubtractor subtractor,
        IComparer<TValue> comparer,
        out IntervalModel<TValue>? left,
        out IntervalModel<TValue>? right)
        where TInterval : IIntervalModel<TValue>
        where TSubtractor : IIntervalModel<TValue>
    {
        left = right = null;
        var intersection = IntersectBounds(interval, subtractor, comparer);
        // A discrete gap may contain no values and still affect the shape of the fragments.
        if (IntervalEngine.IsEmpty(intersection, comparer))
            return false;

        if (intersection.From.Kind is not IntervalBoundaryKind.NegativeInfinity &&
            TryCreateComponent(interval.From, ComplementBoundary(intersection.From), comparer, out var leftFragment))
        {
            left = leftFragment;
        }
        if (intersection.To.Kind is not IntervalBoundaryKind.PositiveInfinity &&
            TryCreateComponent(ComplementBoundary(intersection.To), interval.To, comparer, out var rightFragment))
        {
            right = rightFragment;
        }
        return true;
    }

    static bool TryIntersect<T, TLeft, TRight>(
        in TLeft left,
        in TRight right,
        IComparer<T> comparer,
        out IntervalModel<T> intersection)
        where TLeft : IIntervalModel<T>
        where TRight : IIntervalModel<T>
    {
        intersection = IntersectBounds(left, right, comparer);
        return HasValues(intersection.From, intersection.To, comparer);
    }

    static IntervalModel<T> IntersectBounds<T, TLeft, TRight>(
        in TLeft left,
        in TRight right,
        IComparer<T> comparer)
        where TLeft : IIntervalModel<T>
        where TRight : IIntervalModel<T> =>
        new(
            IntervalBoundaryEngine.MaxFromBoundary(left.From, right.From, comparer),
            IntervalBoundaryEngine.MinToBoundary(left.To, right.To, comparer));

    #endregion

    static bool IsSameInstance<TValue, TIntervalSet>(MultiInterval<TValue> interval, in TIntervalSet other)
        where TIntervalSet : IIntervalSet<TValue>
    {
        return
            !typeof(TIntervalSet).IsValueType &&
            ReferenceEquals(other, interval);
    }

    #region Algebra

    public static bool Contains<TValue, TComponent>(
        IReadOnlyList<TComponent> ranges,
        TValue value,
        IComparer<TValue> comparer)
        where TComponent : IIntervalModel<TValue>
    {
        int lo = 0;
        int hi = ranges.Count - 1;

        while (lo <= hi)
        {
            int i = lo + ((hi - lo) >> 1);
            int c = IntervalEngine.CompareTo(ranges[i], value, comparer);
            if (c < 0)
                lo = i + 1;
            else if (c > 0)
                hi = i - 1;
            else
                return true;
        }

        return false;
    }

    public static bool Contains<TValue>(
        IReadOnlyList<TValue> values,
        TValue value,
        IComparer<TValue> comparer)
    {
        return values.BinarySearch(value, comparer) >= 0;
    }

    public static MultiInterval<TValue> Union<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> intervalComparer,
        IBackend<TValue, TComponent> backend,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(interval, other))
            return interval;

        IntervalEngine.ValidateComparerCompatibility(other, intervalComparer, otherParamName);

        if (other.IsEmpty)
            return interval;

        var components = intervalComponents.Concat(
            ValidateComponents(otherComponents, intervalComparer, otherParamName)
            .Select(interval => backend.ConstructComponent(interval.From, interval.To, intervalComparer)));

        return backend.CreateRepresentation(Normalize(components, intervalComparer, backend), intervalComparer);
    }

    public static MultiInterval<TValue> Intersect<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> intervalComparer,
        IBackend<TValue, TComponent> backend,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(interval, other))
            return interval;

        IntervalEngine.ValidateComparerCompatibility(other, intervalComparer, otherParamName);

        if (interval.IsEmpty)
            return interval;
        if (other.IsEmpty)
            return other is MultiInterval<TValue> multiInterval ? multiInterval : backend.Empty(intervalComparer);

        var result = new List<TComponent>();

        using var x = intervalComponents.GetEnumerator();
        using var y = ValidateComponents(otherComponents, intervalComparer, otherParamName).GetEnumerator();

        bool hasX = x.MoveNext();
        bool hasY = y.MoveNext();
        while (hasX && hasY)
        {
            var a = x.Current;
            var b = y.Current;
            if (TryIntersect(a, b, intervalComparer, out var intersection))
            {
                if (result.Count != 0 && CanCoalesce(result[^1], intersection, intervalComparer))
                {
                    var merged = Coalesce(result[^1], intersection, intervalComparer);
                    result[^1] = backend.ConstructComponent(merged.From, merged.To, intervalComparer);
                }
                else
                {
                    result.Add(backend.ConstructComponent(intersection.From, intersection.To, intervalComparer));
                }
            }

            int c = IntervalBoundaryEngine.CompareToBoundaries(a.To, b.To, intervalComparer);
            if (c <= 0)
                hasX = x.MoveNext();
            if (c >= 0)
                hasY = y.MoveNext();
        }

        return backend.CreateRepresentation(result, intervalComparer);
    }

    public static MultiInterval<TValue> Except<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> intervalComparer,
        IBackend<TValue, TComponent> backend,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        IntervalEngine.ValidateComparerCompatibility(other, intervalComparer, otherParamName);

        if (interval.IsEmpty || other.IsEmpty)
            return interval;
        if (IsSameInstance(interval, other))
            return backend.Empty(intervalComparer);

        var result = new List<TComponent>();
        using var subtractors = ValidateComponents(otherComponents, intervalComparer, otherParamName).GetEnumerator();
        bool hasSubtractor = subtractors.MoveNext();

        foreach (var component in intervalComponents)
        {
            if (!hasSubtractor)
            {
                result.Add(component);
                continue;
            }

            IntervalModel<TValue>? remainder = new IntervalModel<TValue>(component.From, component.To);
            bool clipped = false;
            while (hasSubtractor && remainder is { } fragment)
            {
                var subtractor = subtractors.Current;
                if (TrySubtract(fragment, subtractor, intervalComparer, out var left, out var right))
                {
                    if (left is { } leading)
                        result.Add(backend.ConstructComponent(leading.From, leading.To, intervalComparer));

                    clipped = true;
                    remainder = right;

                    // This subtractor may also reach the next source component.
                    if (remainder is null)
                        break;
                }
                else if (IntervalBoundaryEngine.CompareBoundaries(subtractor.From, fragment.To, intervalComparer) > 0)
                {
                    // Keep the subtractor for a later source component.
                    break;
                }

                hasSubtractor = subtractors.MoveNext();
            }

            if (remainder is { } trailing)
            {
                result.Add(clipped
                    ? backend.ConstructComponent(trailing.From, trailing.To, intervalComparer)
                    : component);
            }
        }

        // Validate the trailing subtractors even when they lie beyond the source.
        while (hasSubtractor)
            hasSubtractor = subtractors.MoveNext();

        return backend.CreateRepresentation(result, intervalComparer);
    }

    public static MultiInterval<TValue> SymmetricExcept<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(interval, other))
            return interval.IsEmpty ? interval : backend.Empty(comparer);

        IntervalEngine.ValidateComparerCompatibility(other, comparer, otherParamName);
        if (other.IsEmpty)
            return interval;

        var result = new List<TComponent>();
        using var x = intervalComponents.GetEnumerator();
        using var y = ValidateComponents(otherComponents, comparer, otherParamName).GetEnumerator();
        bool hasX = x.MoveNext();
        bool hasY = y.MoveNext();

        IntervalModel<TValue>? previousX = null;
        IntervalModel<TValue>? previousY = null;

        // Each overlap finalizes the preceding fragment of the current union run.
        IntervalModel<TValue>? unionRun = null;
        IntervalBoundary<TValue> remainderFrom = default;

        while (hasX || hasY)
        {
            IntervalModel<TValue> next;
            if (hasX && (!hasY || IntervalBoundaryEngine.CompareFromBoundaries(x.Current.From, y.Current.From, comparer) <= 0))
            {
                var component = x.Current;
                next = new(component.From, component.To);
                previousX = next;
                hasX = x.MoveNext();
            }
            else
            {
                var component = y.Current;
                next = new(component.From, component.To);
                previousY = next;
                hasY = y.MoveNext();
            }

            if (unionRun is { } run && CanCoalesce(run, next, comparer))
            {
                unionRun = Coalesce(run, next, comparer);

                // Only the most recent component on the opposite side can overlap the new one.
                if (previousX is { } a && previousY is { } b && TryIntersect(a, b, comparer, out var overlap))
                {
                    if (overlap.From.Kind is not IntervalBoundaryKind.NegativeInfinity)
                        AddFragment(remainderFrom, ComplementBoundary(overlap.From));
                    remainderFrom = ComplementBoundary(overlap.To);
                }
            }
            else
            {
                if (unionRun is { } completed)
                    AddFragment(remainderFrom, completed.To);
                unionRun = next;
                remainderFrom = next.From;
            }
        }

        if (unionRun is { } last)
            AddFragment(remainderFrom, last.To);

        return backend.CreateRepresentation(result, comparer);

        void AddFragment(IntervalBoundary<TValue> from, IntervalBoundary<TValue> to)
        {
            if (from.Kind is not IntervalBoundaryKind.PositiveInfinity && HasValues(from, to, comparer))
                result.Add(backend.ConstructComponent(from, to, comparer));
        }
    }

    public static MultiInterval<TValue> Complement<TValue, TComponent>(
        MultiInterval<TValue> interval,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
    {
        return backend.Infinite(comparer).Except(interval);
    }

    public static bool IsSubsetOf<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(interval, other))
            return true;

        IntervalEngine.ValidateComparerCompatibility(other, comparer, otherParamName);

        return AreComponentsSubsetOf(
            NormalizeMembership(intervalComponents, comparer),
            NormalizeMembership(ValidateComponents(otherComponents, comparer, otherParamName), comparer),
            comparer);
    }

    public static bool IsProperSubsetOf<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        return
            IsSubsetOf(interval, intervalComponents, other, otherComponents, comparer, otherParamName) &&
            !SetEquals(interval, intervalComponents, other, otherComponents, comparer, otherParamName);
    }

    public static bool IsSupersetOf<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(interval, other))
            return true;

        IntervalEngine.ValidateComparerCompatibility(other, comparer, otherParamName);

        return AreComponentsSubsetOf(
            NormalizeMembership(ValidateComponents(otherComponents, comparer, otherParamName), comparer),
            NormalizeMembership(intervalComponents, comparer),
            comparer);
    }

    public static bool IsProperSupersetOf<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        return
            IsSupersetOf(interval, intervalComponents, other, otherComponents, comparer, otherParamName) &&
            !SetEquals(interval, intervalComponents, other, otherComponents, comparer, otherParamName);
    }

    public static bool Overlaps<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(interval, other))
            return !interval.IsEmpty;

        IntervalEngine.ValidateComparerCompatibility(other, comparer, otherParamName);

        using var x = intervalComponents.GetEnumerator();
        using var y = ValidateComponents(otherComponents, comparer, otherParamName).GetEnumerator();

        bool hasX = x.MoveNext();
        bool hasY = y.MoveNext();
        while (hasX && hasY)
        {
            var a = x.Current;
            var b = y.Current;

            if (TryIntersect(a, b, comparer, out _))
                return true;

            int c = IntervalBoundaryEngine.CompareToBoundaries(a.To, b.To, comparer);
            if (c <= 0)
                hasX = x.MoveNext();
            if (c >= 0)
                hasY = y.MoveNext();
        }

        return false;
    }

    public static bool SetEquals<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> intervalComparer,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(interval, other))
            return true;
        if (!intervalComparer.Equals(other.Comparer))
            return false;

        return HaveEqualComponents(
            NormalizeMembership(intervalComponents, intervalComparer),
            NormalizeMembership(ValidateComponents(otherComponents, intervalComparer, otherParamName), intervalComparer),
            intervalComparer);
    }

    public static bool ShapeEquals<T, TComponent>(
        IEnumerable<TComponent> components,
        IIntervalSet<T> other,
        IComparer<T> comparer)
        where TComponent : IInterval<T>
        => other is IIntervalSet<T, TComponent> typed
            ? HaveEqualComponents(components, typed.Components, comparer)
            : HaveEqualComponents(components, other.Components, comparer);

    static bool HaveEqualComponents<T, TLeft, TRight>(
        IEnumerable<TLeft> left,
        IEnumerable<TRight> right,
        IComparer<T> comparer)
        where TLeft : IIntervalModel<T>
        where TRight : IIntervalModel<T>
    {
        using var x = left.GetEnumerator();
        using var y = right.GetEnumerator();
        for (; ; )
        {
            bool hasX = x.MoveNext();
            bool hasY = y.MoveNext();
            if (hasX != hasY)
                return false;
            if (!hasX)
                return true;
            var a = x.Current;
            var b = y.Current;
            if (!a.From.Equals(b.From, comparer) || !a.To.Equals(b.To, comparer))
                return false;
        }
    }

    static bool AreComponentsSubsetOf<TValue, TComponent, TOtherComponent>(
        IEnumerable<TComponent> components,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer)
        where TComponent : IIntervalModel<TValue>
        where TOtherComponent : IIntervalModel<TValue>
    {
        using var x = components.GetEnumerator();
        using var y = otherComponents.GetEnumerator();

        bool hasY = y.MoveNext();
        while (x.MoveNext())
        {
            var component = x.Current;

            while (hasY && IntervalBoundaryEngine.CompareToBoundaries(y.Current.To, component.To, comparer) < 0)
                hasY = y.MoveNext();

            if (!hasY || IntervalBoundaryEngine.CompareFromBoundaries(y.Current.From, component.From, comparer) > 0)
                return false;
        }

        return true;
    }

    static IEnumerable<TComponent> ValidateComponents<TValue, TComponent>(
        IEnumerable<TComponent> components,
        IComparer<TValue> comparer,
        string? paramName)
        where TComponent : IInterval<TValue>
    {
        foreach (var component in components)
        {
            if (component is null)
                throw new ArgumentException(Resources.IntervalSequenceHasNull, paramName);
            IntervalEngine.ValidateComparerCompatibility(component, comparer, paramName);
            if (HasValues(component.From, component.To, comparer))
                yield return component;
        }
    }

    static IEnumerable<IntervalModel<T>> NormalizeMembership<T, TComponent>(
        IEnumerable<TComponent> components,
        IComparer<T> comparer)
        where TComponent : IIntervalModel<T>
    {
        IntervalModel<T>? pending = null;
        foreach (var component in components)
        {
            if (!TryNormalizeComponent(component.From, component.To, comparer, out var model))
                continue;

            if (pending is { } current)
            {
                if (CanCoalesce(current, model, comparer))
                {
                    var merged = Coalesce(current, model, comparer);
                    bool nonEmpty = TryNormalizeComponent(merged.From, merged.To, comparer, out var normalized);
                    Debug.Assert(nonEmpty);
                    pending = normalized;
                    continue;
                }

                yield return current;
            }
            pending = model;
        }

        if (pending is { } last)
            yield return last;
    }

    static IntervalBoundary<TValue> ComplementBoundary<TValue>(IntervalBoundary<TValue> boundary)
    {
        return boundary.Kind switch
        {
            IntervalBoundaryKind.Inclusive => IntervalBoundary.Exclusive(boundary.Value),
            IntervalBoundaryKind.Exclusive => IntervalBoundary.Inclusive(boundary.Value),
            _ => boundary
        };
    }

    #endregion

    public static int GetShapeHashCode<TValue, TComponent>(IEnumerable<TComponent> components, IComparer<TValue> comparer)
        where TComponent : IInterval<TValue>
    {
        using var enumerator = components.GetEnumerator();
        if (!enumerator.MoveNext())
            return 0;

        int first = IntervalEngine.GetIntervalHashCode(enumerator.Current, comparer);
        if (!enumerator.MoveNext())
            return first;

        var hash = new HashCode();
        hash.Add(first);
        do
        {
            hash.Add(IntervalEngine.GetIntervalHashCode(enumerator.Current, comparer));
        }
        while (enumerator.MoveNext());

        return hash.ToHashCode();
    }

    #region Formatting

    public static string ToString<TComponent, TValue>(
        IEnumerable<TComponent> components,
        bool isEmpty,
        bool isInfinite,
        string? format,
        IFormatProvider? formatProvider)
        where TComponent : IInterval<TValue>
    {
        return
            format switch
            {
                "G" or "" or null => ToStringCore<TComponent, TValue>(components, isEmpty, isInfinite, "{}", "inf", " | ", "G", formatProvider),
                "U" => ToStringCore<TComponent, TValue>(components, isEmpty, isInfinite, "∅", "∞", " ∪ ", "U", formatProvider),
                _ => throw new FormatException()
            };
    }

    static string ToStringCore<TComponent, TValue>(
        IEnumerable<TComponent> components,
        bool isEmpty,
        bool isInfinite,
        string emptySymbol,
        string infinitySymbol,
        string unionSymbol,
        string componentFormat,
        IFormatProvider? formatProvider)
        where TComponent : IInterval<TValue>
    {
        if (isEmpty)
            return emptySymbol;
        if (isInfinite)
            return infinitySymbol;

        var builder = new StringBuilder();
        foreach (var component in components)
        {
            if (builder.Length != 0)
                builder.Append(unionSymbol);
            builder.Append(IntervalEngine.ToString<TComponent, TValue>(component, componentFormat, formatProvider));
        }

        return builder.ToString();
    }

    #endregion
}
