// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Math.Intervals.Engines;
using System.Diagnostics;

namespace Gapotchenko.FX.Math.Intervals;

/// <summary>
/// Represents an immutable multi-interval.
/// </summary>
/// <typeparam name="T">The type of values in the multi-interval.</typeparam>
[ImmutableObject(true)]
[DebuggerDisplay("{ToString(),nq}")]
public abstract class MultiInterval<T> : IMultiInterval<T>
{
    private protected MultiInterval()
    {
    }

    /// <inheritdoc/>
    public abstract IComparer<T> Comparer { get; }

    /// <inheritdoc cref="IIntervalSet{T}.Components"/>
    public abstract IEnumerable<IInterval<T>> Components { get; }

    IEnumerable<IInterval> IIntervalSet.Components => Components;

    /// <summary>
    /// Gets a value indicating whether the multi-interval is empty.
    /// </summary>
    public abstract bool IsEmpty { get; }

    /// <inheritdoc/>
    public abstract bool IsInfinite { get; }

    /// <inheritdoc/>
    public abstract bool IsDegenerate { get; }

    /// <inheritdoc/>
    public abstract bool Contains(T value);

#if !TFF_DEFAULT_INTERFACE
    bool IIntervalSet.Contains(object? value) => IntervalEngine.ContainsUntyped<MultiInterval<T>, T>(this, value);
#endif

    /// <inheritdoc/>
    public MultiInterval<T> Union(IIntervalSet<T> other) => Union<IIntervalSet<T>>(other);

    /// <inheritdoc cref="Union(IIntervalSet{T})"/>
    /// <typeparam name="TIntervalSet">The type of the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public MultiInterval<T> Union<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T> =>
        UnionCore(other ?? throw new ArgumentNullException(nameof(other)));

    private protected abstract MultiInterval<T> UnionCore<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T>;

    /// <inheritdoc/>
    public MultiInterval<T> Intersect(IIntervalSet<T> other) => Intersect<IIntervalSet<T>>(other);

    /// <inheritdoc cref="Intersect(IIntervalSet{T})"/>
    /// <typeparam name="TIntervalSet">The type of the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public MultiInterval<T> Intersect<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T> =>
        IntersectCore(other ?? throw new ArgumentNullException(nameof(other)));

    private protected abstract MultiInterval<T> IntersectCore<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T>;

    /// <inheritdoc/>
    public MultiInterval<T> Except(IIntervalSet<T> other) => Except<IIntervalSet<T>>(other);

    /// <inheritdoc cref="Except(IIntervalSet{T})"/>
    /// <typeparam name="TIntervalSet">The type of the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public MultiInterval<T> Except<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T> =>
        ExceptCore(other ?? throw new ArgumentNullException(nameof(other)));

    private protected abstract MultiInterval<T> ExceptCore<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T>;

    /// <inheritdoc/>
    public MultiInterval<T> SymmetricExcept(IIntervalSet<T> other) => SymmetricExcept<IIntervalSet<T>>(other);

    /// <inheritdoc cref="SymmetricExcept(IIntervalSet{T})"/>
    /// <typeparam name="TIntervalSet">The type of the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public MultiInterval<T> SymmetricExcept<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T> =>
        SymmetricExceptCore(other ?? throw new ArgumentNullException(nameof(other)));

    private protected abstract MultiInterval<T> SymmetricExceptCore<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T>;

    /// <inheritdoc/>
    public abstract MultiInterval<T> Complement();

    IMultiInterval<T> IMultiInterval<T>.Union(IIntervalSet<T> other) => Union(other);
    IMultiInterval<T> IMultiInterval<T>.Intersect(IIntervalSet<T> other) => Intersect(other);
    IMultiInterval<T> IMultiInterval<T>.Except(IIntervalSet<T> other) => Except(other);
    IMultiInterval<T> IMultiInterval<T>.SymmetricExcept(IIntervalSet<T> other) => SymmetricExcept(other);
    IMultiInterval<T> IMultiInterval<T>.Complement() => Complement();

    /// <inheritdoc/>
    public bool IsSubsetOf(IIntervalSet<T> other) => IsSubsetOf<IIntervalSet<T>>(other);

    /// <inheritdoc cref="IsSubsetOf(IIntervalSet{T})"/>
    /// <typeparam name="TIntervalSet">The type of the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsSubsetOf<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T> =>
        IsSubsetOfCore(other ?? throw new ArgumentNullException(nameof(other)));

    private protected abstract bool IsSubsetOfCore<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T>;

    /// <inheritdoc/>
    public bool IsProperSubsetOf(IIntervalSet<T> other) => IsProperSubsetOf<IIntervalSet<T>>(other);

    /// <inheritdoc cref="IsProperSubsetOf(IIntervalSet{T})"/>
    /// <typeparam name="TIntervalSet">The type of the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsProperSubsetOf<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T> =>
        IsProperSubsetOfCore(other ?? throw new ArgumentNullException(nameof(other)));

    private protected abstract bool IsProperSubsetOfCore<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T>;

    /// <inheritdoc/>
    public bool IsSupersetOf(IIntervalSet<T> other) => IsSupersetOf<IIntervalSet<T>>(other);

    /// <inheritdoc cref="IsSupersetOf(IIntervalSet{T})"/>
    /// <typeparam name="TIntervalSet">The type of the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsSupersetOf<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T> =>
        IsSupersetOfCore(other ?? throw new ArgumentNullException(nameof(other)));

    private protected abstract bool IsSupersetOfCore<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T>;

    /// <inheritdoc/>
    public bool IsProperSupersetOf(IIntervalSet<T> other) => IsProperSupersetOf<IIntervalSet<T>>(other);

    /// <inheritdoc cref="IsProperSupersetOf(IIntervalSet{T})"/>
    /// <typeparam name="TIntervalSet">The type of the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsProperSupersetOf<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T> =>
        IsProperSupersetOfCore(other ?? throw new ArgumentNullException(nameof(other)));

    private protected abstract bool IsProperSupersetOfCore<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T>;

    /// <inheritdoc/>
    public bool Overlaps(IIntervalSet<T> other) => Overlaps<IIntervalSet<T>>(other);

    /// <inheritdoc cref="Overlaps(IIntervalSet{T})"/>
    /// <typeparam name="TIntervalSet">The type of the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool Overlaps<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T> =>
        OverlapsCore(other ?? throw new ArgumentNullException(nameof(other)));

    private protected abstract bool OverlapsCore<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T>;

    /// <inheritdoc/>
    public bool SetEquals(IIntervalSet<T> other) => SetEquals<IIntervalSet<T>>(other);

    /// <inheritdoc cref="SetEquals(IIntervalSet{T})"/>
    /// <typeparam name="TIntervalSet">The type of the specified interval set.</typeparam>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool SetEquals<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T> =>
        SetEqualsCore(other ?? throw new ArgumentNullException(nameof(other)));

    private protected abstract bool SetEqualsCore<TIntervalSet>(in TIntervalSet other)
        where TIntervalSet : IIntervalSet<T>;
}
