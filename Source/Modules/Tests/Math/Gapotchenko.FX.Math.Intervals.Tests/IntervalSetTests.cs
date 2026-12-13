// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals.Tests;

[TestClass]
public sealed class IntervalSetTests
{
    #region Enumerable Intersect

    [TestMethod]
    public void IntervalSet_Enumerable_Intersect_1()
    {
        var source = Enumerable.Range(1, 5);
        var interval = ValueInterval.Inclusive(2, 4);

        Assert.IsTrue(source.Intersect(interval).SequenceEqual([2, 3, 4]));
    }

    [TestMethod]
    public void IntervalSet_Enumerable_Intersect_2()
    {
        var source = Enumerable.Range(1, 5);
        var interval = ValueInterval.Empty<int>();

        Assert.IsEmpty(source.Intersect(interval));
    }

    [TestMethod]
    public void IntervalSet_Enumerable_Intersect_3()
    {
        var source = Enumerable.Range(1, 5);
        var interval = ValueInterval.Infinite<int>();

        Assert.AreSame(source, source.Intersect(interval));
    }

    [TestMethod]
    public void IntervalSet_Enumerable_Intersect_MultiInterval()
    {
        var source = Enumerable.Range(1, 7);
        var interval = MultiInterval.Create(
            ValueInterval.Inclusive(2, 3),
            ValueInterval.Inclusive(5, 6));

        Assert.IsTrue(source.Intersect(interval).SequenceEqual([2, 3, 5, 6]));
    }

    [TestMethod]
    public void IntervalSet_Enumerable_IntersectBy()
    {
        string[] source = ["a", "bb", "ccc", "dddd", "eeeee"];
        var interval = MultiInterval.FromValues([2, 3, 5]);

        Assert.AreSequenceEqual(["bb", "ccc", "eeeee"], source.IntersectBy(interval, x => x.Length));
    }

    #endregion

    #region Enumerable Except

    [TestMethod]
    public void IntervalSet_Enumerable_Except_1()
    {
        var source = Enumerable.Range(1, 5);
        var interval = ValueInterval.Inclusive(2, 4);

        Assert.IsTrue(source.Except(interval).SequenceEqual([1, 5]));
    }

    [TestMethod]
    public void IntervalSet_Enumerable_Except_2()
    {
        var source = Enumerable.Range(1, 5);
        var interval = ValueInterval.Empty<int>();

        Assert.AreSame(source, source.Except(interval));
    }

    [TestMethod]
    public void IntervalSet_Enumerable_Except_3()
    {
        var source = Enumerable.Range(1, 5);
        var interval = ValueInterval.Infinite<int>();

        Assert.IsEmpty(source.Except(interval));
    }

    [TestMethod]
    public void IntervalSet_Enumerable_Except_MultiInterval()
    {
        var source = Enumerable.Range(1, 7);
        var interval = MultiInterval.Create(
            ValueInterval.Inclusive(2, 3),
            ValueInterval.Inclusive(5, 6));

        Assert.IsTrue(source.Except(interval).SequenceEqual([1, 4, 7]));
    }

    [TestMethod]
    public void IntervalSet_Enumerable_ExceptBy()
    {
        string[] source = ["a", "bb", "ccc", "dddd", "eeeee"];
        var interval = MultiInterval.FromValues([2, 3, 5]);

        Assert.AreSequenceEqual(["a", "dddd"], source.ExceptBy(interval, x => x.Length));
    }

    #endregion

    #region Set Intersect

    [TestMethod]
    public void IntervalSet_Set_IntersectWith_1()
    {
        var set = new HashSet<int> { 1, 2, 3, 5, 6, 7 };
        var interval = ValueInterval.Inclusive(2, 6);

        set.IntersectWith(interval);

        Assert.IsTrue(set.SetEquals([2, 3, 5, 6]));
    }

    [TestMethod]
    public void IntervalSet_Set_IntersectWith_2()
    {
        var set = new HashSet<int> { 1, 2, 3, 4, 5 };
        var interval = ValueInterval.Empty<int>();

        set.IntersectWith(interval);

        Assert.IsEmpty(set);
    }

    [TestMethod]
    public void IntervalSet_Set_IntersectWith_3()
    {
        var set = new HashSet<int> { 1, 2, 3, 4, 5 };
        var interval = ValueInterval.Infinite<int>();

        set.IntersectWith(interval);

        Assert.IsTrue(set.SetEquals([1, 2, 3, 4, 5]));
    }

    #endregion

    #region Set Except

    [TestMethod]
    public void IntervalSet_Set_ExceptWith_1()
    {
        var set = new HashSet<int> { 1, 2, 3, 5, 6, 7 };
        var interval = ValueInterval.Inclusive(2, 6);

        set.ExceptWith(interval);

        Assert.IsTrue(set.SetEquals([1, 7]));
    }

    [TestMethod]
    public void IntervalSet_Set_ExceptWith_2()
    {
        var set = new HashSet<int> { 1, 2, 3, 4, 5 };
        var interval = ValueInterval.Empty<int>();

        set.ExceptWith(interval);

        Assert.IsTrue(set.SetEquals([1, 2, 3, 4, 5]));
    }

    [TestMethod]
    public void IntervalSet_Set_ExceptWith_3()
    {
        var set = new HashSet<int> { 1, 2, 3, 4, 5 };
        var interval = ValueInterval.Infinite<int>();

        set.ExceptWith(interval);

        Assert.IsEmpty(set);
    }

    #endregion

    #region Set Is Subset Of

    [TestMethod]
    public void IntervalSet_Set_IsSubsetOf_1()
    {
        var interval = ValueInterval.Inclusive(2, 6);

        Assert.IsTrue(new HashSet<int> { 2, 3, 5, 6 }.IsSubsetOf(interval));
        Assert.IsFalse(new HashSet<int> { 1, 2, 3 }.IsSubsetOf(interval));
    }

    [TestMethod]
    public void IntervalSet_Set_IsSubsetOf_2()
    {
        var interval = ValueInterval.Empty<int>();

        Assert.IsTrue(new HashSet<int>().IsSubsetOf(interval));
        Assert.IsFalse(new HashSet<int> { 1 }.IsSubsetOf(interval));
    }

    [TestMethod]
    public void IntervalSet_Set_IsSubsetOf_3()
    {
        var interval = ValueInterval.Infinite<int>();

        Assert.IsTrue(new HashSet<int>().IsSubsetOf(interval));
        Assert.IsTrue(new HashSet<int> { 1, 2, 3 }.IsSubsetOf(interval));
    }

    #endregion

    #region Set Overlaps

    [TestMethod]
    public void IntervalSet_Set_Overlaps_1()
    {
        var interval = ValueInterval.Inclusive(2, 6);

        Assert.IsTrue(new HashSet<int> { 1, 3, 7 }.Overlaps(interval));
        Assert.IsFalse(new HashSet<int> { 1, 7 }.Overlaps(interval));
    }

    [TestMethod]
    public void IntervalSet_Set_Overlaps_2()
    {
        var interval = ValueInterval.Empty<int>();

        Assert.IsFalse(new HashSet<int>().Overlaps(interval));
        Assert.IsFalse(new HashSet<int> { 1 }.Overlaps(interval));
    }

    [TestMethod]
    public void IntervalSet_Set_Overlaps_3()
    {
        var interval = ValueInterval.Infinite<int>();

        Assert.IsFalse(new HashSet<int>().Overlaps(interval));
        Assert.IsTrue(new HashSet<int> { 1 }.Overlaps(interval));
    }

    #endregion
}
