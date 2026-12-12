// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2025

using Gapotchenko.FX.Math.Intervals.Engines;
using System.Diagnostics;

namespace Gapotchenko.FX.Math.Intervals;

partial record Interval<T>
{
    /// <summary>
    /// Gets or initializes the <see cref="IComparer{T}"/> object that is used to compare the values in the interval.
    /// </summary>
    [AllowNull]
    public IComparer<T> Comparer
    {
        get => m_Comparer;

        [MemberNotNull(nameof(m_Comparer))]
        init => m_Comparer = value ?? Comparer<T>.Default;
    }

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    IComparer<T> m_Comparer;

    /// <inheritdoc/>
    public int CompareTo(T? value) => IntervalEngine.CompareTo(this, value, m_Comparer);

    /// <summary>
    /// Determines whether the left specified <see cref="Interval{T}"/> precedes
    /// the right specified <typeparamref name="T"/> value in the sort order.
    /// </summary>
    /// <param name="left">The left <see cref="Interval{T}"/>.</param>
    /// <param name="right">The right <typeparamref name="T"/> value.</param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="left"/> interval precedes <paramref name="right"/> value in the sort order;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public static bool operator <(Interval<T>? left, T? right) => ComparisonExists(left) && left.CompareTo(right) < 0;

    /// <summary>
    /// Determines whether the left specified <typeparamref name="T"/> value precedes
    /// the right specified <see cref="Interval{T}"/> in the sort order.
    /// </summary>
    /// <param name="left">The left <typeparamref name="T"/> value.</param>
    /// <param name="right">The right <see cref="Interval{T}"/>.</param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="left"/> value precedes <paramref name="right"/> interval in the sort order;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public static bool operator <(T? left, Interval<T>? right) => ComparisonExists(right) && right.CompareTo(left) > 0;

    /// <summary>
    /// Determines whether the left specified <see cref="Interval{T}"/> follows
    /// the right specified <typeparamref name="T"/> value in the sort order.
    /// </summary>
    /// <param name="left">The left <see cref="Interval{T}"/>.</param>
    /// <param name="right">The right <typeparamref name="T"/> value.</param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="left"/> interval follows <paramref name="right"/> value in the sort order;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public static bool operator >(Interval<T>? left, T? right) => ComparisonExists(left) && left.CompareTo(right) > 0;

    /// <summary>
    /// Determines whether the left specified <typeparamref name="T"/> value follows
    /// the right specified <see cref="Interval{T}"/> in the sort order.
    /// </summary>
    /// <param name="left">The left <typeparamref name="T"/> value.</param>
    /// <param name="right">The right <see cref="Interval{T}"/>.</param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="left"/> value follows <paramref name="right"/> interval in the sort order;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public static bool operator >(T? left, Interval<T>? right) => ComparisonExists(right) && right.CompareTo(left) < 0;

    /// <summary>
    /// Determines whether the left specified <see cref="Interval{T}"/> precedes
    /// or occurs in the same position in the sort order as
    /// the right specified <typeparamref name="T"/> value.
    /// </summary>
    /// <param name="left">The left <see cref="Interval{T}"/>.</param>
    /// <param name="right">The right <typeparamref name="T"/> value.</param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="left"/> interval precedes or occurs in the same position in the sort order as <paramref name="right"/> value;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public static bool operator <=(Interval<T>? left, T? right) => ComparisonExists(left) && left.CompareTo(right) <= 0;

    /// <summary>
    /// Determines whether the left specified <typeparamref name="T"/> value precedes
    /// or occurs in the same position in the sort order as
    /// the right specified <see cref="Interval{T}"/>.
    /// </summary>
    /// <param name="left">The left <typeparamref name="T"/> value.</param>
    /// <param name="right">The right <see cref="Interval{T}"/>.</param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="left"/> value precedes or occurs in the same position in the sort order as <paramref name="right"/> interval;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public static bool operator <=(T? left, Interval<T>? right) => ComparisonExists(right) && right.CompareTo(left) >= 0;

    /// <summary>
    /// Determines whether the left specified <see cref="Interval{T}"/> follows
    /// or occurs in the same position in the sort order as
    /// the right specified <typeparamref name="T"/> value.
    /// </summary>
    /// <param name="left">The left <see cref="Interval{T}"/>.</param>
    /// <param name="right">The right <typeparamref name="T"/> value.</param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="left"/> interval follows or occurs in the same position in the sort order as <paramref name="right"/> value;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public static bool operator >=(Interval<T>? left, T? right) => ComparisonExists(left) && left.CompareTo(right) >= 0;

    /// <summary>
    /// Determines whether the left specified <typeparamref name="T"/> value follows
    /// or occurs in the same position in the sort order as
    /// the right specified <see cref="Interval{T}"/>.
    /// </summary>
    /// <param name="left">The left <typeparamref name="T"/> value.</param>
    /// <param name="right">The right <see cref="Interval{T}"/>.</param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="left"/> value follows or occurs in the same position in the sort order as <paramref name="right"/> interval;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public static bool operator >=(T? left, Interval<T>? right) => ComparisonExists(right) && right.CompareTo(left) <= 0;

    static bool ComparisonExists([NotNullWhen(true)] Interval<T>? interval) => interval?.IsEmpty == false;
}
