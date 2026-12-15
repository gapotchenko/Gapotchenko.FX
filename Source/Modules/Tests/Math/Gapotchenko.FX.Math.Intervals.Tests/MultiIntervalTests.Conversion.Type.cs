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

    [TestMethod]
    public void MultiInterval_TypeConverter_StringConversion_WithoutContext()
    {
        var multiInterval = MultiInterval.Create(
            ValueInterval.Inclusive(0, 2),
            ValueInterval.Inclusive(4, 6));
        const string text = "[0,2] | [4,6]";

        // The type descriptor creates the converter for the requested type.
        var converter = TypeDescriptor.GetConverter(typeof(MultiInterval<int>));
        Assert.AreEqual(multiInterval, converter.ConvertFromInvariantString(text));

        // The runtime type of a multi-interval derives from MultiInterval<T>.
        converter = TypeDescriptor.GetConverter(multiInterval);
        Assert.AreEqual(multiInterval, converter.ConvertFromInvariantString(text));
    }

    [TestMethod]
    public void MultiInterval_TypeConverter_NullConversion()
    {
        var converter = TypeDescriptor.GetConverter(typeof(MultiInterval<int>));

        // The base type converter represents null as an empty string.
        Assert.AreEqual(string.Empty, converter.ConvertToInvariantString(null));
        Assert.IsNull(converter.ConvertFromInvariantString(string.Empty));

        var descriptor = (InstanceDescriptor)converter.ConvertTo(null, typeof(InstanceDescriptor))!;
        Assert.IsNull(descriptor.Invoke());
    }

    [TestMethod]
    public void MultiInterval_TypeConverter_IntervalConversion()
    {
        var converter = TypeDescriptor.GetConverter(typeof(MultiInterval<int>));

        Assert.IsTrue(converter.CanConvertFrom(typeof(Interval<int>)));
        Assert.IsTrue(converter.CanConvertFrom(typeof(ValueInterval<int>)));

        var expected = MultiInterval.Create(ValueInterval.InclusiveExclusive(1, 5));
        Assert.AreEqual(expected, converter.ConvertFrom(Interval.InclusiveExclusive(1, 5)));
        Assert.AreEqual(expected, converter.ConvertFrom(ValueInterval.InclusiveExclusive(1, 5)));

        Assert.AreEqual(MultiInterval.Empty<int>(), converter.ConvertFrom(Interval.Empty<int>()));
        Assert.AreEqual(MultiInterval.Infinite<int>(), converter.ConvertFrom(ValueInterval.Infinite<int>()));
    }

    [TestMethod]
    public void MultiInterval_TypeConverter_IntervalConversion_Comparer()
    {
        var comparer = Comparer<int>.Create((x, y) => y.CompareTo(x));
        var converter = TypeDescriptor.GetConverter(typeof(MultiInterval<int>));

        var multiInterval = (MultiInterval<int>?)converter.ConvertFrom(Interval.Inclusive(5, 1, comparer));
        Assert.IsNotNull(multiInterval);
        Assert.AreSame(comparer, multiInterval.Comparer);
        Assert.AreEqual(MultiInterval.Create(Interval.Inclusive(5, 1, comparer)), multiInterval);
    }

    [TestMethod]
    public void MultiInterval_TypeConverter_IntervalConversion_SpecializationMismatch()
    {
        var converter = TypeDescriptor.GetConverter(typeof(MultiInterval<int>));

        Assert.IsFalse(converter.CanConvertFrom(typeof(Interval<string>)));
        Assert.IsFalse(converter.CanConvertFrom(typeof(ValueInterval<long>)));
        Assert.ThrowsExactly<NotSupportedException>(() => converter.ConvertFrom(Interval.Inclusive("a", "b")));
    }

    [TestMethod]
    public void MultiInterval_TypeConverter_InvalidString()
    {
        // A parsing error is reported as is.
        Assert.ThrowsExactly<FormatException>(() => TypeDescriptor.GetConverter(typeof(MultiInterval<int>)).ConvertFromInvariantString("[1,2] |"));
    }

    [TestMethod]
    public void MultiInterval_TypeConverter_PropertyConverter()
    {
        const string text = "[0,2] | [4,6]";
        var properties = TypeDescriptor.GetProperties(typeof(ConverterHolder));

        // A converter obtained from a property descriptor is created for the property type.
        var converter = properties[nameof(ConverterHolder.MultiInterval)]!.Converter;
        Assert.AreEqual(MultiInterval.Parse<int>(text), converter.ConvertFromInvariantString(text));

        // A property type that does not specify the multi-interval type still provides a converter,
        // but the converter cannot parse a string.
        converter = properties[nameof(ConverterHolder.Object)]!.Converter;
        Assert.IsInstanceOfType<MultiIntervalTypeConverter>(converter);
        Assert.ThrowsExactly<NotSupportedException>(() => converter.ConvertFromInvariantString(text));
    }

    sealed class ConverterHolder
    {
        public MultiInterval<int>? MultiInterval { get; set; }

        [TypeConverter(typeof(MultiIntervalTypeConverter))]
        public object? Object { get; set; }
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
