// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

#if TFF_JSON

using System.Text.Json;

namespace Gapotchenko.FX.Math.Intervals.Tests;

partial class MultiIntervalTests
{
    [TestMethod]
    public void MultiInterval_Serialization_Json()
    {
        var multiInterval = MultiInterval.Create(
            ValueInterval.Inclusive(0, 2),
            ValueInterval.Inclusive(4, 6));

        string json = JsonSerializer.Serialize(multiInterval);
        Assert.AreEqual("\"[0,2] | [4,6]\"", json);
        Assert.AreEqual(multiInterval, JsonSerializer.Deserialize<MultiInterval<int>>(json));
    }

    [TestMethod]
    [DataRow("[0,2] | [4,6]")]
    [DataRow("[1,1] | [5,5] | [9,9] | [13,13] | [17,17]")]
    [DataRow("(-inf,1) | (1,5) | (5,9) | (9,inf)")]
    public void MultiInterval_Serialization_Json_Object(string text)
    {
        // The runtime type of a multi-interval is an internal representation,
        // which must be serialized the same way as MultiInterval<T>.
        var multiInterval = MultiInterval.Parse<int>(text);

        Assert.AreEqual($"\"{text}\"", JsonSerializer.Serialize<object>(multiInterval));
        Assert.AreEqual($"\"{text}\"", JsonSerializer.Serialize(multiInterval, multiInterval.GetType()));
    }

    [TestMethod]
    public void MultiInterval_Serialization_Json_RepresentationType()
    {
        var multiInterval = MultiInterval.Create(ValueInterval.Inclusive(0, 2));

        Assert.ThrowsExactly<NotSupportedException>(
            () => JsonSerializer.Deserialize("\"[0,2]\"", multiInterval.GetType()));
    }
}

#endif
