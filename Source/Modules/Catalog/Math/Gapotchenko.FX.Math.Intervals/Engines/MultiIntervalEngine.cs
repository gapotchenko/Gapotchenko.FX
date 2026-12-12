// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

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

        MultiInterval<TValue> CreateRepresentation(IReadOnlyList<TComponent> components, IComparer<TValue> comparer);
    }

    public static string ToString<TComponent, TValue>(IEnumerable<TComponent> components)
        where TComponent : IInterval<TValue>
    {
        var builder = new StringBuilder();
        foreach (var component in components)
        {
            if (builder.Length != 0)
                builder.Append(" ∪ ");
            builder.Append(IntervalEngine.ToString<TComponent, TValue>(component, null, null));
        }

        return builder.Length == 0 ? "∅" : builder.ToString();
    }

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
                var to = IntervalBoundaryEngine.CompareToBoundaries(current.To, next.To, comparer) >= 0 ? current.To : next.To;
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
        var source = new List<TValue>(values);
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

    static bool CanCoalesce<TValue, TComponent>(
        in TComponent left,
        in TComponent right,
        IComparer<TValue> comparer)
        where TComponent : IInterval<TValue>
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

    static void ValidateComparerCompatibility<TValue>(
        IComparer<TValue> comparer,
        IComparer<TValue> other,
        string? parameterName)
    {
        if (!comparer.Equals(other))
            throw new ArgumentException("The interval uses an incompatible comparer.", parameterName);
    }

    static void ValidateOperand<TValue, TIntervalSet>(
        in TIntervalSet other,
        IComparer<TValue> comparer,
        [CallerArgumentExpression(nameof(other))] string? parameterName = null)
        where TIntervalSet : IIntervalSet<TValue>
    {
        if (!comparer.Equals(other.Comparer))
            throw new ArgumentException("The interval set uses an incompatible comparer.", parameterName);
    }

    static bool IsSameInstance<TValue, TIntervalSet>(MultiInterval<TValue> source, in TIntervalSet other)
        where TIntervalSet : IIntervalSet<TValue>
    {
        return
            !typeof(TIntervalSet).IsValueType &&
            ReferenceEquals(other, source);
    }

    #region Algebra

    public static bool Contains<TValue, TComponent>(
        IReadOnlyList<TComponent> components,
        TValue value,
        IComparer<TValue> comparer)
        where TComponent : IInterval<TValue>
    {
        int lo = 0;
        int hi = components.Count - 1;

        while (lo <= hi)
        {
            int i = lo + ((hi - lo) >> 1);
            int c = IntervalEngine.CompareTo(components[i], value, comparer);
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
        MultiInterval<TValue> source,
        IEnumerable<TComponent> sourceComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> sourceComparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(source, other))
            return source;

        ValidateOperand(other, sourceComparer);

        if (other.IsEmpty)
            return source;

        var result = new List<TComponent>();
        result.AddRange(sourceComponents);
        AddComponents(result, otherComponents, sourceComparer, backend);
        return backend.CreateRepresentation(Normalize(result, sourceComparer, backend), sourceComparer);
    }

    public static MultiInterval<TValue> Intersect<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> sourceComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> sourceComparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(source, other))
            return source;

        ValidateOperand(other, sourceComparer);

        if (source.IsEmpty)
            return source;
        if (other.IsEmpty)
            return other is MultiInterval<TValue> multiInterval ? multiInterval : backend.Empty(sourceComparer);

        var result = new List<TComponent>();

        using var x = sourceComponents.GetEnumerator();
        using var y = ValidateComponents(otherComponents, sourceComparer).GetEnumerator();

        bool hasX = x.MoveNext();
        bool hasY = y.MoveNext();
        while (hasX && hasY)
        {
            var a = x.Current;
            var b = y.Current;
            var from = IntervalBoundaryEngine.CompareFromBoundaries(a.From, b.From, sourceComparer) >= 0 ? a.From : b.From;
            var to = IntervalBoundaryEngine.CompareToBoundaries(a.To, b.To, sourceComparer) <= 0 ? a.To : b.To;
            var intersection = backend.ConstructComponent(from, to, sourceComparer);

            if (!IntervalEngine.IsEmpty(intersection, sourceComparer))
                result.Add(intersection);

            int c = IntervalBoundaryEngine.CompareToBoundaries(a.To, b.To, sourceComparer);
            if (c <= 0)
                hasX = x.MoveNext();
            if (c >= 0)
                hasY = y.MoveNext();
        }

        return backend.CreateRepresentation(result, sourceComparer);
    }

    public static MultiInterval<TValue> Except<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> sourceComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> sourceComparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        ValidateOperand(other, sourceComparer);

        if (source.IsEmpty || other.IsEmpty)
            return source;
        if (IsSameInstance(source, other))
            return backend.Empty(sourceComparer);

        var subtractors = ValidateComponents(otherComponents, sourceComparer).ToList();
        var result = new List<TComponent>();

        foreach (var component in sourceComponents)
        {
            var fragments = new List<TComponent> { component };
            foreach (var subtractor in subtractors)
            {
                if (fragments.Count == 0)
                    break;

                var next = new List<TComponent>(fragments.Count + 1);
                foreach (var fragment in fragments)
                    Subtract(fragment, subtractor, next, sourceComparer, backend);
                fragments = next;
            }
            result.AddRange(fragments);
        }

        return backend.CreateRepresentation(result, sourceComparer);
    }

    public static MultiInterval<TValue> SymmetricExcept<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> sourceComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        ValidateOperand(other, comparer);

        var union = Union(source, sourceComponents, other, otherComponents, comparer, backend);
        var intersection = Intersect(source, sourceComponents, other, otherComponents, comparer, backend);
        return union.Except(intersection);
    }

    public static MultiInterval<TValue> Complement<TValue, TComponent>(
        MultiInterval<TValue> source,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
    {
        return backend.Infinite(comparer).Except(source);
    }

    public static bool IsSubsetOf<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> sourceComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(source, other))
            return true;

        ValidateOperand(other, comparer);

        return AreComponentsSubsetOf(sourceComponents, otherComponents, comparer);
    }

    public static bool IsProperSubsetOf<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> sourceComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        return
            IsSubsetOf(source, sourceComponents, other, otherComponents, comparer) &&
            !SetEquals(source, sourceComponents, other, otherComponents, comparer);
    }

    public static bool IsSupersetOf<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> sourceComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(source, other))
            return true;

        ValidateOperand(other, comparer);

        return
            AreComponentsSubsetOf(otherComponents, sourceComponents, comparer);
    }

    public static bool IsProperSupersetOf<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> sourceComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        return
            IsSupersetOf(source, sourceComponents, other, otherComponents, comparer) &&
            !SetEquals(source, sourceComponents, other, otherComponents, comparer);
    }

    public static bool Overlaps<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> sourceComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(source, other))
            return !source.IsEmpty;

        ValidateOperand(other, comparer);

        using var x = sourceComponents.GetEnumerator();
        using var y = ValidateComponents(otherComponents, comparer).GetEnumerator();

        bool hasX = x.MoveNext();
        bool hasY = y.MoveNext();
        while (hasX && hasY)
        {
            var a = x.Current;
            var b = y.Current;

            if (IntervalBoundaryEngine.CompareBoundaries(a.From, b.To, comparer) <= 0 &&
                IntervalBoundaryEngine.CompareReverseBoundaries(a.To, b.From, comparer) >= 0)
            {
                return true;
            }

            int c = IntervalBoundaryEngine.CompareToBoundaries(a.To, b.To, comparer);
            if (c <= 0)
                hasX = x.MoveNext();
            if (c >= 0)
                hasY = y.MoveNext();
        }

        return false;
    }

    public static bool SetEquals<TValue, TComponent, TIntervalSet, TOtherComponent>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> sourceComponents,
        in TIntervalSet other,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> sourceComparer)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        if (IsSameInstance(source, other))
            return true;
        if (!sourceComparer.Equals(other.Comparer))
            return false;

        using var x = sourceComponents.GetEnumerator();
        using var y = ValidateComponents(otherComponents, sourceComparer).GetEnumerator();
        for (; ; )
        {
            bool hasX = x.MoveNext();
            bool hasY = y.MoveNext();
            if (hasX != hasY)
                return false;
            if (!hasX)
                return true;
            if (!IntervalEngine.IntervalsEqual(x.Current, y.Current, sourceComparer))
                return false;
        }
    }

    static bool AreComponentsSubsetOf<TValue, TComponent, TOtherComponent>(
        IEnumerable<TComponent> components,
        IEnumerable<TOtherComponent> otherComponents,
        IComparer<TValue> comparer)
        where TComponent : IInterval<TValue>
        where TOtherComponent : IInterval<TValue>
    {
        using var x = components.GetEnumerator();
        using var y = ValidateComponents(otherComponents, comparer).GetEnumerator();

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
        IComparer<TValue> comparer)
        where TComponent : IInterval<TValue>
    {
        foreach (var component in components)
        {
            if (component is null)
                throw new ArgumentException("The interval sequence contains a null interval.");
            ValidateComparerCompatibility(comparer, component.Comparer, null);
            if (!component.IsEmpty)
                yield return component;
        }
    }

    static void AddComponents<TValue, TComponent, TSource>(
        List<TComponent> destination,
        IEnumerable<TSource> source,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
        where TSource : IInterval<TValue>
    {
        foreach (var interval in source)
        {
            if (interval is null)
                throw new ArgumentException("The interval sequence contains a null interval.");
            ValidateComparerCompatibility(comparer, interval.Comparer, null);
            if (!interval.IsEmpty)
                destination.Add(backend.ConstructComponent(interval.From, interval.To, comparer));
        }
    }

    static void Subtract<TValue, TComponent, TSubtractor>(
        in TComponent source,
        in TSubtractor subtractor,
        List<TComponent> result,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
        where TSubtractor : IInterval<TValue>
    {
        var from = IntervalBoundaryEngine.CompareFromBoundaries(source.From, subtractor.From, comparer) >= 0 ? source.From : subtractor.From;
        var to = IntervalBoundaryEngine.CompareToBoundaries(source.To, subtractor.To, comparer) <= 0 ? source.To : subtractor.To;
        var intersection = backend.ConstructComponent(from, to, comparer);
        if (IntervalEngine.IsEmpty(intersection, comparer))
        {
            result.Add(source);
            return;
        }

        if (intersection.From.Kind is not IntervalBoundaryKind.NegativeInfinity)
        {
            var left = backend.ConstructComponent(source.From, Complement(intersection.From), comparer);
            if (!IntervalEngine.IsEmpty(left, comparer))
                result.Add(left);
        }
        if (intersection.To.Kind is not IntervalBoundaryKind.PositiveInfinity)
        {
            var right = backend.ConstructComponent(Complement(intersection.To), source.To, comparer);
            if (!IntervalEngine.IsEmpty(right, comparer))
                result.Add(right);
        }
    }

    static IntervalBoundary<TValue> Complement<TValue>(IntervalBoundary<TValue> boundary)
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
            hash.Add(GetComponentHashCode(component, comparer));
        return hash.ToHashCode();
    }

    static int GetComponentHashCode<TValue, TComponent>(
        in TComponent component,
        IComparer<TValue> comparer)
        where TComponent : IInterval<TValue>
    {
        if (IntervalEngine.IsEmpty(component, comparer))
        {
            return 0;
        }
        else if (comparer is IEqualityComparer<TValue> equalityComparer)
        {
            return HashCode.Combine(
                component.From.GetHashCode(equalityComparer),
                component.To.GetHashCode(equalityComparer));
        }
        else if (Comparer<TValue>.Default.Equals(comparer))
        {
            return HashCode.Combine(
                component.From.GetHashCode(null),
                component.To.GetHashCode(null));
        }
        else
        {
            return 0;
        }
    }
}
