// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Math.Intervals.Engines;

namespace Gapotchenko.FX.Math.Intervals;

sealed class IntervalModelComparer<T>(IComparer<T> comparer) : IComparer<IntervalModel<T>>
{
    public int Compare(IntervalModel<T> x, IntervalModel<T> y)
    {
        return IntervalEngine.CompareBounds(x, y, comparer);
    }
}
