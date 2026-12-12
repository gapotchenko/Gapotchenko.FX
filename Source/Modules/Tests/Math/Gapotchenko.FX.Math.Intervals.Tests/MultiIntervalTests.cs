// Gapotchenko.FX
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals.Tests;

[TestClass]
public sealed class MultiIntervalTests
{
    [TestMethod]
    public void MultiInterval_Factory_SpecialValues()
    {
        var empty = MultiInterval.Empty<int>();
        var infinite = MultiInterval.Infinite<int>();
        var referenceEmpty = MultiInterval.Empty<string>();

        Assert.IsTrue(empty.IsEmpty);
        Assert.IsTrue(referenceEmpty.IsEmpty);
        Assert.IsFalse(empty.IsInfinite);
        Assert.IsTrue(infinite.IsInfinite);
        Assert.IsTrue(infinite.Contains(int.MinValue));
        Assert.IsTrue(infinite.Contains(int.MaxValue));
        Assert.AreSame(empty, MultiInterval.Empty<int>());
        Assert.AreSame(infinite, MultiInterval.Infinite<int>());
        Assert.AreSame(referenceEmpty, MultiInterval.Empty<string>());
    }

    [TestMethod]
    public void MultiInterval_Factory_ValueIntervals()
    {
        var set = MultiInterval.Create(
            ValueInterval.Inclusive<int>(0, 2),
            ValueInterval.Inclusive<int>(4, 6));

        Assert.IsTrue(set.Contains(0));
        Assert.IsFalse(set.Contains(3));
        Assert.IsTrue(set.Contains(6));
        Assert.HasCount(2, set.Components);
        Assert.IsInstanceOfType<ValueInterval<int>>(set.Components.First());
    }

    [TestMethod]
    public void MultiInterval_Factory_IncompatibleComparer()
    {
        var exception = Assert.ThrowsExactly<ArgumentException>(() =>
            MultiInterval.Create(
                Interval.Inclusive("a", "b", StringComparer.Ordinal),
                Interval.Inclusive("c", "d", StringComparer.OrdinalIgnoreCase)));

        Assert.AreEqual("intervals", exception.ParamName);
    }

    [TestMethod]
    public void MultiInterval_GenericFactory_SelectsValueBackend()
    {
        var set = MultiInterval.Create<int, ValueInterval<int>>(
            ValueInterval.Inclusive<int>(1, 3));

        Assert.IsTrue(set.Contains(2));
        Assert.AreNotEqual(typeof(Interval<int>), set.Components.Single().GetType());
    }

    [TestMethod]
    [DataRow(Backend.Interval)]
    [DataRow(Backend.ValueInterval)]
    [DataRow(Backend.CompactValueInterval)]
    public void MultiInterval_Algebra(Backend backend)
    {
        var set = CreateA(backend);
        var other = ValueInterval.Inclusive<int>(1, 5);

        AssertComponents(set.Union(other), Interval.Inclusive<int>(0, 6));
        AssertComponents(
            set.Intersect(other),
            Interval.Inclusive<int>(1, 2),
            Interval.Inclusive<int>(4, 5));
        AssertComponents(
            set.Except(other),
            Interval.InclusiveExclusive<int>(0, 1),
            Interval.ExclusiveInclusive<int>(5, 6));
    }

    [TestMethod]
    [DataRow(Backend.Interval)]
    [DataRow(Backend.ValueInterval)]
    [DataRow(Backend.CompactValueInterval)]
    public void MultiInterval_Contains_Untyped(Backend backend)
    {
        IIntervalSet set = CreateA(backend);

        Assert.IsTrue(set.Contains(0));
        Assert.IsTrue(set.Contains(2));
        Assert.IsFalse(set.Contains(3));
        Assert.IsTrue(set.Contains(4));
        Assert.IsFalse(set.Contains(7));
        Assert.IsFalse(set.Contains("5"));
        Assert.IsFalse(set.Contains(null));
    }

    [TestMethod]
    [DataRow(Backend.Interval)]
    [DataRow(Backend.ValueInterval)]
    [DataRow(Backend.CompactValueInterval)]
    public void MultiInterval_IsDegenerate(Backend backend)
    {
        IIntervalSet empty = Create(backend);
        IIntervalSet singleton = Create(backend, Interval.Degenerate<int>(1));
        IIntervalSet twoPoints = Create(
            backend,
            Interval.Degenerate<int>(1),
            Interval.Degenerate<int>(3));
        IIntervalSet continuous = Create(backend, Interval.Inclusive<int>(1, 3));

        Assert.IsFalse(empty.IsDegenerate);
        Assert.IsTrue(singleton.IsDegenerate);
        Assert.IsFalse(twoPoints.IsDegenerate);
        Assert.IsFalse(continuous.IsDegenerate);
    }

