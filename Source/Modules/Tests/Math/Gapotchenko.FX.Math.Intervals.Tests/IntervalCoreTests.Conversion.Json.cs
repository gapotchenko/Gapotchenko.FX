// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

#if TFF_JSON

using System.Text.Json;

namespace Gapotchenko.FX.Math.Intervals.Tests;

partial class IntervalCoreTests
{
    [TestMethod]
    public void Interval_Core_Serialization_Json_Object()
    {
        var interval = NewInterval(IntervalBoundary.Inclusive(10), IntervalBoundary.Exclusive(20));

        Assert.AreEqual("\"[10,20)\"", JsonSerializer.Serialize<object>(interval));
    }
}

#endif
