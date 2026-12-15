// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using System.ComponentModel.Design.Serialization;

namespace Gapotchenko.FX.Math.Intervals.Tests;

[TestClass]
public sealed class IntervalConversionTests
{
    [TestMethod]
    public void Interval_TypeConverter_StringConversion_WithoutContext()
    {
        // The type descriptor creates the converter for the requested type.
        var intervalConverter = TypeDescriptor.GetConverter(typeof(Interval<int>));
        Assert.AreEqual(Interval.InclusiveExclusive(1, 5), intervalConverter.ConvertFromInvariantString("[1,5)"));

        var valueIntervalConverter = TypeDescriptor.GetConverter(typeof(ValueInterval<int>));
        Assert.AreEqual(ValueInterval.InclusiveExclusive(1, 5), valueIntervalConverter.ConvertFromInvariantString("[1,5)"));
    }

    [TestMethod]
    public void Interval_TypeConverter_InstanceDescriptorConversion_WithoutContext()
    {
        var interval = Interval.ExclusiveInclusive(1, 5);
        var converter = TypeDescriptor.GetConverter(typeof(Interval<int>));

        var descriptor = (InstanceDescriptor)converter.ConvertTo(interval, typeof(InstanceDescriptor))!;
        Assert.AreEqual(interval, descriptor.Invoke());
    }

    [TestMethod]
    public void Interval_TypeConverter_NullConversion()
    {
        var converter = TypeDescriptor.GetConverter(typeof(Interval<int>));

        // The base type converter represents null as an empty string.
        Assert.AreEqual(string.Empty, converter.ConvertToInvariantString(null));
        Assert.IsNull(converter.ConvertFromInvariantString(string.Empty));

        Assert.IsTrue(converter.CanConvertTo(typeof(InstanceDescriptor)));
        var descriptor = (InstanceDescriptor)converter.ConvertTo(null, typeof(InstanceDescriptor))!;
        Assert.IsNull(descriptor.Invoke());
    }

    [TestMethod]
    public void Interval_TypeConverter_NullConversion_ValueInterval()
    {
        // A value interval cannot be null.
        var converter = TypeDescriptor.GetConverter(typeof(ValueInterval<int>));

        Assert.ThrowsExactly<NotSupportedException>(() => converter.ConvertTo(null, typeof(InstanceDescriptor)));

        // An empty string is not a valid value interval.
        Assert.ThrowsExactly<FormatException>(() => converter.ConvertFromInvariantString(string.Empty));
    }

    [TestMethod]
    public void Interval_TypeConverter_InvalidString()
    {
        // A parsing error is reported as is.
        Assert.ThrowsExactly<FormatException>(() => TypeDescriptor.GetConverter(typeof(Interval<int>)).ConvertFromInvariantString("[1,"));
        Assert.ThrowsExactly<FormatException>(() => TypeDescriptor.GetConverter(typeof(ValueInterval<int>)).ConvertFromInvariantString("[1,"));
    }

    [TestMethod]
    public void Interval_TypeConverter_PropertyConverter()
    {
        var properties = TypeDescriptor.GetProperties(typeof(ConverterHolder));

        // A converter obtained from a property descriptor is created for the property type.
        var converter = properties[nameof(ConverterHolder.Interval)]!.Converter;
        Assert.AreEqual(Interval.Inclusive(1, 5), converter.ConvertFromInvariantString("[1,5]"));

        converter = properties[nameof(ConverterHolder.ValueInterval)]!.Converter;
        Assert.AreEqual(ValueInterval.Inclusive(1, 5), converter.ConvertFromInvariantString("[1,5]"));

        converter = properties[nameof(ConverterHolder.AttributedInterval)]!.Converter;
        Assert.IsInstanceOfType<IntervalTypeConverter>(converter);
        Assert.AreEqual(Interval.Inclusive(1, 5), converter.ConvertFromInvariantString("[1,5]"));

        // A property type that does not specify the interval type still provides a converter,
        // but the converter cannot parse a string.
        converter = properties[nameof(ConverterHolder.Object)]!.Converter;
        Assert.IsInstanceOfType<IntervalTypeConverter>(converter);
        Assert.ThrowsExactly<NotSupportedException>(() => converter.ConvertFromInvariantString("[1,5]"));
    }

    sealed class ConverterHolder
    {
        public Interval<int>? Interval { get; set; }

        public ValueInterval<int> ValueInterval { get; set; }

        [TypeConverter(typeof(IntervalTypeConverter))]
        public Interval<int>? AttributedInterval { get; set; }