    [TestMethod]
    [DataRow(Backend.Interval)]
    [DataRow(Backend.ValueInterval)]
    [DataRow(Backend.CompactValueInterval)]
    public void MultiInterval_Normalization(Backend backend)
    {
        var coalesced = Create(
            backend,
            Interval.Inclusive<int>(4, 6),
            Interval.ExclusiveInclusive<int>(2, 4),
            Interval.Inclusive<int>(0, 2));
        var withHole = Create(
            backend,
            Interval.InclusiveExclusive<int>(0, 2),
            Interval.ExclusiveInclusive<int>(2, 4));

        AssertComponents(coalesced, Interval.Inclusive<int>(0, 6));
        AssertComponents(
            withHole,
            Interval.InclusiveExclusive<int>(0, 2),
            Interval.ExclusiveInclusive<int>(2, 4));
    }

    [TestMethod]
    [DataRow(Backend.Interval)]
    [DataRow(Backend.ValueInterval)]
    [DataRow(Backend.CompactValueInterval)]
    public void MultiInterval_Complement(Backend backend)
    {
        AssertComponents(
            CreateA(backend).Complement(),
            Interval.ToExclusive<int>(0),
            Interval.Exclusive<int>(2, 4),
            Interval.FromExclusive<int>(6));
    }

    [TestMethod]
    [DataRow(Backend.Interval)]
    [DataRow(Backend.ValueInterval)]
    [DataRow(Backend.CompactValueInterval)]
    public void MultiInterval_SetEquals(Backend backend)
    {
        var a = CreateA(backend);
        var b = Create(
            backend,
            Interval.Inclusive<int>(4, 6),
            Interval.Inclusive<int>(0, 1),
            Interval.Inclusive<int>(1, 2));

        Assert.IsTrue(a.SetEquals(b));
        Assert.AreEqual(a, b);
        Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
    }

    [TestMethod]
    [DataRow(Backend.Interval)]
    [DataRow(Backend.ValueInterval)]
    [DataRow(Backend.CompactValueInterval)]
    public void MultiInterval_SymmetricExcept_And_Relations(Backend backend)
    {
        var set = CreateA(backend);
        var other = ValueInterval.Inclusive<int>(1, 5);
        var subset = ValueInterval.Inclusive<int>(1, 2);
        var multiInterval = Create(backend, Interval.Inclusive<int>(1, 2));

        AssertComponents(
            set.SymmetricExcept(other),
            Interval.InclusiveExclusive<int>(0, 1),
            Interval.Exclusive<int>(2, 4),
            Interval.ExclusiveInclusive<int>(5, 6));
        Assert.IsTrue(set.IsSupersetOf(subset));
        Assert.IsTrue(set.IsProperSupersetOf(subset));
        Assert.IsTrue(multiInterval.IsSubsetOf(set));
        Assert.IsTrue(set.Overlaps(other));
        Assert.IsFalse(set.SetEquals(other));
    }

    [TestMethod]
    [DataRow(Backend.Interval)]
    [DataRow(Backend.ValueInterval)]
    [DataRow(Backend.CompactValueInterval)]
    public void MultiInterval_FunctionalComposition(Backend backend)
    {
        var set = Create(backend);

        set = set.Union(ValueInterval.Inclusive<int>(1, 3));
        set = set.Union(ValueInterval.Inclusive<int>(5, 7));
        AssertComponents(
            set,
            Interval.Inclusive<int>(1, 3),
            Interval.Inclusive<int>(5, 7));

        set = set.Complement();
        Assert.IsTrue(set.Contains(0));
        Assert.IsFalse(set.Contains(2));
        Assert.IsTrue(set.Contains(4));
        Assert.IsFalse(set.Contains(6));
    }

    [TestMethod]
    [DataRow(Backend.Interval)]
    [DataRow(Backend.ValueInterval)]
    [DataRow(Backend.CompactValueInterval)]
    public void MultiInterval_FunctionalAlgebra(Backend backend)
    {
        var set = CreateA(backend);

        set = set.Union(CreateB(backend));
        AssertComponents(set, Interval.Inclusive<int>(0, 6));

        set = set.Intersect(ValueInterval.Inclusive<int>(1, 5));
        AssertComponents(set, Interval.Inclusive<int>(1, 5));

        set = set.Except(ValueInterval.Inclusive<int>(2, 4));
        AssertComponents(
            set,
            Interval.InclusiveExclusive<int>(1, 2),
            Interval.ExclusiveInclusive<int>(4, 5));

        set = set.SymmetricExcept(ValueInterval.Inclusive<int>(0, 2));
        AssertComponents(
            set,
            Interval.InclusiveExclusive<int>(0, 1),
            Interval.Inclusive<int>(2, 2),
            Interval.ExclusiveInclusive<int>(4, 5));

        set = set.Complement();
        AssertComponents(
            set,
            Interval.ToExclusive<int>(0),
            Interval.InclusiveExclusive<int>(1, 2),
            Interval.ExclusiveInclusive<int>(2, 4),
            Interval.FromExclusive<int>(5));
    }

