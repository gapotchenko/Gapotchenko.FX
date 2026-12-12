// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals.Engines;

static class IntervalBoundaryEngine
{
    public static int CompareFromBoundaries<TValue>(
        in IntervalBoundary<TValue> x, in IntervalBoundary<TValue> y,
        IComparer<TValue> comparer) =>
        CompareBoundaries(BoundaryDirection.From, x, BoundaryDirection.From, y, comparer);

    public static int CompareFromBoundaries<TValue>(
        in IntervalBoundary<TValue> x, TValue? y,
        IComparer<TValue> comparer) =>
        CompareBoundaries(BoundaryDirection.From, x, y, comparer);

    public static IntervalBoundary<TValue> MinFromBoundary<TValue>(
        in IntervalBoundary<TValue> x, in IntervalBoundary<TValue> y,
        IComparer<TValue> comparer) =>
        CompareFromBoundaries(x, y, comparer) <= 0 ? x : y;

    public static IntervalBoundary<TValue> MaxFromBoundary<TValue>(
        in IntervalBoundary<TValue> x, in IntervalBoundary<TValue> y,
        IComparer<TValue> comparer) =>
        CompareFromBoundaries(x, y, comparer) >= 0 ? x : y;

    public static int CompareToBoundaries<TValue>(
        in IntervalBoundary<TValue> x, in IntervalBoundary<TValue> y,
        IComparer<TValue> comparer) =>
        CompareBoundaries(BoundaryDirection.To, x, BoundaryDirection.To, y, comparer);

    public static int CompareToBoundaries<TValue>(
        in IntervalBoundary<TValue> x, TValue? y,
        IComparer<TValue> comparer) =>
        CompareBoundaries(BoundaryDirection.To, x, y, comparer);

    public static IntervalBoundary<TValue> MinToBoundary<TValue>(
        in IntervalBoundary<TValue> x, in IntervalBoundary<TValue> y,
        IComparer<TValue> comparer) =>
        CompareToBoundaries(x, y, comparer) <= 0 ? x : y;

    public static IntervalBoundary<TValue> MaxToBoundary<TValue>(
        in IntervalBoundary<TValue> x, in IntervalBoundary<TValue> y,
        IComparer<TValue> comparer) =>
        CompareToBoundaries(x, y, comparer) >= 0 ? x : y;

    public static int CompareBoundaries<TValue>(
        in IntervalBoundary<TValue> from, in IntervalBoundary<TValue> to,
        IComparer<TValue> comparer) =>
        CompareBoundaries(BoundaryDirection.From, from, BoundaryDirection.To, to, comparer);

    public static int CompareReverseBoundaries<TValue>(
         in IntervalBoundary<TValue> to, in IntervalBoundary<TValue> from,
         IComparer<TValue> comparer) =>
         CompareBoundaries(BoundaryDirection.To, to, BoundaryDirection.From, from, comparer);

    static int CompareBoundaries<TValue>(
        BoundaryDirection directionX, in IntervalBoundary<TValue> boundaryX,
        BoundaryDirection directionY, in IntervalBoundary<TValue> boundaryY,
        IComparer<TValue> comparer)
    {
        int c =
            boundaryX.Kind is not IntervalBoundaryKind.Empty &&
            boundaryY.Kind is not IntervalBoundaryKind.Empty ?
                CompareBoundaryLimits(boundaryX, boundaryY, comparer) :
                0;

        if (c == 0)
        {
            var orderedKindX = GetOrderedBoundaryKind(directionX, boundaryX.Kind);
            var orderedKindY = GetOrderedBoundaryKind(directionY, boundaryY.Kind);
            c = orderedKindX.CompareTo(orderedKindY);
        }

        return c;
    }

    static OrderedBoundaryKind GetOrderedBoundaryKind(BoundaryDirection direction, IntervalBoundaryKind kind)
    {
        return
            (direction, kind) switch
            {
                (BoundaryDirection.To, IntervalBoundaryKind.Empty) => OrderedBoundaryKind.ToEmpty,
                (_, IntervalBoundaryKind.NegativeInfinity) => OrderedBoundaryKind.NegativeInfinity,
                (BoundaryDirection.To, IntervalBoundaryKind.Exclusive) => OrderedBoundaryKind.ToExclusive,
                (BoundaryDirection.From, IntervalBoundaryKind.Inclusive) => OrderedBoundaryKind.FromInclusive,
                (BoundaryDirection.To, IntervalBoundaryKind.Inclusive) => OrderedBoundaryKind.ToInclusive,
                (BoundaryDirection.From, IntervalBoundaryKind.Exclusive) => OrderedBoundaryKind.FromExclusive,
                (_, IntervalBoundaryKind.PositiveInfinity) => OrderedBoundaryKind.PositiveInfinity,
                (BoundaryDirection.From, IntervalBoundaryKind.Empty) => OrderedBoundaryKind.FromEmpty
            };
    }

    static int CompareBoundaries<TValue>(
        BoundaryDirection direction,
        in IntervalBoundary<TValue> x, TValue? y,
        IComparer<TValue> comparer)
    {
        return
            (direction, x.Kind) switch
            {
                (_, IntervalBoundaryKind.NegativeInfinity or IntervalBoundaryKind.Empty) => -1,
                (_, IntervalBoundaryKind.Inclusive) => comparer.Compare(x.Value, y),
                (BoundaryDirection.From, IntervalBoundaryKind.Exclusive) => comparer.Compare(x.Value, y) >= 0 ? 1 : -1,
                (BoundaryDirection.To, IntervalBoundaryKind.Exclusive) => comparer.Compare(x.Value, y) <= 0 ? -1 : 1,
                (_, IntervalBoundaryKind.PositiveInfinity) => 1
            };
    }

    enum BoundaryDirection
    {
        From,
        To
    }

    enum OrderedBoundaryKind
    {
        ToEmpty,
        NegativeInfinity,
        ToExclusive,
        FromInclusive,
        ToInclusive,
        FromExclusive,
        PositiveInfinity,
        FromEmpty
    }

    public static int CompareBoundaryLimits<TValue>(
        in IntervalBoundary<TValue> x,
        in IntervalBoundary<TValue> y,
        IComparer<TValue> comparer)
    {
        if (x.Kind is IntervalBoundaryKind.Empty || y.Kind is IntervalBoundaryKind.Empty)
            throw new ArgumentException("An empty interval boundary does not have a limit.");
        if (x.Kind == y.Kind && x.Kind is IntervalBoundaryKind.NegativeInfinity or IntervalBoundaryKind.PositiveInfinity)
            return 0;
        if (x.Kind is IntervalBoundaryKind.NegativeInfinity || y.Kind is IntervalBoundaryKind.PositiveInfinity)
            return -1;
        if (x.Kind is IntervalBoundaryKind.PositiveInfinity || y.Kind is IntervalBoundaryKind.NegativeInfinity)
            return 1;
        return comparer.Compare(x.Value, y.Value);
    }
}