        [TypeConverter(typeof(IntervalTypeConverter))]
        public object? Object { get; set; }
    }

    [TestMethod]
    public void Interval_TypeConverter_CrossRepresentationConversion_SpecializationMismatch_WithoutContext()
    {
        // Without a context, the specialization comes from the type the converter was created for.
        var converter = TypeDescriptor.GetConverter(typeof(Interval<int>));

        Assert.IsTrue(converter.CanConvertFrom(typeof(ValueInterval<int>)));
        Assert.IsFalse(converter.CanConvertFrom(typeof(ValueInterval<string>)));
    }

    [TestMethod]
    public void Interval_TypeConverter_CrossRepresentationConversion()
    {
        var interval = Interval.Inclusive(1, 2);
        var valueInterval = ValueInterval.Inclusive(1, 2);

        var intervalConverter = TypeDescriptor.GetConverter(interval);
        AssertCrossRepresentationConversion(intervalConverter, valueInterval, interval);
        Assert.IsFalse(intervalConverter.CanConvertFrom(typeof(Interval<int>)));
        Assert.IsFalse(intervalConverter.CanConvertTo(typeof(Interval<int>)));

        var valueIntervalConverter = TypeDescriptor.GetConverter(valueInterval);
        AssertCrossRepresentationConversion(valueIntervalConverter, interval, valueInterval);
        Assert.IsFalse(valueIntervalConverter.CanConvertFrom(typeof(ValueInterval<int>)));
        Assert.IsFalse(valueIntervalConverter.CanConvertTo(typeof(ValueInterval<int>)));
    }

    [TestMethod]
    public void Interval_TypeConverter_CrossRepresentationConversion_IncompatibleComparer()
    {
        var comparer = Comparer<int>.Create((x, y) => y.CompareTo(x));
        var interval = Interval.Inclusive(2, 1, comparer);
        var valueIntervalConverter = TypeDescriptor.GetConverter(ValueInterval.Empty<int>());
        var intervalConverter = TypeDescriptor.GetConverter(interval);

        Assert.ThrowsExactly<ArgumentException>(() => valueIntervalConverter.ConvertFrom(interval));
        Assert.ThrowsExactly<ArgumentException>(() => intervalConverter.ConvertTo(interval, typeof(ValueInterval<int>)));
        Assert.ThrowsExactly<ArgumentException>(() =>
        {
            ValueInterval<int> _ = interval;
        });
    }

    [TestMethod]
    public void Interval_TypeConverter_CrossRepresentationConversion_SpecializationMismatch()
    {
        var interval = Interval.Inclusive(1, 2);
        var converter = TypeDescriptor.GetConverter(interval);
        var context = new TypeDescriptorContext(typeof(IntervalHolder), nameof(IntervalHolder.Value));

        Assert.IsFalse(converter.CanConvertTo(context, typeof(ValueInterval<string>)));
        Assert.ThrowsExactly<NotSupportedException>(() =>
            converter.ConvertTo(context, null, interval, typeof(ValueInterval<string>)));
    }

    static void AssertCrossRepresentationConversion(TypeConverter converter, object source, IInterval expected)
    {
        Assert.IsTrue(converter.CanConvertFrom(source.GetType()));

        var convertedValue = converter.ConvertFrom(source);
        Assert.IsNotNull(convertedValue);
        var convertedInterval = (IInterval)convertedValue;
        Assert.IsTrue(convertedInterval.IntervalEquals(expected));

        Assert.IsTrue(converter.CanConvertTo(source.GetType()));

        convertedValue = converter.ConvertTo(expected, source.GetType());
        Assert.IsNotNull(convertedValue);
        convertedInterval = (IInterval)convertedValue;
        Assert.IsTrue(convertedInterval.IntervalEquals((IInterval)source));
    }

    sealed class IntervalHolder
    {
        public Interval<int>? Value { get; set; }
    }

    sealed class TypeDescriptorContext : ITypeDescriptorContext
    {
        public TypeDescriptorContext(Type componentType, string propertyName)
        {
            var propertyDescriptor = TypeDescriptor.GetProperties(componentType)[propertyName];
            Assert.IsNotNull(propertyDescriptor);
            PropertyDescriptor = propertyDescriptor;
        }

        public IContainer? Container => null;

        public object? Instance => null;

        public PropertyDescriptor PropertyDescriptor { get; }

        public object? GetService(Type serviceType) => null;

        public void OnComponentChanged()
        {
        }

        public bool OnComponentChanging() => true;
    }
}
