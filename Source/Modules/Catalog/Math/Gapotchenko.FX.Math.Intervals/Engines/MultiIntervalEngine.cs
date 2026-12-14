// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Math.Intervals.Properties;
using System.Runtime.CompilerServices;
using System.Text;

namespace Gapotchenko.FX.Math.Intervals.Engines;

static partial class MultiIntervalEngine
{
    public delegate TComponent ComponentConstructor<TValue, out TComponent>(
        IntervalBoundary<TValue> from,
        IntervalBoundary<TValue> to,
        IComparer<TValue>? comparer)
        where TComponent : IInterval<TValue>;

    public interface IBackend<TValue, TComponent>
        where TComponent : IInterval<TValue>
    {
        TComponent ConstructComponent(IntervalBoundary<TValue> from, IntervalBoundary<TValue> to, IComparer<TValue>? comparer);

        MultiInterval<TValue> Empty(IComparer<TValue>? comparer);

        MultiInterval<TValue> Infinite(IComparer<TValue>? comparer);

        MultiInterval<TValue> CreateRepresentation(IReadOnlyList<TComponent> components, IComparer<TValue>? comparer);
    }

    #region Normalization

    public static IReadOnlyList<TComponent> Normalize<TValue, TComponent>(
        IEnumerable<TComponent> components,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
    {
        var source = new List<TComponent>();
        foreach (var component in components)
        {
            if (!IntervalEngine.IsEmpty(component, comparer))
                source.Add(component);
        }

        if (source.Count == 0)
            return [];

        source.Sort(
            (x, y) =>
            {
                int c = IntervalBoundaryEngine.CompareFromBoundaries(x.From, y.From, comparer);
                return c != 0 ? c : IntervalBoundaryEngine.CompareToBoundaries(x.To, y.To, comparer);
            });

        var result = new List<TComponent>();
        var current = source[0];
        for (int i = 1, n = source.Count; i < n; ++i)
        {
            var next = source[i];
            if (CanCoalesce(current, next, comparer))
            {
                var to = IntervalBoundaryEngine.MaxToBoundary(current.To, next.To, comparer);
                current = backend.ConstructComponent(current.From, to, comparer);
            }
            else
            {
                result.Add(current);
                current = next;
            }
        }
        result.Add(current);

        return result;
    }

    public static IReadOnlyList<TComponent> NormalizeValues<TValue, TComponent>(
        IEnumerable<TValue> values,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
    {
        var source = values.ToList();
        if (source.Count == 0)
            return [];

        source.Sort(comparer);

        var result = new List<TComponent>();
        var from = source[0];
        var to = from;

        for (int i = 1, n = source.Count; i < n; ++i)
        {
            var value = source[i];
            if (comparer.Compare(to, value) == 0)
                continue;

            if (IntervalEngine.AreAdjacent(to, value, comparer))
            {
                to = value;
                continue;
            }

            AddComponent(from, to);
            from = to = value;
        }

        AddComponent(from, to);
        return result;

        void AddComponent(TValue from, TValue to)
        {
            result.Add(
                backend.ConstructComponent(
                    IntervalBoundary.Inclusive(from),
                    IntervalBoundary.Inclusive(to),
                    comparer));
        }
    }

    public static (int DegenerateCount, int RangeCount) GetComplementMetrics<TValue, TComponent>(
        IReadOnlyList<TComponent> components,
        IComparer<TValue> comparer)
        where TComponent : IInterval<TValue>
    {
        int degenerateCount = 0;
        int rangeCount = 0;
        foreach (var component in EnumerateComplementModels(components, comparer))
        {
            if (IntervalEngine.IsDegenerate(component, comparer))
                ++degenerateCount;
            else
                ++rangeCount;
        }

        return (degenerateCount, rangeCount);
    }

    public static IEnumerable<TComponent> EnumerateComplement<TValue, TSource, TComponent>(
        IEnumerable<TSource> components,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TSource : IIntervalModel<TValue>
        where TComponent : IInterval<TValue>
    {
        foreach (var component in EnumerateComplementModels(components, comparer))
            yield return backend.ConstructComponent(component.From, component.To, comparer);
    }

    public static IEnumerable<IntervalModel<TValue>> EnumerateComplementModels<TValue, TSource>(
        IEnumerable<TSource> components,
        IComparer<TValue> comparer)
        where TSource : IIntervalModel<TValue>
    {
        var from = IntervalBoundary<TValue>.NegativeInfinity;
        foreach (var component in components)
        {
            if (component.From.Kind is not IntervalBoundaryKind.NegativeInfinity)
            {
                var result = new IntervalModel<TValue>(from, ComplementBoundary(component.From));
                if (!IntervalEngine.IsEmpty(result, comparer))
                    yield return result;
            }

            if (component.To.Kind is IntervalBoundaryKind.PositiveInfinity)
                yield break;

            from = ComplementBoundary(component.To);
        }

        var last = new IntervalModel<TValue>(from, IntervalBoundary<TValue>.PositiveInfinity);
        if (!IntervalEngine.IsEmpty(last, comparer))
            yield return last;
    }

    public static bool CanCoalesce<TValue, TComponent>(
        in TComponent left,
        in TComponent right,
        IComparer<TValue> comparer)
        where TComponent : IIntervalModel<TValue>
    {
        if (left.To.Kind is IntervalBoundaryKind.PositiveInfinity)
            return true;

        int c = IntervalBoundaryEngine.CompareBoundaryLimits(left.To, right.From, comparer);
        if (c > 0)
            return true;
        if (c == 0)
        {
            return
                left.To.Kind is IntervalBoundaryKind.Inclusive ||
                right.From.Kind is IntervalBoundaryKind.Inclusive;
        }

        return
            left.To.Kind is IntervalBoundaryKind.Inclusive &&
            right.From.Kind is IntervalBoundaryKind.Inclusive &&
            IntervalEngine.AreAdjacent(left.To.Value, right.From.Value, comparer);
    }

    public static void Subtract<TValue, TInterval, TSubtractor>(
        in TInterval interval,
        in TSubtractor subtractor,
        List<IntervalModel<TValue>> result,
        IComparer<TValue> comparer)
        where TInterval : IIntervalModel<TValue>
        where TSubtractor : IIntervalModel<TValue>
    {
        if (!IntervalEngine.IntervalsOverlap(interval, subtractor, comparer))
        {
            result.Add(new(interval.From, interval.To));
            return;
        }

        var from = IntervalBoundaryEngine.MaxFromBoundary(interval.From, subtractor.From, comparer);
        var to = IntervalBoundaryEngine.MinToBoundary(interval.To, subtractor.To, comparer);

        if (from.Kind is not IntervalBoundaryKind.NegativeInfinity)
        {
            var left = new IntervalModel<TValue>(interval.From, ComplementBoundary(from));
            if (!IntervalEngine.IsEmpty(left, comparer))
                result.Add(left);
        }
        if (to.Kind is not IntervalBoundaryKind.PositiveInfinity)
        {
            var right = new IntervalModel<TValue>(ComplementBoundary(to), interval.To);
            if (!IntervalEngine.IsEmpty(right, comparer))
                result.Add(right);
        }
    }

    #endregion

    static bool IsSameInstance<TValue, TIntervalSet>(MultiInterval<TValue> interval, in TIntervalSet other)
        where TIntervalSet : IIntervalSet<TValue>
    {
        return
            !typeof(TIntervalSet).IsValueType &&
            ReferenceEquals(other, interval);
    }

    #region Algebra

    public static bool Contains<TValue, TComponent>(
        IReadOnlyList<TComponent> ranges,
        TValue value,
        IComparer<TValue> comparer)
        where TComponent : IIntervalModel<TValue>
    {
        int lo = 0;
        int hi = ranges.Count - 1;

        while (lo <= hi)
        {
            int i = lo + ((hi - lo) >> 1);
            int c = IntervalEngine.CompareTo(ranges[i], value, comparer);
            if (c < 0)
                lo = i + 1;
            else if (c > 0)
                hi = i - 1;
            else
                return true;
        }

        return false;
    }

    public static bool Contains<TValue>(
        IReadOnlyList<TValue> values,
        TValue value,
        IComparer<TValue> comparer)
    {
        int lo = 0;
        int hi = values.Count - 1;

        while (lo <= hi)
        {
            int i = lo + ((hi - lo) >> 1);
            int c = comparer.Compare(values[i], value);
            if (c < 0)
                lo = i + 1;
            else if (c > 0)
                hi = i - 1;
            else
                return true;
        }

        return false;
    }

    public static MultiInterval<TValue> Union<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> intervalComparer,
        IBackend<TValue, TComponent> backend,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(interval, other))
            return interval;

        IntervalEngine.ValidateComparerCompatibility(other, intervalComparer, otherParamName);

        if (other.IsEmpty)
            return interval;

        var components = intervalComponents.Concat(
            ValidateComponents(otherComponents, intervalComparer, otherParamName)
            .Select(interval => backend.ConstructComponent(interval.From, interval.To, intervalComparer)));

        return backend.CreateRepresentation(Normalize(components, intervalComparer, backend), intervalComparer);
    }

    public static MultiInterval<TValue> Intersect<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> intervalComparer,
        IBackend<TValue, TComponent> backend,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(interval, other))
            return interval;

