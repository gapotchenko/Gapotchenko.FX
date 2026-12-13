// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2025

using Gapotchenko.FX.Math.Intervals.Engines;
using System.Runtime.CompilerServices;

namespace Gapotchenko.FX.Math.Intervals;

partial struct ValueInterval<T>
{
    /// <summary>
    /// Initializes a new <see cref="ValueInterval{T}"/> instance with the specified inclusive left and exclusive right bounds:
    /// <c>[from,to)</c>.
    /// </summary>
    /// <param name="from">
    /// The left bound of the interval.
    /// Represents a value the interval starts with.
    /// The corresponding limit point is included in the interval.
    /// </param>
    /// <param name="to">
    /// The right bound of the interval.
    /// Represents a value the interval ends with.
    /// The corresponding limit point is not included in the interval.
    /// </param>
    public ValueInterval(T from, T to) :
        this(IntervalBoundary.Inclusive(from), IntervalBoundary.Exclusive(to))
    {
    }

    /// <summary>
    /// Initializes a new <see cref="ValueInterval{T}"/> instance with the specified boundaries.
    /// </summary>
    /// <param name="from">
    /// The left boundary of the interval.
    /// Represents a boundary the interval starts with.
    /// </param>
    /// <param name="to">
    /// The right boundary of the interval.
    /// Represents a boundary the interval ends with.
    /// </param>
    /// <exception cref="ArgumentException">If one interval boundary is empty, another should be empty too.</exception>
    public ValueInterval(IntervalBoundary<T> from, IntervalBoundary<T> to)
    {
        IntervalEngine.ValidateBoundaryArguments(from, to);

        From = from;
        To = to;
    }

    [return: NotNullIfNotNull(nameof(model))]
    internal static ValueInterval<T>? Create(in IntervalModel<T>? model) => model is null ? null : new(model.Value);

    internal ValueInterval(in IntervalModel<T> model)
    {
        From = model.From;
        To = model.To;
    }

#if TFF_STATIC_INTERFACE

    static ValueInterval<T> IEmptiable<ValueInterval<T>>.Empty => Empty;

    static ValueInterval<T> IConstructibleInterval<T, ValueInterval<T>>.Infinite => Infinite;

    static ValueInterval<T> IConstructibleInterval<T, ValueInterval<T>>.Create(IntervalBoundary<T> from, IntervalBoundary<T> to, IComparer<T>? comparer)
    {
        ValidateComparer(comparer);

        return new(from, to);
    }

    static void ValidateComparer(
        IComparer<T>? comparer,
        [CallerArgumentExpression(nameof(comparer))] string? paramName = null)
    {
        if (FX.Empty.Nullify(comparer) is not null)
        {
            throw new ArgumentException(
                string.Format(
                    "The specified comparer is not compatible with the comparer used by {0}.",
                    typeof(ValueInterval<T>)),
                paramName);
        }
    }

#endif
}
