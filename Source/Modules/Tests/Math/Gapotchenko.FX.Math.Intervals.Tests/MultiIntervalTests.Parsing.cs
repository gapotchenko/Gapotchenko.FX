// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using System.Globalization;

namespace Gapotchenko.FX.Math.Intervals.Tests;

partial class MultiIntervalTests
{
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
    }

    [TestMethod]
    public void MultiInterval_Parsing_QuotedBounds()
    {
        var comparer = StringComparer.Ordinal;
        var expected = MultiInterval.Create(
            Interval.Inclusive("a[", "f] | [g∪", comparer),
            Interval.Inclusive("m;\"", "z\\", comparer));

        foreach (string format in new[] { "G", "U" })
        {
            string text = expected.ToString(format, CultureInfo.InvariantCulture);
            Assert.AreEqual(expected, MultiInterval.Parse<string>(text, CultureInfo.InvariantCulture, comparer));
        }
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
    [DataRow("")]
    [DataRow(" ")]
    [DataRow("[0,2] |")]
    [DataRow("| [0,2]")]
    [DataRow("[0,2] || [4,6]")]
    [DataRow("[0,2] ∪ ∪ [4,6]")]
    [DataRow("[0,2] | invalid")]
    [DataRow("[0,2] [4,6]")]
    [DataRow("inf | [0,2]")]
    [DataRow("∞ ∪ [0,2]")]
    [DataRow("[0,2] | inf")]
    [DataRow("[0,2] ∪ ∞")]
    [DataRow("inf|[0,2]")]
    [DataRow("inf∪[0,2]")]
    [DataRow("infinity")]
    [DataRow("infinf")]
    [DataRow("∞∞")]
    public void MultiInterval_Parsing_InvalidFormat(string input)
    {
        Assert.IsNull(MultiInterval.TryParse<int>(input));
        Assert.IsFalse(MultiInterval.TryParse<int>(input, out var result));
        Assert.IsNull(result);
        Assert.ThrowsExactly<FormatException>(() => MultiInterval.Parse<int>(input));
    }
}
