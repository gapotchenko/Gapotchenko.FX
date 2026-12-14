// Gapotchenko.FX
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals.Tests;

[TestClass]
public sealed class MultiIntervalBuilderTests
{
    [TestMethod]
    public void MultiIntervalBuilder_Construction()
    {
        var builder = new MultiIntervalBuilder<int>();

        builder.UnionWith(ValueInterval.Inclusive(1, 5));
        builder.ExceptWith(ValueInterval.Inclusive(2, 4));
        builder.UnionWith(ValueInterval.Degenerate(3));

        var result = builder.ToMultiInterval();
        Assert.IsTrue(result.SetEquals(MultiInterval.Create(
            Interval.Create(IntervalBoundary.Inclusive(1), IntervalBoundary.Exclusive(2)),
            Interval.Degenerate(3),
            Interval.Create(IntervalBoundary.Exclusive(4), IntervalBoundary.Inclusive(5)))));
        Assert.AreSame(result, builder.ToMultiInterval());
    }

    [TestMethod]
    public void MultiIntervalBuilder_InvertedConstruction()
    {
        var builder = new MultiIntervalBuilder<int>();

        builder.UnionWith(ValueInterval.Infinite<int>());
        builder.ExceptWith(ValueInterval.Degenerate(1));
        builder.ExceptWith(ValueInterval.Degenerate(3));

        Assert.IsTrue(builder.Contains(0));
        Assert.IsFalse(builder.Contains(1));
        Assert.IsFalse(builder.Contains(3));
        Assert.IsTrue(builder.Contains(4));

        var result = builder.ToMultiInterval();
        Assert.IsTrue(result.SetEquals(
            MultiInterval.Infinite<int>().Except(
                MultiInterval.FromValues([1, 3]))));
    }

    [TestMethod]
    public void MultiIntervalBuilder_IsEmpty_WhenInvertedRangesCoverUniverse()
    {
        var builder = new MultiIntervalBuilder<int>();
        builder.UnionWith(ValueInterval.Infinite<int>());

        builder.ExceptWith(ValueInterval.ToInclusive(0));
        builder.ExceptWith(ValueInterval.FromExclusive(0));

        Assert.IsTrue(builder.IsEmpty);
        Assert.IsTrue(builder.ToMultiInterval().IsEmpty);
    }

    [TestMethod]
    public void MultiIntervalBuilder_IsEmpty_AfterComplementingRangesCoveringUniverse()
    {
        var builder = new MultiIntervalBuilder<int>();
        builder.UnionWith(ValueInterval.ToInclusive(0));
        builder.UnionWith(ValueInterval.FromExclusive(0));

        builder.Complement();

        Assert.IsTrue(builder.IsEmpty);
        Assert.IsTrue(builder.ToMultiInterval().IsEmpty);
    }

    [TestMethod]
    public void MultiIntervalBuilder_IsEmpty_WhenPointCompletesInvertedUniverseCoverage()
    {
        var builder = new MultiIntervalBuilder<double>();
        builder.UnionWith(ValueInterval.Infinite<double>());

        builder.ExceptWith(ValueInterval.ToExclusive(0.0));
        builder.ExceptWith(ValueInterval.FromExclusive(0.0));
        builder.ExceptWith(ValueInterval.Degenerate(0.0));

        Assert.IsTrue(builder.IsEmpty);
        Assert.IsTrue(builder.ToMultiInterval().IsEmpty);
    }

    [TestMethod]
    public void MultiIntervalBuilder_IsEmpty_WhenInvertedRangesCompleteCoverageAroundPoint()
    {
        var builder = new MultiIntervalBuilder<double>();
        builder.UnionWith(ValueInterval.Infinite<double>());

        builder.ExceptWith(ValueInterval.Degenerate(0.0));
        builder.ExceptWith(ValueInterval.ToExclusive(0.0));
        builder.ExceptWith(ValueInterval.FromExclusive(0.0));

        Assert.IsTrue(builder.IsEmpty);
        Assert.IsTrue(builder.ToMultiInterval().IsEmpty);
    }

    [TestMethod]
    public void MultiIntervalBuilder_IsEmpty_AfterComplementingPointCompletedUniverse()
    {
        var builder = new MultiIntervalBuilder<int>();
        builder.UnionWith(ValueInterval.ToInclusive(-1));
        builder.UnionWith(ValueInterval.FromInclusive(1));
        builder.UnionWith(ValueInterval.Degenerate(0));

        builder.Complement();

        Assert.IsTrue(builder.IsEmpty);
        Assert.IsTrue(builder.ToMultiInterval().IsEmpty);
    }

    [TestMethod]
    public void MultiIntervalBuilder_IsEmpty_AfterComplementingRangesCompletedAroundPoint()
    {
        var builder = new MultiIntervalBuilder<int>();
        builder.UnionWith(ValueInterval.Degenerate(0));
        builder.UnionWith(ValueInterval.ToInclusive(-1));
        builder.UnionWith(ValueInterval.FromInclusive(1));

        builder.Complement();

        Assert.IsTrue(builder.IsEmpty);
        Assert.IsTrue(builder.ToMultiInterval().IsEmpty);
    }

