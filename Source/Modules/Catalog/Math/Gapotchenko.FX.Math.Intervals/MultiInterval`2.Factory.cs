// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Math.Intervals.Engines;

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

    public static MultiInterval<TValue> CreateRepresentation(
        IReadOnlyList<TComponent> components,
        IComparer<TValue>? comparer,
        Backend backend)
    {
        comparer ??= Comparer<TValue>.Default;

        if (components.Count == 0)
            return backend.Empty(comparer);

        int degenerateCount = 0;
        foreach (var component in components)
        {
            if (IntervalEngine.IsDegenerate(component, comparer))
                ++degenerateCount;
        }

        int rangeCount = components.Count - degenerateCount;
        return PreferSparse(backend.ComponentCost, degenerateCount, rangeCount) ?
            Sparse.Create(
                components,
                degenerateCount,
                rangeCount,
                comparer,
                backend) :
            new Dense(components, comparer, backend);
    }

    static bool PreferSparse(int componentCost, int degenerateCount, int rangeCount)
    {
        return
            Sparse.GetMemoryCost(componentCost, rangeCount, degenerateCount) <
            Dense.GetMemoryCost(componentCost, rangeCount, degenerateCount);
    }
}
