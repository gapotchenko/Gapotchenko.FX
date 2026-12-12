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
    public static MultiInterval<TValue> CreateRepresentation(
        IReadOnlyList<TComponent> components,
        IComparer<TValue>? comparer,
        Backend backend,
        bool normalize = false)
    {
        comparer ??= Comparer<TValue>.Default;

        if (normalize)
            components = MultiIntervalEngine.Normalize(components, comparer, backend);

        if (components.Count == 0)
            return backend.Empty(comparer);

        int degenerateCount = 0;
        foreach (var component in components)
        {
            if (IntervalEngine.IsDegenerate(component, comparer))
                ++degenerateCount;
        }

        int rangeCount = components.Count - degenerateCount;
        return PreferSparse(degenerateCount, rangeCount) ?
            Sparse.Create(
                components,
                degenerateCount,
                rangeCount,
                comparer,
                backend) :
            new Dense(components, comparer, backend);
    }

    static bool PreferSparse(int degenerateCount, int rangeCount)
    {
        return degenerateCount > rangeCount;
    }
}