    [TestMethod]
    public void MultiIntervalBuilder_DiscreteRangesAbsorbConsecutivePoints()
    {
        var builder = new MultiIntervalBuilder<int>();
        builder.UnionWith(ValueInterval.Degenerate(0));
        builder.UnionWith(ValueInterval.Degenerate(1));
        builder.UnionWith(ValueInterval.Degenerate(2));
        builder.UnionWith(ValueInterval.ToInclusive(-1));
        builder.UnionWith(ValueInterval.FromInclusive(3));
        builder.Complement();

        Assert.IsTrue(builder.IsEmpty);
        Assert.IsTrue(builder.ToMultiInterval().IsEmpty);
    }

    [TestMethod]
    public void MultiIntervalBuilder_DiscreteSubtraction_DiscardsEmptyFragments()
    {
        var builder = new MultiIntervalBuilder<int>();
        builder.UnionWith(ValueInterval.InclusiveExclusive(1, 3));
        builder.ExceptWith(ValueInterval.Inclusive(1, 2));

        Assert.IsTrue(builder.IsEmpty);
        Assert.IsTrue(builder.ToMultiInterval().IsEmpty);
    }

    [TestMethod]
    public void MultiIntervalBuilder_SnapshotPreservesBoundaryShape()
    {
        var builder = new MultiIntervalBuilder<int>();
        var interval = ValueInterval.InclusiveExclusive(1, 3);
        builder.UnionWith(interval);

        var snapshot = builder.ToMultiInterval();
        Assert.AreEqual(MultiInterval.Create(interval), snapshot);
        Assert.IsTrue(snapshot.SetEquals(MultiInterval.FromValues([1, 2])));
        Assert.AreNotEqual(MultiInterval.FromValues([1, 2]), snapshot);
    }

    [TestMethod]
    public void MultiIntervalBuilder_InvertedUnion_PreservesBoundaryShape()
    {
        var excluded = ValueInterval.ToExclusive(2);
        var added = ValueInterval.ExclusiveInclusive(1, 4);
        var expected = MultiInterval.Create(ValueInterval.FromExclusive(1));

        var inverted = new MultiIntervalBuilder<int>();
        inverted.Complement();
        inverted.ExceptWith(excluded);
        inverted.UnionWith(added);

        var direct = new MultiIntervalBuilder<int>();
        direct.UnionWith(ValueInterval.FromInclusive(2));
        direct.UnionWith(added);

        Assert.AreEqual(expected, direct.ToMultiInterval());
        Assert.AreEqual(expected, inverted.ToMultiInterval());
        Assert.AreEqual(expected, MultiInterval.Infinite<int>().Except(excluded).Union(added));
    }

    [TestMethod]
    public void MultiIntervalBuilder_DiscreteSubtraction_ClipsBoundaryWithoutRemovingValues()
    {
        var initial = ValueInterval.FromExclusive(1);
        var removed = ValueInterval.ToExclusive(2);
        var expected = MultiInterval.Create(ValueInterval.FromInclusive(2));

        var direct = new MultiIntervalBuilder<int>();
        direct.UnionWith(initial);
        direct.ExceptWith(removed);

        var inverted = new MultiIntervalBuilder<int>();
        inverted.Complement();
        inverted.ExceptWith(ValueInterval.ToInclusive(1));
        inverted.ExceptWith(removed);

        Assert.AreEqual(expected, inverted.ToMultiInterval());
        Assert.AreEqual(expected, direct.ToMultiInterval());
        Assert.AreEqual(expected, MultiInterval.Create(initial).Except(removed));
    }

    [TestMethod]
    public void MultiIntervalBuilder_DiscretePointsCoverEntireDomain()
    {
        var builder = new MultiIntervalBuilder<byte>();
        builder.Complement();
        for (int i = byte.MinValue; i <= byte.MaxValue; ++i)
            builder.ExceptWith(ValueInterval.Degenerate((byte)i));

        Assert.IsTrue(builder.IsEmpty);
        Assert.IsTrue(builder.ToMultiInterval().IsEmpty);
    }

    [TestMethod]
    public void MultiIntervalBuilder_IntervalSetOperations()
    {
        var builder = new MultiIntervalBuilder<int>();
        builder.UnionWith(MultiInterval.Create(ValueInterval.Inclusive(1, 5)));
        builder.IntersectWith(MultiInterval.Create(ValueInterval.Inclusive(3, 7)));
        builder.SymmetricExceptWith(MultiInterval.FromValues([3, 6]));

        Assert.IsTrue(builder.ToMultiInterval().SetEquals(
            Interval.Create(IntervalBoundary.Exclusive(3), IntervalBoundary.Inclusive(6))));

        builder.Complement();
        Assert.IsFalse(builder.Contains(4));
        Assert.IsTrue(builder.Contains(7));
        builder.Clear();
        Assert.IsTrue(builder.IsEmpty);
    }