        IntervalEngine.ValidateComparerCompatibility(other, intervalComparer, otherParamName);

        if (interval.IsEmpty)
            return interval;
        if (other.IsEmpty)
            return other is MultiInterval<TValue> multiInterval ? multiInterval : backend.Empty(intervalComparer);

        var result = new List<TComponent>();

        using var x = intervalComponents.GetEnumerator();
        using var y = ValidateComponents(otherComponents, intervalComparer, otherParamName).GetEnumerator();

        bool hasX = x.MoveNext();
        bool hasY = y.MoveNext();
        while (hasX && hasY)
        {
            var a = x.Current;
            var b = y.Current;
            if (IntervalEngine.IntervalsOverlap(a, b, intervalComparer))
            {
                result.Add(
                    backend.ConstructComponent(
                        IntervalBoundaryEngine.MaxFromBoundary(a.From, b.From, intervalComparer),
                        IntervalBoundaryEngine.MinToBoundary(a.To, b.To, intervalComparer),
                        intervalComparer));
            }

            int c = IntervalBoundaryEngine.CompareToBoundaries(a.To, b.To, intervalComparer);
            if (c <= 0)
                hasX = x.MoveNext();
            if (c >= 0)
                hasY = y.MoveNext();
        }

        return backend.CreateRepresentation(result, intervalComparer);
    }

    public static MultiInterval<TValue> Except<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> intervalComparer,
        IBackend<TValue, TComponent> backend,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        IntervalEngine.ValidateComparerCompatibility(other, intervalComparer, otherParamName);

        if (interval.IsEmpty || other.IsEmpty)
            return interval;
        if (IsSameInstance(interval, other))
            return backend.Empty(intervalComparer);

        var subtractors = ValidateComponents(otherComponents, intervalComparer, otherParamName).ToList();
        var result = new List<TComponent>();

        foreach (var component in intervalComponents)
        {
            var fragments = new List<TComponent> { component };
            foreach (var subtractor in subtractors)
            {
                if (fragments.Count == 0)
                    break;

                var next = new List<TComponent>(fragments.Count + 1);
                foreach (var fragment in fragments)
                    Subtract(fragment, subtractor, next, intervalComparer, backend);
                fragments = next;
            }
            result.AddRange(fragments);
        }

        return backend.CreateRepresentation(result, intervalComparer);
    }

    public static MultiInterval<TValue> SymmetricExcept<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        var union = Union(interval, intervalComponents, other, otherComponents, comparer, backend, otherParamName);
        var intersection = Intersect(interval, intervalComponents, other, otherComponents, comparer, backend, otherParamName);
        return union.Except(intersection);
    }

    public static MultiInterval<TValue> Complement<TValue, TComponent>(
        MultiInterval<TValue> interval,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
    {
        return backend.Infinite(comparer).Except(interval);
    }

    public static bool IsSubsetOf<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(interval, other))
            return true;

        IntervalEngine.ValidateComparerCompatibility(other, comparer, otherParamName);

        return AreComponentsSubsetOf(intervalComponents, otherComponents, comparer, otherParamName);
    }

    public static bool IsProperSubsetOf<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        return
            IsSubsetOf(interval, intervalComponents, other, otherComponents, comparer, otherParamName) &&
            !SetEquals(interval, intervalComponents, other, otherComponents, comparer, otherParamName);
    }

    public static bool IsSupersetOf<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(interval, other))
            return true;

        IntervalEngine.ValidateComparerCompatibility(other, comparer, otherParamName);

        return
            AreComponentsSubsetOf(otherComponents, intervalComponents, comparer, otherParamName);
    }

    public static bool IsProperSupersetOf<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        return
            IsSupersetOf(interval, intervalComponents, other, otherComponents, comparer, otherParamName) &&
            !SetEquals(interval, intervalComponents, other, otherComponents, comparer, otherParamName);
    }

    public static bool Overlaps<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(interval, other))
            return !interval.IsEmpty;

        IntervalEngine.ValidateComparerCompatibility(other, comparer, otherParamName);

        using var x = intervalComponents.GetEnumerator();
        using var y = ValidateComponents(otherComponents, comparer, otherParamName).GetEnumerator();

        bool hasX = x.MoveNext();
        bool hasY = y.MoveNext();
        while (hasX && hasY)
        {
            var a = x.Current;
            var b = y.Current;

            if (IntervalEngine.IntervalsOverlap(a, b, comparer))
                return true;

            int c = IntervalBoundaryEngine.CompareToBoundaries(a.To, b.To, comparer);
            if (c <= 0)
                hasX = x.MoveNext();
            if (c >= 0)
                hasY = y.MoveNext();
        }

        return false;
    }

    public static bool SetEquals<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> interval,
        IEnumerable<TComponent> intervalComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> intervalComparer,
        [CallerArgumentExpression(nameof(other))] string? otherParamName = null)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(interval, other))
            return true;
        if (!intervalComparer.Equals(other.Comparer))
            return false;

        using var x = intervalComponents.GetEnumerator();
        using var y = ValidateComponents(otherComponents, intervalComparer, otherParamName).GetEnumerator();
        for (; ; )
        {
            bool hasX = x.MoveNext();
            bool hasY = y.MoveNext();
            if (hasX != hasY)
                return false;
            if (!hasX)
                return true;
            if (!IntervalEngine.IntervalsEqual(x.Current, y.Current, intervalComparer))
                return false;
        }
    }

    static bool AreComponentsSubsetOf<TValue, TComponent, TOtherComponent>(
        IEnumerable<TComponent> components,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer,
        string? otherParamName)
        where TComponent : IInterval<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        using var x = components.GetEnumerator();
        using var y = ValidateComponents(otherComponents, comparer, otherParamName).GetEnumerator();

        bool hasY = y.MoveNext();
        while (x.MoveNext())
        {
            var component = x.Current;

            while (hasY && IntervalBoundaryEngine.CompareToBoundaries(y.Current.To, component.To, comparer) < 0)
                hasY = y.MoveNext();

            if (!hasY || IntervalBoundaryEngine.CompareFromBoundaries(y.Current.From, component.From, comparer) > 0)
                return false;
        }

        return true;
    }

    static IEnumerable<TComponent> ValidateComponents<TValue, TComponent>(
        IEnumerable<TComponent> components,
        IComparer<TValue> comparer,
        string? paramName)
        where TComponent : IInterval<TValue>
    {
        foreach (var component in components)
        {
            if (component is null)
                throw new ArgumentException(Resources.IntervalSequenceHasNull, paramName);
            IntervalEngine.ValidateComparerCompatibility(component, comparer, paramName);
            if (!component.IsEmpty)
                yield return component;
        }
    }

    static void Subtract<TValue, TComponent, TSubtractor>(
        in TComponent interval,
        in TSubtractor subtractor,
        List<TComponent> result,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
        where TSubtractor : IInterval<TValue>
    {
        if (!IntervalEngine.IntervalsOverlap(interval, subtractor, comparer))
        {
            result.Add(interval);
            return;
        }

        var from = IntervalBoundaryEngine.MaxFromBoundary(interval.From, subtractor.From, comparer);
        var to = IntervalBoundaryEngine.MinToBoundary(interval.To, subtractor.To, comparer);
        var intersection = backend.ConstructComponent(from, to, comparer);

        if (intersection.From.Kind is not IntervalBoundaryKind.NegativeInfinity)
        {
            var left = backend.ConstructComponent(interval.From, ComplementBoundary(intersection.From), comparer);
            if (!IntervalEngine.IsEmpty(left, comparer))
                result.Add(left);
        }
        if (intersection.To.Kind is not IntervalBoundaryKind.PositiveInfinity)
        {
            var right = backend.ConstructComponent(ComplementBoundary(intersection.To), interval.To, comparer);
            if (!IntervalEngine.IsEmpty(right, comparer))
                result.Add(right);
        }
    }

    static IntervalBoundary<TValue> ComplementBoundary<TValue>(IntervalBoundary<TValue> boundary)
    {
        return boundary.Kind switch
        {
            IntervalBoundaryKind.Inclusive => IntervalBoundary.Exclusive(boundary.Value),
            IntervalBoundaryKind.Exclusive => IntervalBoundary.Inclusive(boundary.Value),
            _ => boundary
        };
    }

    #endregion

    public static int GetSetHashCode<TValue, TComponent>(IEnumerable<TComponent> components, IComparer<TValue> comparer)
        where TComponent : IInterval<TValue>
    {
        var hash = new HashCode();
        foreach (var component in components)
            hash.Add(IntervalEngine.GetIntervalHashCode(component, comparer));
        return hash.ToHashCode();
    }

    #region Formatting

    public static string ToString<TComponent, TValue>(
        IEnumerable<TComponent> components,
        bool isEmpty,
        bool isInfinite,
        string? format,
        IFormatProvider? formatProvider)
        where TComponent : IInterval<TValue>
    {
        return
            format switch
            {
                "G" or "" or null => ToStringCore<TComponent, TValue>(components, isEmpty, isInfinite, "{}", "inf", " | ", "G", formatProvider),
                "U" => ToStringCore<TComponent, TValue>(components, isEmpty, isInfinite, "∅", "∞", " ∪ ", "U", formatProvider),
                _ => throw new FormatException()
            };
    }

    static string ToStringCore<TComponent, TValue>(
        IEnumerable<TComponent> components,
        bool isEmpty,
        bool isInfinite,
        string emptySymbol,
        string infinitySymbol,
        string unionSymbol,
        string componentFormat,
        IFormatProvider? formatProvider)
        where TComponent : IInterval<TValue>
    {
        if (isEmpty)
            return emptySymbol;
        if (isInfinite)
            return infinitySymbol;

        var builder = new StringBuilder();
        foreach (var component in components)
        {
            if (builder.Length != 0)
                builder.Append(unionSymbol);
            builder.Append(IntervalEngine.ToString<TComponent, TValue>(component, componentFormat, formatProvider));
        }

        return builder.ToString();
    }

    #endregion
}
