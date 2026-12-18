// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Linq;
using Gapotchenko.FX.Math.Intervals.Engines;
using Gapotchenko.FX.Math.Intervals.Properties;

namespace Gapotchenko.FX.Math.Intervals;

partial class MultiInterval<TValue, TComponent>
{
    public static MultiInterval<TValue> FromValues(
        IEnumerable<TValue> values,
        IComparer<TValue>? comparer,
        Backend backend)
    {
        comparer ??= Comparer<TValue>.Default;

        return CreateRepresentation(
            MultiIntervalEngine.NormalizeValues(values, comparer, backend),
            comparer,
            backend);
    }

    public static MultiInterval<TValue> FromValues(
        scoped ReadOnlySpan<TValue> values,
        IComparer<TValue>? comparer,
        Backend backend)
    {
        comparer ??= Comparer<TValue>.Default;

        return CreateRepresentation(
            MultiIntervalEngine.NormalizeValues(values, comparer, backend),
            comparer,
            backend);
    }

    public static MultiInterval<TValue> Create<TSource>(
        IEnumerable<TSource> intervals,
        IComparer<TValue>? comparer,
        Backend backend)
        where TSource : IInterval<TValue>
    {
        intervals = intervals.Memoize();

        foreach (var interval in intervals)
        {
            if (interval is null)
                throw new ArgumentException(Resources.IntervalSequenceHasNull, nameof(intervals));
            comparer ??= interval.Comparer;
            IntervalEngine.ValidateComparerCompatibility(interval, comparer, nameof(intervals));
        }
        comparer ??= Comparer<TValue>.Default;

        return CreateModels(intervals, comparer, backend);
    }

    public static MultiInterval<TValue> CreateModels<TInterval>(
        IEnumerable<TInterval> intervals,
        IComparer<TValue> comparer,
        Backend backend)
        where TInterval : IIntervalModel<TValue>
    {
        var components = new List<TComponent>();
        foreach (var interval in intervals)
        {
            if (MultiIntervalEngine.TryCreateComponent(interval.From, interval.To, comparer, out var component))
                components.Add(backend.ConstructComponent(component.From, component.To, comparer));
        }

        return CreateRepresentation(
            MultiIntervalEngine.Normalize(components, comparer, backend),
            comparer,
            backend);
    }

    public static MultiInterval<TValue> CreateRepresentation(
        IReadOnlyList<TComponent> components,
        IComparer<TValue>? comparer,
        Backend backend)
    {
        comparer ??= Comparer<TValue>.Default;

        if (components.Count == 0)
            return backend.Empty(comparer);
        if (components is [var infiniteComponent] && IntervalEngine.IsInfinite<TComponent, TValue>(infiniteComponent))
            return backend.Infinite(comparer);

        int degenerateCount = 0;
        foreach (var component in components)
        {
            if (IntervalEngine.IsDegenerate(component, comparer))
                ++degenerateCount;
        }

        int rangeCount = components.Count - degenerateCount;
        long denseCost = Dense.GetMemoryCost(backend.ComponentCost, rangeCount, degenerateCount);
        long sparseCost = Sparse.GetMemoryCost(backend.ComponentCost, rangeCount, degenerateCount);

        if (MultiIntervalEngine.CanInvert(components, comparer))
        {
            var (invertedDegenerateCount, invertedRangeCount) =
                MultiIntervalEngine.GetComplementMetrics(components, comparer);
            long invertedCost = Inverted.GetMemoryCost(invertedRangeCount, invertedDegenerateCount);
            if (invertedCost < System.Math.Min(denseCost, sparseCost))
            {
                return Inverted.Create(
                    components,
                    invertedDegenerateCount,
                    invertedRangeCount,
                    comparer,
                    backend);
            }
        }

        return sparseCost < denseCost ?
            Sparse.Create(
                components,
                degenerateCount,
                rangeCount,
                comparer,
                backend) :
            new Dense(components, comparer, backend);
    }
}
