// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals;

/// <inheritdoc/>
/// <typeparam name="T">The type of values in the represented set.</typeparam>
public interface IIntervalSetView<T> : IIntervalSetView
{
    /// <summary>
    /// Gets the <see cref="IComparer{T}"/> object used to order values and determine membership in the represented set.
    /// </summary>
    IComparer<T> Comparer { get; }

    /// <inheritdoc cref="IIntervalSetView.Components"/>
    new IEnumerable<IInterval<T>> Components { get; }

    /// <summary>
    /// Determines whether the specified value belongs to the represented set.
    /// </summary>
    /// <param name="value">The value to test for membership.</param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="value"/> belongs to the
    /// represented set; otherwise, <see langword="false"/>.
    /// </returns>
    /// <remarks>
    /// Membership, including the treatment of <see langword="null"/>, is
    /// determined according to the comparer used by the set.
    /// </remarks>
    bool Contains(T value);

#if TFF_DEFAULT_INTERFACE
    bool IIntervalSetView.Contains(object? value) =>
        IntervalEngine.ContainsUntyped<IIntervalSetView<T>, T>(this, value);
#endif
}
