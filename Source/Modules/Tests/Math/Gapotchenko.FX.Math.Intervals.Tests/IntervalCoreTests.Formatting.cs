// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2022

using System.Globalization;

namespace Gapotchenko.FX.Math.Intervals.Tests;

partial class IntervalCoreTests
{
    [TestMethod]
    public void Interval_Core_ToString_Infinite()
    {
        var interval = NewInterval(ValueInterval.Infinite<int>());

        Assert.AreEqual("(-inf,inf)", interval.ToString());
        Assert.AreEqual("(-∞,∞)", interval.ToString("U", null));
    }

    [TestMethod]
    public void Interval_Core_ToString_Empty()
    {
        var interval = NewInterval(ValueInterval.Empty<int>());

        Assert.AreEqual("{}", interval.ToString());
        Assert.AreEqual("∅", interval.ToString("U", null));
    }

    [TestMethod]
    public void Interval_Core_ToString_CultureSpecific()
    {
        var interval = NewInterval(ValueInterval.Inclusive(10.5f, 20.3f));

        Assert.AreEqual("[10.5,20.3]", interval.ToString(null, CultureInfo.InvariantCulture));
        Assert.AreEqual("[10,5;20,3]", interval.ToString(null, CultureInfo.GetCultureInfo("de-DE")));
    }

    [TestMethod]
    [DataRow("", "[\"\",\"\"]")]
    [DataRow(" a ", "[\" a \",\" a \"]")]
    [DataRow("a,b", "[a,b;a,b]")]
    [DataRow("a;b", "[\"a;b\",\"a;b\"]")]
    [DataRow("x] | [y", "[\"x] | [y\",\"x] | [y\"]")]
    [DataRow("a\"b\\", "[\"a\\\"b\\\\\",\"a\\\"b\\\\\"]")]
    [DataRow("+InF", "[\"+InF\",\"+InF\"]")]
    [DataRow("∞", "[\"∞\",\"∞\"]")]
    public void Interval_Core_QuotedString_RoundTrip(string value, string expected)
    {
        var interval = NewInterval(ValueInterval.Degenerate(value));
        foreach (string format in new[] { "G", "U" })
        {
            string text = interval.ToString(format, CultureInfo.InvariantCulture);
            Assert.AreEqual(expected, text);

            var parsed = Parse<string>(text, CultureInfo.InvariantCulture);
            Assert.AreEqual(IntervalBoundaryKind.Inclusive, parsed.From.Kind);
            Assert.AreEqual(IntervalBoundaryKind.Inclusive, parsed.To.Kind);
            Assert.AreEqual(value, parsed.From.Value);
            Assert.AreEqual(value, parsed.To.Value);
        }
    }

    [TestMethod]
    public void Interval_Core_QuotedChar_RoundTrip()
    {
        var interval = NewInterval(ValueInterval.Degenerate(']'));
        string text = interval.ToString("G", CultureInfo.InvariantCulture);

        Assert.AreEqual("[\"]\",\"]\"]", text);
        Assert.AreEqual(']', Parse<char>(text, CultureInfo.InvariantCulture).From.Value);
    }
}
