// Gapotchenko.FX
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using System.Globalization;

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
            ValueInterval.Inclusive(0, 2),
            ValueInterval.Inclusive(4, 6));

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
            ValueInterval.Inclusive(1, 3));

        Assert.IsTrue(set.Contains(2));
        Assert.IsInstanceOfType<ValueInterval<int>>(set.Components.Single());
    }

    [TestMethod]
    public void MultiInterval_Factory_NonGenericComparable_SelectsValueBackend()
    {
        var set = MultiInterval.Infinite<WarningId>();

        Assert.IsTrue(set.Contains(WarningId.First));
        Assert.IsTrue(set.Contains(WarningId.Last));
        Assert.IsInstanceOfType<ValueInterval<WarningId>>(set.Components.Single());
    }

    [TestMethod]
    public void MultiInterval_FromValues()
    {
        var set = MultiInterval.FromValues([3, 1, 3]);

        AssertComponents(
            set,
            Interval.Degenerate(1),
            Interval.Degenerate(3));
        Assert.IsInstanceOfType<ValueInterval<int>>(set.Components.First());
        Assert.AreSame(MultiInterval.Empty<int>(), MultiInterval.FromValues(Array.Empty<int>()));
    }

    [TestMethod]
    public void MultiInterval_RepresentationSelection_Sparse()
    {
        var sparse = MultiInterval.FromValues([1, 3, 5]);
        var hybrid = MultiInterval.FromValues([1, 2, 4, 6]);
        var dense = MultiInterval.FromValues([1, 2, 3]);
        var constructed = MultiInterval.Create(
            ValueInterval.Degenerate(1),
            ValueInterval.Degenerate(3),
            ValueInterval.Degenerate(5));
        var algebraic = MultiInterval.Create(
            ValueInterval.Inclusive(1, 2),
            ValueInterval.Degenerate(4)).Union(
                ValueInterval.Degenerate(6));

        Assert.AreEqual(SparseRepresentationTypeName, sparse.GetType().Name);
        Assert.AreEqual(SparseRepresentationTypeName, hybrid.GetType().Name);
        Assert.AreEqual(SparseRepresentationTypeName, constructed.GetType().Name);
        Assert.AreEqual(SparseRepresentationTypeName, algebraic.GetType().Name);
        Assert.AreNotEqual(SparseRepresentationTypeName, dense.GetType().Name);
        AssertComponents(
            sparse,
            Interval.Degenerate(1),
            Interval.Degenerate(3),
            Interval.Degenerate(5));
        AssertComponents(
            hybrid,
            Interval.Inclusive(1, 2),
            Interval.Degenerate(4),
            Interval.Degenerate(6));
    }

    const string SparseRepresentationTypeName = "Sparse";

    [TestMethod]
    public void MultiInterval_Normalization_ScalarConvergence()
    {
        AssertComponents(
            MultiInterval.FromValues([1, 2, 3]),
            Interval.Inclusive(1, 3));

        AssertComponents(
            MultiInterval.FromValues([1.0, 2.0, 3.0]),
            Interval.Degenerate(1.0),
            Interval.Degenerate(2.0),
            Interval.Degenerate(3.0));
    }

    [TestMethod]
    public void MultiInterval_Normalization_ScalarConvergence_MirroredComparer()
    {
        var comparer = Comparer<int>.Create((x, y) => y.CompareTo(x));

        AssertComponents(
            MultiInterval.FromValues([1, 2, 3], comparer),
            Interval.Inclusive(3, 1, comparer));
    }

    [TestMethod]
    public void MultiInterval_Normalization_ScalarConvergence_Enum()
    {
        AssertComponents(
            MultiInterval.FromValues(
                [WarningId.First, WarningId.Second, WarningId.Last]),
            ValueInterval.Inclusive(WarningId.First, WarningId.Last));
    }

    [TestMethod]
    public void MultiInterval_FromValues_CustomComparer()
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        var set = MultiInterval.FromValues(["b", "A", "a"], comparer);

        Assert.AreSame(comparer, set.Comparer);
        Assert.IsTrue(set.Contains("B"));
        Assert.HasCount(2, set.Components);

        var nullableSet = MultiInterval.FromValues(
            [null, "a"],
            Comparer<string?>.Default);

        Assert.IsTrue(nullableSet.Contains(null));
    }

    [TestMethod]
    [DynamicData(nameof(MultiInterval_Backends))]
    public void MultiInterval_Algebra(Backend backend)
    {
        var set = CreateA(backend);
        var other = ValueInterval.Inclusive(1, 5);

        AssertComponents(set.Union(other), Interval.Inclusive(0, 6));
        AssertComponents(
            set.Intersect(other),
            Interval.Inclusive(1, 2),
            Interval.Inclusive(4, 5));
        AssertComponents(
            set.Except(other),
            Interval.InclusiveExclusive(0, 1),
            Interval.ExclusiveInclusive(5, 6));
    }

    [TestMethod]
    [DynamicData(nameof(MultiInterval_Backends))]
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
    [DynamicData(nameof(MultiInterval_Backends))]
    public void MultiInterval_IsDegenerate(Backend backend)
    {
        IIntervalSet empty = Create(backend);
        IIntervalSet singleton = Create(backend, Interval.Degenerate(1));
        IIntervalSet twoPoints = Create(
            backend,
            Interval.Degenerate(1),
            Interval.Degenerate(3));
        IIntervalSet continuous = Create(backend, Interval.Inclusive(1, 3));

        Assert.IsFalse(empty.IsDegenerate);
        Assert.IsTrue(singleton.IsDegenerate);
        Assert.IsFalse(twoPoints.IsDegenerate);
        Assert.IsFalse(continuous.IsDegenerate);
    }

    [TestMethod]
    [DynamicData(nameof(MultiInterval_Backends))]
    public void MultiInterval_Normalization(Backend backend)
    {
        var coalesced = Create(
            backend,
            Interval.Inclusive(4, 6),
            Interval.ExclusiveInclusive(2, 4),
            Interval.Inclusive(0, 2));
        var withHole = Create(
            backend,
            Interval.InclusiveExclusive(0, 2),
            Interval.ExclusiveInclusive(2, 4));

        AssertComponents(coalesced, Interval.Inclusive(0, 6));
        AssertComponents(
            withHole,
            Interval.InclusiveExclusive(0, 2),
            Interval.ExclusiveInclusive(2, 4));
    }

    [TestMethod]
    [DynamicData(nameof(MultiInterval_Backends))]
    public void MultiInterval_Complement(Backend backend)
    {
        AssertComponents(
            CreateA(backend).Complement(),
            Interval.ToExclusive(0),
            Interval.Exclusive(2, 4),
            Interval.FromExclusive(6));
    }

    [TestMethod]
    [DynamicData(nameof(MultiInterval_Backends))]
    public void MultiInterval_SetEquals(Backend backend)
    {
        var a = CreateA(backend);
        var b = Create(
            backend,
            Interval.Inclusive(4, 6),
            Interval.Inclusive(0, 1),
            Interval.Inclusive(1, 2));

        Assert.IsTrue(a.SetEquals(b));
        Assert.AreEqual(a, b);
        Assert.AreEqual(a.GetHashCode(), b.GetHashCode());
    }

    [TestMethod]
    [DynamicData(nameof(MultiInterval_Backends))]
    public void MultiInterval_SymmetricExcept_And_Relations(Backend backend)
    {
        var set = CreateA(backend);
        var other = ValueInterval.Inclusive(1, 5);
        var subset = ValueInterval.Inclusive(1, 2);
        var multiInterval = Create(backend, Interval.Inclusive(1, 2));

        AssertComponents(
            set.SymmetricExcept(other),
            Interval.InclusiveExclusive(0, 1),
            Interval.Exclusive(2, 4),
            Interval.ExclusiveInclusive(5, 6));
        Assert.IsTrue(set.IsSupersetOf(subset));
        Assert.IsTrue(set.IsProperSupersetOf(subset));
        Assert.IsTrue(multiInterval.IsSubsetOf(set));
        Assert.IsTrue(set.Overlaps(other));
        Assert.IsFalse(set.SetEquals(other));
    }

    [TestMethod]
    [DynamicData(nameof(MultiInterval_Backends))]
    public void MultiInterval_FunctionalComposition(Backend backend)
    {
        var set = Create(backend);

        set = set.Union(ValueInterval.Inclusive(1, 3));
        set = set.Union(ValueInterval.Inclusive(5, 7));
        AssertComponents(
            set,
            Interval.Inclusive(1, 3),
            Interval.Inclusive(5, 7));

        set = set.Complement();
        Assert.IsTrue(set.Contains(0));
        Assert.IsFalse(set.Contains(2));
        Assert.IsTrue(set.Contains(4));
        Assert.IsFalse(set.Contains(6));
    }

    [TestMethod]
    [DynamicData(nameof(MultiInterval_Backends))]
    public void MultiInterval_FunctionalAlgebra(Backend backend)
    {
        var set = CreateA(backend);

        set = set.Union(CreateB(backend));
        AssertComponents(set, Interval.Inclusive(0, 6));

        set = set.Intersect(ValueInterval.Inclusive(1, 5));
        AssertComponents(set, Interval.Inclusive(1, 5));

        set = set.Except(ValueInterval.Inclusive(2, 4));
        AssertComponents(
            set,
            Interval.InclusiveExclusive(1, 2),
            Interval.ExclusiveInclusive(4, 5));

        set = set.SymmetricExcept(ValueInterval.Inclusive(0, 2));
        AssertComponents(
            set,
            Interval.InclusiveExclusive(0, 1),
            Interval.Inclusive(2, 2),
            Interval.ExclusiveInclusive(4, 5));

        set = set.Complement();
        AssertComponents(
            set,
            Interval.ToExclusive(0),
            Interval.InclusiveExclusive(1, 2),
            Interval.ExclusiveInclusive(2, 4),
            Interval.FromExclusive(5));
    }

    [TestMethod]
    [DynamicData(nameof(MultiInterval_Backends))]
    public void MultiInterval_Operations_PreserveSource(Backend backend)
    {
        var source = CreateA(backend);
        int sourceHashCode = source.GetHashCode();
        var result = source.Union(ValueInterval.Inclusive(1, 5));

        AssertComponents(
            source,
            Interval.Inclusive(0, 2),
            Interval.Inclusive(4, 6));
        AssertComponents(result, Interval.Inclusive(0, 6));
        Assert.AreEqual(sourceHashCode, source.GetHashCode());
    }

    [TestMethod]
    [DynamicData(nameof(MultiInterval_Backends))]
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
    [DynamicData(nameof(MultiInterval_Backends))]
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

        var exception = Assert.ThrowsExactly<ArgumentException>(() => set.Union(incompatible));
        Assert.AreEqual("other", exception.ParamName);

        AssertComponents(set, Interval.Inclusive("a", "b", StringComparer.Ordinal));
        Assert.AreSame(StringComparer.Ordinal, set.Comparer);
    }

    [TestMethod]
    [DynamicData(nameof(MultiInterval_Backends))]
    public void MultiInterval_Formatting(Backend backend)
    {
        var multiInterval = CreateA(backend);
        var empty = Create(backend);
        var infinite = Create(backend, Interval.Infinite<int>());

        Assert.AreEqual("[0,2] | [4,6]", multiInterval.ToString());
        Assert.AreEqual("[0,2] | [4,6]", multiInterval.ToString("G", null));
        Assert.AreEqual("[0,2] ∪ [4,6]", multiInterval.ToString("U", null));
        Assert.AreEqual("{}", empty.ToString());
        Assert.AreEqual("∅", empty.ToString("U", null));
        Assert.AreEqual("inf", infinite.ToString());
        Assert.AreEqual("∞", infinite.ToString("U", null));
    }

    [TestMethod]
    public void MultiInterval_Formatting_CultureSpecific()
    {
        var multiInterval = MultiInterval.Create(
            ValueInterval.Inclusive(10.5f, 20.3f),
            ValueInterval.Inclusive(30.5f, 40.3f));

        Assert.AreEqual(
            "[10.5,20.3] | [30.5,40.3]",
            multiInterval.ToString("G", CultureInfo.InvariantCulture));
        Assert.AreEqual(
            "[10,5;20,3] ∪ [30,5;40,3]",
            multiInterval.ToString("U", CultureInfo.GetCultureInfo("de-DE")));
    }

    [TestMethod]
    public void MultiInterval_Formatting_InvalidFormat()
    {
        var multiInterval = MultiInterval.Empty<int>();

        Assert.ThrowsExactly<FormatException>(() => multiInterval.ToString("X", null));
    }

    [TestMethod]
    public void MultiInterval_Parsing()
    {
        var expected = MultiInterval.Create(
            ValueInterval.Inclusive(0, 2),
            ValueInterval.Inclusive(4, 6));

        Assert.IsTrue(MultiInterval.Parse<int>("[0,2] | [4,6]").SetEquals(expected));
        Assert.IsTrue(MultiInterval.Parse<int>(" [0,2]  ∪  [4,6] ").SetEquals(expected));
        Assert.IsTrue(MultiInterval.Parse<int>(expected.ToString()).SetEquals(expected));
        Assert.IsTrue(MultiInterval.Parse<int>(expected.ToString("U", null)).SetEquals(expected));
        Assert.IsInstanceOfType<ValueInterval<int>>(MultiInterval.Parse<int>("[0,2]").Components.Single());

        Assert.IsTrue(MultiInterval.Parse<int>("{}").IsEmpty);
        Assert.IsTrue(MultiInterval.Parse<int>("∅").IsEmpty);
        Assert.IsTrue(MultiInterval.Parse<int>("inf").IsInfinite);
        Assert.IsTrue(MultiInterval.Parse<int>("InF").IsInfinite);
        Assert.IsTrue(MultiInterval.Parse<int>("∞").IsInfinite);
        Assert.IsTrue(MultiInterval.Parse<int>("(-inf,inf)").IsInfinite);

        Assert.IsTrue(MultiInterval.Parse<int>("(-inf,inf) | [0,2]").IsInfinite);
        Assert.IsTrue(MultiInterval.Parse<int>("[0,2] ∪ (-∞,∞)").IsInfinite);

        Assert.IsNull(MultiInterval.Parse<int>((string?)null));
    }

    [TestMethod]
    public void MultiInterval_Parsing_GrammarSymbols()
    {
        var symbols = MultiInterval.Create(
            ValueInterval.Degenerate('|'),
            ValueInterval.Degenerate('∪'));

        Assert.IsTrue(MultiInterval.Parse<char>(symbols.ToString()).SetEquals(symbols));
        Assert.IsTrue(MultiInterval.Parse<char>(symbols.ToString("U", null)).SetEquals(symbols));

        Assert.IsNull(MultiInterval.TryParse<int>("inf | [0,2]"));
        Assert.IsNull(MultiInterval.TryParse<int>("∞ ∪ [0,2]"));
        Assert.IsNull(MultiInterval.TryParse<int>("[0,2] | inf"));
        Assert.IsNull(MultiInterval.TryParse<int>("[0,2] ∪ ∞"));
        Assert.IsNull(MultiInterval.TryParse<int>("inf|[0,2]"));
        Assert.IsNull(MultiInterval.TryParse<int>("inf∪[0,2]"));
        Assert.IsNull(MultiInterval.TryParse<int>("infinity"));
        Assert.IsNull(MultiInterval.TryParse<int>("infinf"));
        Assert.IsNull(MultiInterval.TryParse<int>("∞∞"));
        Assert.IsNull(MultiInterval.TryParse<int>("[0,2] [4,6]"));
    }

    [TestMethod]
    public void MultiInterval_Parsing_NormalizesComponents()
    {
        var multiInterval = MultiInterval.Parse<int>("[4,6] | [0,2] | {3}");

        Assert.HasCount(1, multiInterval.Components);
        Assert.IsTrue(multiInterval.SetEquals(Interval.Inclusive(0, 6)));
    }

    [TestMethod]
    public void MultiInterval_Parsing_CustomComparer()
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        var multiInterval = MultiInterval.Parse<string>("[a,c] | [e,g]", comparer: comparer);

        Assert.AreSame(comparer, multiInterval.Comparer);
        Assert.IsInstanceOfType<Interval<string>>(multiInterval.Components.First());
        Assert.IsTrue(multiInterval.Contains("B"));
        Assert.IsFalse(multiInterval.Contains("d"));
    }

    [TestMethod]
    public void MultiInterval_Parsing_CultureSpecific()
    {
        var multiInterval = MultiInterval.Parse<float>(
            "[10,5;20,3] | [30,5;40,3]",
            CultureInfo.GetCultureInfo("de-DE"));

        Assert.IsTrue(multiInterval.Contains(15.5f));
        Assert.IsTrue(multiInterval.Contains(35.5f));
        Assert.IsFalse(multiInterval.Contains(25.5f));
    }

    [TestMethod]
    public void MultiInterval_Parsing_InvalidFormat()
    {
        string[] inputs =
        [
            "",
            " ",
            "[0,2] |",
            "| [0,2]",
            "[0,2] || [4,6]",
            "[0,2] ∪ ∪ [4,6]",
            "[0,2] | invalid"
        ];

        foreach (var input in inputs)
        {
            Assert.IsNull(MultiInterval.TryParse<int>(input));
            Assert.IsFalse(MultiInterval.TryParse<int>(input, out var result));
            Assert.IsNull(result);
            Assert.ThrowsExactly<FormatException>(() => MultiInterval.Parse<int>(input));
        }
    }

    [TestMethod]
    public void MultiInterval_Factory_UnconstrainedGeneric()
    {
        var set = CreateEmpty<int>();

        set = set.Union(ValueInterval.Degenerate(42));

        Assert.IsTrue(set.IsDegenerate);
        Assert.IsTrue(set.Contains(42));
        Assert.AreNotEqual(typeof(Interval<int>), set.Components.Single().GetType());
    }

    static MultiInterval<T> CreateEmpty<T>() => MultiInterval.Empty<T>();

    static IEnumerable<Backend> MultiInterval_Backends { get; } =
    [
        Backend.Interval,
        Backend.ValueInterval
    ];

    static IMultiInterval<int> CreateA(Backend backend)
    {
        return Create(
            backend,
            Interval.Inclusive(0, 2),
            Interval.Inclusive(4, 6));
    }

    static IMultiInterval<int> CreateB(Backend backend)
    {
        return Create(backend, Interval.Inclusive(1, 5));
    }

    static IMultiInterval<int> Create(Backend backend, params Interval<int>[] intervals)
    {
        if (backend == Backend.Interval)
            return MultiInterval.Create(intervals);

        var valueIntervals = intervals.Select(x => new ValueInterval<int>(x.From, x.To));

        return backend switch
        {
            Backend.ValueInterval => MultiInterval.Create(valueIntervals),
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
        ValueInterval
    }

    enum WarningId
    {
        First,
        Second,
        Last
    }
}
