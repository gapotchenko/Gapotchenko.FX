// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

namespace Gapotchenko.FX.Math.Intervals;

/// <inheritdoc cref="IIntervalSet{T}"/>
/// <typeparam name="TValue">The type of values in the represented set.</typeparam>
/// <typeparam name="TInterval">The type of continuous interval components forming the represented set.</typeparam>
[EditorBrowsable(EditorBrowsableState.Advanced)]
public interface IIntervalSet<TValue, out TInterval> : IIntervalSet<TValue>
    where TInterval : IInterval<TValue>
{
    /// <inheritdoc cref="IIntervalSet.Components"/>
    new IEnumerable<TInterval> Components { get; }
}
