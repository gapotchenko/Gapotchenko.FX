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
}
