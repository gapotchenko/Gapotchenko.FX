// Gapotchenko.FX
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using System.Globalization;

namespace Gapotchenko.FX.Math.Intervals.Tests;

[TestClass]
public sealed partial class MultiIntervalTests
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
    public void MultiInterval_RepresentationSelection_Inverted()
    {
        var holes = MultiInterval.FromValues([1, 3, 5]);
        var inverted = MultiInterval.Infinite<int>().Except(holes);

        Assert.AreEqual(InvertedRepresentationTypeName, inverted.GetType().Name);
        Assert.IsTrue(inverted.Contains(0));
        Assert.IsFalse(inverted.Contains(1));
        Assert.IsTrue(inverted.Contains(2));
        Assert.IsFalse(inverted.Contains(3));
        Assert.IsTrue(inverted.Contains(4));
        Assert.IsFalse(inverted.Contains(5));
        Assert.IsTrue(inverted.Contains(6));
        AssertComponents(
            inverted,
            Interval.ToExclusive(1),
            Interval.Exclusive(1, 3),
            Interval.Exclusive(3, 5),
            Interval.FromExclusive(5));

        var complement = inverted.Complement();
        Assert.IsTrue(complement.SetEquals(holes));
        Assert.AreNotEqual(InvertedRepresentationTypeName, complement.GetType().Name);

        var restored = complement.Complement();
        Assert.AreEqual(InvertedRepresentationTypeName, restored.GetType().Name);
        Assert.AreEqual(inverted, restored);
        Assert.AreEqual(inverted.GetHashCode(), restored.GetHashCode());
        Assert.AreEqual(inverted.ToString(), restored.ToString());

        var parsed = MultiInterval.Parse<int>(inverted.ToString());
        Assert.AreEqual(InvertedRepresentationTypeName, parsed.GetType().Name);
        Assert.AreEqual(inverted, parsed);

        var filled = inverted.Union(ValueInterval.Degenerate(1));
        Assert.AreEqual(InvertedRepresentationTypeName, filled.GetType().Name);
        Assert.IsTrue(filled.Contains(1));
        Assert.IsFalse(filled.Contains(3));
        Assert.IsFalse(filled.Contains(5));

        var punctured = inverted.Except(ValueInterval.Degenerate(2));
        Assert.AreEqual(InvertedRepresentationTypeName, punctured.GetType().Name);
        Assert.IsFalse(punctured.Contains(2));

        var bounded = inverted.Intersect(ValueInterval.Inclusive(0, 4));
        Assert.IsTrue(bounded.Contains(0));
        Assert.IsFalse(bounded.Contains(1));
        Assert.IsTrue(bounded.Contains(2));
        Assert.IsFalse(bounded.Contains(3));
        Assert.IsTrue(bounded.Contains(4));
    }

    [TestMethod]
    public void MultiInterval_RepresentationSelection_Inverted_RangeHoles()
    {
        var holes = MultiInterval.Create(
            ValueInterval.Inclusive(1, 2),
            ValueInterval.Inclusive(4, 5));
        var inverted = MultiInterval.Infinite<int>().Except(holes);

        Assert.AreEqual(InvertedRepresentationTypeName, inverted.GetType().Name);
        Assert.IsTrue(inverted.Contains(0));
        Assert.IsFalse(inverted.Contains(1));
        Assert.IsFalse(inverted.Contains(2));
        Assert.IsTrue(inverted.Contains(3));
        Assert.IsFalse(inverted.Contains(4));
        Assert.IsFalse(inverted.Contains(5));
        Assert.IsTrue(inverted.Contains(6));
        Assert.IsTrue(inverted.Complement().SetEquals(holes));
    }

    [TestMethod]
    public void MultiInterval_RepresentationSelection_Inverted_CustomComparer()
    {
        var comparer = StringComparer.OrdinalIgnoreCase;
        var holes = MultiInterval.FromValues(["b", "d"], comparer);
        var inverted = MultiInterval.Infinite<string>(comparer).Except(holes);

        Assert.AreEqual(InvertedRepresentationTypeName, inverted.GetType().Name);
        Assert.AreSame(comparer, inverted.Comparer);
        Assert.IsFalse(inverted.Contains("B"));
        Assert.IsTrue(inverted.Contains("c"));
        Assert.IsFalse(inverted.Contains("D"));
        Assert.IsTrue(inverted.Complement().SetEquals(holes));
    }

    const string InvertedRepresentationTypeName = "Inverted";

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
    public void MultiInterval_Normalization_CustomComparer()
    {
        var comparer = Comparer<int>.Create((x, y) => y.CompareTo(x));

        AssertComponents(
            MultiInterval.FromValues([1, 2, 3], comparer),
            Interval.Degenerate(3, comparer),
            Interval.Degenerate(2, comparer),
            Interval.Degenerate(1, comparer));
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
    public void MultiInterval_DiscreteSubtraction_PreservesBoundaryShape()
    {
        var expected = MultiInterval.FromValues([4, 5, 6]);
        var actual = MultiInterval.Create(ValueInterval.Inclusive(3, 6))
            .Except(ValueInterval.Degenerate(3));

        AssertComponents(actual, ValueInterval.ExclusiveInclusive(3, 6));
        Assert.AreNotEqual(expected, actual);
        Assert.IsTrue(actual.SetEquals(expected));
        Assert.IsTrue(actual.SetEquals(ValueInterval.ExclusiveInclusive(3, 6)));
        Assert.IsTrue(actual.IsSubsetOf(ValueInterval.ExclusiveInclusive(3, 6)));
        Assert.IsTrue(actual.IsSupersetOf(ValueInterval.ExclusiveInclusive(3, 6)));
    }

    [TestMethod]
    public void MultiInterval_Except_SubtractorsWithinAndAcrossComponents()
    {
        var source = MultiInterval.Create(
            ValueInterval.Inclusive(0, 10),
            ValueInterval.Inclusive(20, 30),
            ValueInterval.Inclusive(40, 50),
            ValueInterval.Inclusive(60, 70));
        var subtractors = MultiInterval.Create(
            ValueInterval.Inclusive(-5, -1),
            ValueInterval.Inclusive(1, 2),
            ValueInterval.Inclusive(4, 5),
            ValueInterval.Inclusive(8, 42),
            ValueInterval.Inclusive(60, 70),
            ValueInterval.Inclusive(90, 100));

        AssertComponents(
            source.Except(subtractors),
            ValueInterval.InclusiveExclusive(0, 1),
            ValueInterval.Exclusive(2, 4),
            ValueInterval.Exclusive(5, 8),
            ValueInterval.ExclusiveInclusive(42, 50));
    }

    [TestMethod]
    public void MultiInterval_Except_InterleavedComponents_LinearComparisons()
    {
        int comparisons = 0;
        var comparer = Comparer<int>.Create((x, y) =>
        {
            ++comparisons;
            return x.CompareTo(y);
        });

        const int componentCount = 512;
        var indexes = Enumerable.Range(0, componentCount);
        var source = MultiInterval.FromValues(indexes.Select(i => i * 4), comparer);
        var subtractors = MultiInterval.FromValues(indexes.Select(i => i * 4 + 2), comparer);

        comparisons = 0;
        var result = source.Except(subtractors);

        Assert.IsTrue(comparisons < 32 * (componentCount + componentCount));
        Assert.AreEqual(source, result);
    }

    [TestMethod]
    public void MultiInterval_DiscreteIntersection_DiscardsEmptyGap()
    {
        var left = MultiInterval.Create(ValueInterval.InclusiveExclusive(1, 3));
        var right = ValueInterval.ExclusiveInclusive(2, 5);

        Assert.IsFalse(left.Overlaps(right));
        Assert.IsTrue(left.Intersect(right).IsEmpty);
        Assert.IsTrue(left.SetEquals(ValueInterval.Inclusive(1, 2)));
        Assert.IsTrue(MultiInterval.Create(ValueInterval.Exclusive(2, 3)).IsEmpty);
        Assert.IsTrue(MultiInterval.Empty<int>().SetEquals(ValueInterval.Exclusive(2, 3)));
    }

    [TestMethod]
    public void MultiInterval_DiscreteNormalization_AtTypeLimits()
    {
        Assert.IsTrue(MultiInterval.Create(ValueInterval.FromExclusive(byte.MaxValue)).IsEmpty);
        Assert.IsTrue(MultiInterval.Create(ValueInterval.ToExclusive(byte.MinValue)).IsEmpty);

        var all = MultiInterval.Create(ValueInterval.Inclusive(byte.MinValue, byte.MaxValue));
        Assert.IsTrue(all.IsInfinite);
        Assert.IsTrue(all.Complement().IsEmpty);
        Assert.AreNotEqual(MultiInterval.Infinite<byte>(), all);
        Assert.IsTrue(all.SetEquals(MultiInterval.Infinite<byte>()));
        Assert.AreEqual(all, MultiInterval.Parse<byte>(all.ToString()));

        var extremes = MultiInterval.Create(
            ValueInterval.ToInclusive(byte.MinValue),
            ValueInterval.FromInclusive(byte.MaxValue));
        AssertComponents(extremes, ValueInterval.ToInclusive(byte.MinValue), ValueInterval.FromInclusive(byte.MaxValue));
        Assert.AreEqual(extremes, extremes.Complement().Complement());
        AssertComponents(extremes.Complement(), ValueInterval.Exclusive(byte.MinValue, byte.MaxValue));
    }

    [TestMethod]
    public void MultiInterval_Equality_PreservesBoundaryShape()
    {
        var halfOpen = MultiInterval.Create(ValueInterval.InclusiveExclusive(1, 3));
        var closed = MultiInterval.Create(ValueInterval.Inclusive(1, 2));
        var sameShape = MultiInterval.Create(Interval.InclusiveExclusive(1, 3));

        AssertComponents(halfOpen, ValueInterval.InclusiveExclusive(1, 3));
        Assert.IsTrue(halfOpen.SetEquals(closed));
        Assert.IsTrue(closed.SetEquals(halfOpen));
        Assert.IsFalse(halfOpen.Equals(closed));
        Assert.IsFalse(halfOpen == closed);
        Assert.IsTrue(halfOpen != closed);
        Assert.AreEqual(halfOpen, sameShape);
        Assert.AreEqual(halfOpen.GetHashCode(), sameShape.GetHashCode());
        Assert.HasCount(2, new HashSet<MultiInterval<int>> { halfOpen, closed, sameShape });
        Assert.AreEqual(halfOpen, MultiInterval.Parse<int>(halfOpen.ToString()));
    }

    [TestMethod]
    public void MultiInterval_Equality_UsesOrderingComparer()
    {
        var comparer = Comparer<string>.Create(StringComparer.OrdinalIgnoreCase.Compare);
        var lower = MultiInterval.Create(Interval.Inclusive("a", "c", comparer));
        var upper = MultiInterval.Create(Interval.Inclusive("A", "C", comparer));

        Assert.AreEqual(lower, upper);
        Assert.AreEqual(lower.GetHashCode(), upper.GetHashCode());
    }

    [TestMethod]
    public void MultiInterval_RepresentationSelection_PreservesFiniteExteriorBoundary()
    {
        var expectedFirst = ValueInterval.InclusiveExclusive(int.MinValue, 1);
        var finite = MultiInterval.Create(
            expectedFirst,
            ValueInterval.Exclusive(1, 3),
            ValueInterval.Exclusive(3, 5),
            ValueInterval.FromExclusive(5));
        var unbounded = MultiInterval.Infinite<int>().Except(MultiInterval.FromValues([1, 3, 5]));

        Assert.IsTrue(finite.Components.First().IntervalEquals(expectedFirst));
        Assert.IsTrue(finite.SetEquals(unbounded));
        Assert.AreNotEqual(finite, unbounded);
    }

    [TestMethod]
    public void MultiInterval_FloatingPointNeighbors_StaySeparate()
    {
        var first = 1.0;
        var second = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(first) + 1);
        AssertComponents(
            MultiInterval.FromValues([first, second]),
            ValueInterval.Degenerate(first),
            ValueInterval.Degenerate(second));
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
    public void MultiInterval_Equality()
    {
        var a = (MultiInterval<int>)CreateA(Backend.Interval);
        var b = (MultiInterval<int>)CreateA(Backend.ValueInterval);
        var c = MultiInterval.Create(ValueInterval.Inclusive(0, 6));

        Assert.AreNotSame(a, b);
        Assert.AreEqual(a, b);
        Assert.IsTrue(a.Equals(b));
        Assert.IsTrue(a == b);
        Assert.IsFalse(a != b);
        Assert.AreEqual(a.GetHashCode(), b.GetHashCode());

        Assert.AreNotEqual(a, c);
        Assert.IsFalse(a == c);
        Assert.IsTrue(a != c);

        MultiInterval<int>? nullMultiInterval = null;
        Assert.IsTrue(nullMultiInterval == null);
        Assert.IsFalse(nullMultiInterval == a);
        Assert.IsFalse(a == null);
    }

    [TestMethod]
    public void MultiInterval_Equality_IntervalSet()
    {
        var interval = Interval.InclusiveExclusive(1, 3);
        var valueInterval = ValueInterval.InclusiveExclusive(1, 3);
        IIntervalSet<int> sameValues = ValueInterval.Inclusive(1, 2);
        var multiInterval = MultiInterval.Create(interval);

        Assert.IsTrue(multiInterval.Equals(interval));
        Assert.IsTrue(multiInterval.Equals(valueInterval));
        Assert.IsTrue(multiInterval == interval);
        Assert.IsTrue(multiInterval == valueInterval);
        Assert.IsTrue(interval == multiInterval);
        Assert.IsTrue(valueInterval == multiInterval);

        Assert.IsTrue(multiInterval.SetEquals(sameValues));
        Assert.IsFalse(multiInterval.Equals(sameValues));
        Assert.IsTrue(multiInterval != sameValues);
        Assert.IsTrue(interval != sameValues);
        Assert.IsTrue(valueInterval != sameValues);
    }

    [TestMethod]
    [DataRow("[1,3)")]
    [DataRow("{}")]
    public void MultiInterval_ObjectEquality_SingleInterval(string text)
    {
        var valueInterval = ValueInterval.Parse<int>(text, CultureInfo.InvariantCulture);
        Interval<int> interval = valueInterval;
        var multiInterval = MultiInterval.Create(interval);

        Assert.IsTrue(multiInterval.Equals((object)valueInterval));
        Assert.IsTrue(valueInterval.Equals((object)multiInterval));
        Assert.AreEqual(interval.GetHashCode(), multiInterval.GetHashCode());
        Assert.AreEqual(valueInterval.GetHashCode(), multiInterval.GetHashCode());

        var miSet = new HashSet<IIntervalSet<int>> { multiInterval };
        Assert.Contains(valueInterval, miSet);

        var viSet = new HashSet<ValueInterval<int>> { valueInterval };
        Assert.Contains(multiInterval, viSet);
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
    [DataRow("[1,3)", "(2,5]")]
    [DataRow("[1,3)", "[1,2]")]
    [DataRow("[0,2] | [5,7] | [10,12]", "[1,10]")]
    [DataRow("[0,7]", "[1,2] | [4,5]")]
    [DataRow("(-inf,0) | (0,2) | (2,inf)", "[0,2]")]
    [DataRow("inf", "[-2,2]")]
    [DataRow("(-inf,1]", "(1,inf)")]
    [DataRow("{}", "[1,3)")]
    public void MultiInterval_SymmetricExcept_PreservesComposedBoundaryShape(string left, string right)
    {
        var a = MultiInterval.Parse<int>(left, CultureInfo.InvariantCulture);
        var b = MultiInterval.Parse<int>(right, CultureInfo.InvariantCulture);
        var expected = a.Union(b).Except(a.Intersect(b));

        Assert.AreEqual(expected, a.SymmetricExcept(b));
        Assert.AreEqual(expected, b.SymmetricExcept(a));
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
