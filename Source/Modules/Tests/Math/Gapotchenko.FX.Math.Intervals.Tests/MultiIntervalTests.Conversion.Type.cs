// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using System.ComponentModel.Design.Serialization;
using System.Globalization;

namespace Gapotchenko.FX.Math.Intervals.Tests;

partial class MultiIntervalTests
{
    [TestMethod]
    public void MultiInterval_TypeConverter_StringConversion()
    {
        var multiInterval = MultiInterval.Create(
            ValueInterval.Inclusive(0, 2),
            ValueInterval.Inclusive(4, 6));
        var converter = TypeDescriptor.GetConverter(multiInterval);

        Assert.IsInstanceOfType<MultiIntervalTypeConverter>(converter);
        Assert.IsTrue(converter.CanConvertFrom(typeof(string)));

        const string text = "[0,2] | [4,6]";
        Assert.AreEqual(text, converter.ConvertToInvariantString(multiInterval));

        var convertedMultiInterval = (MultiInterval<int>?)converter.ConvertFrom(
            new TypeDescriptorContext(typeof(MultiIntervalHolder), nameof(MultiIntervalHolder.Value)),
            CultureInfo.InvariantCulture,
            text);
        Assert.IsNotNull(convertedMultiInterval);

        Assert.IsTrue(convertedMultiInterval.SetEquals(multiInterval));
    }

    [TestMethod]
    public void MultiInterval_TypeConverter_InstanceDescriptorConversion()
    {
        var multiInterval = MultiInterval.Create(
            ValueInterval.Inclusive(0, 2),
            ValueInterval.Inclusive(4, 6));
        var converter = TypeDescriptor.GetConverter(multiInterval);

        var descriptor = (InstanceDescriptor)converter.ConvertTo(
            null,
            CultureInfo.InvariantCulture,
            multiInterval,
            typeof(InstanceDescriptor))!;

        var convertedMultiInterval = (MultiInterval<int>?)descriptor.Invoke();
        Assert.IsNotNull(convertedMultiInterval);

        Assert.IsTrue(convertedMultiInterval.SetEquals(multiInterval));
    }

    sealed class MultiIntervalHolder
    {
        public MultiInterval<int>? Value { get; set; }
    }

    sealed class TypeDescriptorContext(Type componentType, string propertyName) : ITypeDescriptorContext
    {
        public IContainer? Container => null;

        public object? Instance => null;

        public PropertyDescriptor PropertyDescriptor { get; } = TypeDescriptor.GetProperties(componentType)[propertyName]!;

        public object? GetService(Type serviceType) => null;

        public void OnComponentChanged()
        {
        }

        public bool OnComponentChanging() => true;
    }
}