    [TestMethod]
    [DataRow(Backend.Interval)]
    [DataRow(Backend.ValueInterval)]
    [DataRow(Backend.CompactValueInterval)]
    public void MultiInterval_Operations_PreserveSource(Backend backend)
    {
        var source = CreateA(backend);
        int sourceHashCode = source.GetHashCode();
        var result = source.Union(ValueInterval.Inclusive<int>(1, 5));

        AssertComponents(
            source,
            Interval.Inclusive<int>(0, 2),
            Interval.Inclusive<int>(4, 6));
        AssertComponents(result, Interval.Inclusive<int>(0, 6));
        Assert.AreEqual(sourceHashCode, source.GetHashCode());
    }

    [TestMethod]
    [DataRow(Backend.Interval)]
    [DataRow(Backend.ValueInterval)]
    [DataRow(Backend.CompactValueInterval)]
    public void MultiInterval_IdentityOperation_ReusesInstance(Backend backend)
    {
        var source = CreateA(backend);
        var empty = Create(backend);

        Assert.AreSame(source, source.Union(source));
        Assert.AreSame(empty, empty.Intersect(source));
        Assert.AreSame(empty, source.Intersect(empty));
        Assert.AreSame(empty, source.Except(source));
        Assert.AreSame(empty, source.Intersect(ValueInterval.Empty<int>()));
    }

    [TestMethod]
    [DataRow(Backend.Interval)]
    [DataRow(Backend.ValueInterval)]
    [DataRow(Backend.CompactValueInterval)]
    public void MultiInterval_InterfaceAlgebra(Backend backend)
    {
        var multiInterval = CreateA(backend);
        var result = multiInterval.Union(CreateB(backend));

        Assert.IsTrue(result.Contains(3));
        Assert.IsFalse(multiInterval.Contains(3));
    }

    [TestMethod]
    public void MultiInterval_Factory_CustomComparer()
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        var set = MultiInterval.Empty<string>(comparer);

        set = set.Union(Interval.Inclusive("a", "c", comparer));

        Assert.AreSame(comparer, set.Comparer);
        Assert.IsTrue(set.Contains("B"));
    }

    [TestMethod]
    public void MultiInterval_Operation_IncompatibleComparer()
    {
        var set = MultiInterval.Create(Interval.Inclusive("a", "b", StringComparer.Ordinal));
        var incompatible = Interval.Inclusive("c", "d", StringComparer.OrdinalIgnoreCase);

        Assert.ThrowsExactly<ArgumentException>(() => set.Union(incompatible));

        AssertComponents(set, Interval.Inclusive("a", "b", StringComparer.Ordinal));
        Assert.AreSame(StringComparer.Ordinal, set.Comparer);
    }

    [TestMethod]
    public void MultiInterval_Factory_UnconstrainedGeneric()
    {
        var set = CreateEmpty<int>();

        set = set.Union(ValueInterval.Degenerate<int>(42));

        Assert.IsTrue(set.IsDegenerate);
        Assert.IsTrue(set.Contains(42));
        Assert.AreNotEqual(typeof(Interval<int>), set.Components.Single().GetType());
    }

    static MultiInterval<T> CreateEmpty<T>() => MultiInterval.Empty<T>();

    static IMultiInterval<int> CreateA(Backend backend) =>
        Create(
            backend,
            Interval.Inclusive<int>(0, 2),
            Interval.Inclusive<int>(4, 6));

    static IMultiInterval<int> CreateB(Backend backend) =>
        Create(backend, Interval.Inclusive<int>(1, 5));

    static IMultiInterval<int> Create(Backend backend, params Interval<int>[] intervals)
    {
        if (backend == Backend.Interval)
            return MultiInterval.Create(intervals);

        var valueIntervals = intervals.Select(x => new ValueInterval<int>(x.From, x.To));

        return backend switch
        {
            Backend.ValueInterval => MultiInterval.Create(valueIntervals),
            Backend.CompactValueInterval => MultiInterval.Create<int, ValueInterval<int>>(valueIntervals),
            _ => throw new ArgumentOutOfRangeException(nameof(backend))
        };
    }

    static void AssertComponents<T>(IIntervalSet<T> actual, params IInterval<T>[] expected)
    {
        var actualComponents = actual.Components.ToArray();
        Assert.HasCount(expected.Length, actualComponents);

        for (int i = 0; i < expected.Length; ++i)
            Assert.IsTrue(actualComponents[i].IntervalEquals(expected[i]));
    }

    public enum Backend
    {
        Interval,
        ValueInterval,
        CompactValueInterval
    }
}
