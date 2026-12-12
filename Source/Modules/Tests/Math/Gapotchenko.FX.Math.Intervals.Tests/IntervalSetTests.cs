// Gapotchenko.FX
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals.Tests;

[TestClass]
public sealed class IntervalSetTests
{
    [TestMethod]
    public void IntervalSet_Constructor_Empty()
    {
        var set = new IntervalSet<int>([]);

        Assert.IsTrue(set.IsEmpty);
        Assert.IsEmpty(set.Components);
        Assert.AreEqual(Comparer<int>.Default, set.Comparer);
    }

    [TestMethod]
    public void IntervalSet_Constructor_Empty_CustomComparer()
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        var set = new IntervalSet<string>([Interval.Empty<string>(comparer)]);

        Assert.IsTrue(set.IsEmpty);
        Assert.AreSame(comparer, set.Comparer);
    }

    [TestMethod]
    public void IntervalSet_Constructor_IncompatibleComparer()
    {
        var exception = Assert.ThrowsExactly<ArgumentException>(() =>
            new IntervalSet<string>(
                [
                    Interval.Inclusive("a", "b", StringComparer.Ordinal),
                    Interval.Inclusive("c", "d", StringComparer.OrdinalIgnoreCase)
                ]));

        Assert.AreEqual("intervals", exception.ParamName);
    }

    [TestMethod]
    public void IntervalSet_Constructor_Normalizes()
    {
        var set = new IntervalSet<int>(
            [
                Interval.Inclusive(4, 6),
                Interval.ExclusiveInclusive(2, 4),
                Interval.Inclusive(0, 2),
                Interval.Empty<int>()
            ]);

        AssertComponents(set, Interval.Inclusive(0, 6));
    }

    [TestMethod]
    public void IntervalSet_Constructor_PreservesHole()
    {
        var set = new IntervalSet<int>(
            [
                Interval.InclusiveExclusive(0, 2),
                Interval.ExclusiveInclusive(2, 4)
            ]);

        AssertComponents(
            set,
            Interval.InclusiveExclusive(0, 2),
            Interval.ExclusiveInclusive(2, 4));
    }

    [TestMethod]
    public void IntervalSet_Contains()
    {
        var set = new IntervalSet<int>(
            [
                Interval.Inclusive(0, 2),
                Interval.Inclusive(4, 6)
            ]);

        Assert.IsTrue(set.Contains(0));
        Assert.IsTrue(set.Contains(2));
        Assert.IsFalse(set.Contains(3));
        Assert.IsTrue(set.Contains(4));
        Assert.IsFalse(set.Contains(7));

        IIntervalSetView untyped = set;
        Assert.IsTrue(untyped.Contains(5));
        Assert.IsFalse(untyped.Contains("5"));
        Assert.IsFalse(untyped.Contains(null));
    }

    [TestMethod]
    public void IntervalSet_Union()
    {
        var a = CreateA();
        var b = CreateB();

        AssertComponents(a.Union(b), Interval.Inclusive(0, 6));
    }

    [TestMethod]
    public void IntervalSet_Intersect()
    {
        var a = CreateA();
        var b = CreateB();

        AssertComponents(
            a.Intersect(b),
            Interval.Inclusive(1, 2),
            Interval.Inclusive(4, 5));
    }

    [TestMethod]
    public void IntervalSet_Except()
    {
        var a = CreateA();
        var b = CreateB();

        AssertComponents(
            a.Except(b),
            Interval.InclusiveExclusive(0, 1),
            Interval.ExclusiveInclusive(5, 6));
    }

    [TestMethod]
    public void IntervalSet_SymmetricExcept()
    {
        var a = CreateA();
        var b = CreateB();

        AssertComponents(
            a.SymmetricExcept(b),
            Interval.InclusiveExclusive(0, 1),
            Interval.Exclusive(2, 4),
            Interval.ExclusiveInclusive(5, 6));
    }

    [TestMethod]
    public void IntervalSet_Complement()
    {
        var set = CreateA();

        AssertComponents(
            set.Complement(),
            Interval.ToExclusive(0),
            Interval.Exclusive(2, 4),
            Interval.FromExclusive(6));
    }

    [TestMethod]
    public void IntervalSet_SetEquals()
    {
        var a = CreateA();
        var b = new IntervalSet<int>(
            [
                Interval.Inclusive(4, 6),
                Interval.Inclusive(0, 1),
                Interval.Inclusive(1, 2)
            ]);

        Assert.IsTrue(a.SetEquals(b));
        Assert.AreEqual(a, b);
        Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
    }

    static IntervalSet<int> CreateA() =>
        new(
            [
                Interval.Inclusive(0, 2),
                Interval.Inclusive(4, 6)
            ]);

    static IntervalSet<int> CreateB() =>
        new([Interval.Inclusive(1, 5)]);

    static void AssertComponents<T>(IntervalSet<T> actual, params IInterval<T>[] expected)
    {
        Assert.HasCount(expected.Length, actual.Components);

        for (int i = 0; i < expected.Length; ++i)
            Assert.IsTrue(actual.Components[i].IntervalEquals(expected[i]));
    }
}