    [TestMethod]
    public void MultiIntervalBuilder_CustomComparerWithoutEqualityComparer()
    {
        // A special comparer that does not implement IEqualityComparer<T> interface by purpose.
        var comparer = Comparer<string>.Create(StringComparer.OrdinalIgnoreCase.Compare);
        var builder = new MultiIntervalBuilder<string>(comparer);

        builder.UnionWith(Interval.Degenerate("a", comparer));
        Assert.IsTrue(builder.Contains("A"));

        builder.UnionWith(Interval.Degenerate("A", comparer));
        Assert.HasCount(1, builder.ToMultiInterval().Components);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void MultiIntervalBuilder_RangeEdits_SearchLocally(bool descending)
    {
        const int count = 512;
        var comparer = new CountingComparer();
        var builder = new MultiIntervalBuilder<int>(comparer);

        for (int i = 0; i < count; ++i)
        {
            int start = (descending ? count - 1 - i : i) * 4;
            builder.UnionWith(Interval.Inclusive(start, start + 2, comparer));
        }
        Assert.IsLessThan(64 * count, comparer.Comparisons);

        comparer.Comparisons = 0;
        for (int i = 0; i < count; ++i)
            builder.ExceptWith(Interval.Degenerate(i * 4 + 1, comparer));
        Assert.IsLessThan(128 * count, comparer.Comparisons);

        var result = builder.ToMultiInterval();
        Assert.HasCount(2 * count, result.Components);
        for (int i = 0; i < count; ++i)
        {
            Assert.IsTrue(result.Contains(i * 4));
            Assert.IsFalse(result.Contains(i * 4 + 1));
            Assert.IsTrue(result.Contains(i * 4 + 2));
        }
    }

    [TestMethod]
    public void MultiIntervalBuilder_RangeEdits_SearchOnlyRelevantPoints()
    {
        const int count = 512;
        var comparer = new CountingComparer();
        var builder = new MultiIntervalBuilder<int>(comparer);
        for (int i = 0; i < count; ++i)
            builder.UnionWith(Interval.Degenerate(i * 4, comparer));

        comparer.Comparisons = 0;
        for (int i = 0; i < count; ++i)
        {
            int start = i * 4;
            builder.ExceptWith(Interval.Inclusive(start, start + 1, comparer));
            Assert.IsFalse(builder.Contains(start));
            builder.UnionWith(Interval.Degenerate(start, comparer));
        }
        Assert.IsLessThan(128 * count, comparer.Comparisons);

        comparer.Comparisons = 0;
        for (int i = 0; i < count; ++i)
            builder.UnionWith(Interval.ExclusiveInclusive(i * 4, i * 4 + 2, comparer));
        Assert.IsLessThan(128 * count, comparer.Comparisons);

        var result = builder.ToMultiInterval();
        Assert.HasCount(count, result.Components);
        Assert.IsTrue(result.Components.First().IntervalEquals(Interval.Inclusive(0, 2, comparer)));
    }

    [TestMethod]
    public void MultiIntervalBuilder_AdjacentPoints_CoalesceLikeMultiInterval()
    {
        var builder = new MultiIntervalBuilder<int>();
        builder.UnionWith(ValueInterval.Degenerate(-15));
        builder.UnionWith(ValueInterval.Degenerate(-14));
        builder.ExceptWith(ValueInterval.Degenerate(-15));

        var expected = MultiInterval.Create(ValueInterval.Degenerate(-15))
            .Union(ValueInterval.Degenerate(-14))
            .Except(ValueInterval.Degenerate(-15));

        var result = builder.ToMultiInterval();
        Assert.AreEqual(expected, result);
        Assert.IsTrue(result.Components.Single().IntervalEquals(
            Interval.Create(IntervalBoundary.Exclusive(-15), IntervalBoundary.Inclusive(-14))));
    }

    [TestMethod]
    public void MultiIntervalBuilder_PointBridgingAdjacentPoints_Coalesces()
    {
        var builder = new MultiIntervalBuilder<int>();
        builder.UnionWith(ValueInterval.Degenerate(1));
        builder.UnionWith(ValueInterval.Degenerate(3));
        builder.UnionWith(ValueInterval.Degenerate(2));

        var result = builder.ToMultiInterval();
        Assert.IsTrue(result.Components.Single().IntervalEquals(Interval.Inclusive(1, 3)));

        builder.ExceptWith(ValueInterval.Degenerate(2));
        Assert.AreEqual(
            MultiInterval.Create(ValueInterval.Inclusive(1, 3)).Except(ValueInterval.Degenerate(2)),
            builder.ToMultiInterval());
    }

    sealed class CountingComparer : IComparer<int>
    {
        public int Comparisons { get; set; }

        public int Compare(int x, int y)
        {
            ++Comparisons;
            return x.CompareTo(y);
        }
    }
}
