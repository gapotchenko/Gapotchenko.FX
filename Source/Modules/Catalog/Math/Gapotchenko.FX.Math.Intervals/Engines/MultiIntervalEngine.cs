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
    public delegate TComponent Constructor<TValue, out TComponent>(
        IntervalBoundary<TValue> from,
        IntervalBoundary<TValue> to,
        IComparer<TValue>? comparer)
        where TComponent : IInterval<TValue>;

    public interface IBackend<TValue, TComponent>
        where TComponent : IInterval<TValue>
    {
        TComponent Construct(
            IntervalBoundary<TValue> from,
            IntervalBoundary<TValue> to,
            IComparer<TValue>? comparer);

        MultiInterval<TValue> Empty(IComparer<TValue>? comparer);

        MultiInterval<TValue> Infinite(IComparer<TValue>? comparer);

        MultiInterval<TValue> Create(
            IReadOnlyList<TComponent> components,
            IComparer<TValue> comparer);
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
                current = backend.Construct(current.From, to, comparer);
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
        IComparer<TValue> comparer,
        in TIntervalSet other,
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

    public static MultiInterval<TValue> Union<TValue, TComponent, TIntervalSet>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> components,
        in TIntervalSet other,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
    {
        ValidateOperand(comparer, other);

        if (other.IsEmpty || IsSameInstance(source, other))
            return source;

        var result = new List<TComponent>();
        result.AddRange(components);
        if (TryGetComponent<TValue, TComponent, TIntervalSet>(other, out var component))
            result.Add(component);
        else
            AddComponents(result, other.Components, comparer, backend);
        return backend.Create(Normalize(result, comparer, backend), comparer);
    }

    public static MultiInterval<TValue> Intersect<TValue, TComponent, TIntervalSet>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> components,
        in TIntervalSet other,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
    {
        ValidateOperand(comparer, other);

        if (source.IsEmpty)
            return source;
        if (other.IsEmpty)
            return other is MultiInterval<TValue> multiInterval ? multiInterval : backend.Empty(comparer);
        if (IsSameInstance(source, other))
            return source;

        var result = new List<TComponent>();
        using var x = components.GetEnumerator();
        using var y = GetComponents(other, comparer, backend).GetEnumerator();
        bool hasX = x.MoveNext();
        bool hasY = y.MoveNext();

        while (hasX && hasY)
        {
            var a = x.Current;
            var b = y.Current;
            var from = IntervalBoundaryEngine.CompareFromBoundaries(a.From, b.From, comparer) >= 0 ? a.From : b.From;
            var to = IntervalBoundaryEngine.CompareToBoundaries(a.To, b.To, comparer) <= 0 ? a.To : b.To;
            var intersection = backend.Construct(from, to, comparer);

            if (!IntervalEngine.IsEmpty(intersection, comparer))
                result.Add(intersection);

            int c = IntervalBoundaryEngine.CompareToBoundaries(a.To, b.To, comparer);
            if (c <= 0)
                hasX = x.MoveNext();
            if (c >= 0)
                hasY = y.MoveNext();
        }

        return backend.Create(result, comparer);
    }

    public static MultiInterval<TValue> Except<TValue, TComponent, TIntervalSet>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> components,
        in TIntervalSet other,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
    {
        ValidateOperand(comparer, other);

        if (source.IsEmpty || other.IsEmpty)
            return source;
        if (IsSameInstance(source, other))
            return backend.Empty(comparer);

        var subtractors = GetComponents(other, comparer, backend).ToList();
        var result = new List<TComponent>();

        foreach (var component in components)
        {
            var fragments = new List<TComponent> { component };
            foreach (var subtractor in subtractors)
            {
                if (fragments.Count == 0)
                    break;

                var next = new List<TComponent>(fragments.Count + 1);
                foreach (var fragment in fragments)
                    Subtract(fragment, subtractor, next, comparer, backend);
                fragments = next;
            }
            result.AddRange(fragments);
        }

        return backend.Create(result, comparer);
    }

    public static MultiInterval<TValue> SymmetricExcept<TValue, TComponent, TIntervalSet>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> components,
        in TIntervalSet other,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
    {
        ValidateOperand(comparer, other);
        var union = Union(source, components, other, comparer, backend);
        var intersection = Intersect(source, components, other, comparer, backend);
        return union.Except(intersection);
    }

    public static MultiInterval<TValue> Complement<TValue, TComponent>(
        MultiInterval<TValue> source,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue> =>
        backend.Infinite(comparer).Except(source);

    public static bool IsSubsetOf<TValue, TComponent, TIntervalSet>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> components,
        in TIntervalSet other,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue> =>
        Except(source, components, other, comparer, backend).IsEmpty;

    public static bool IsProperSubsetOf<TValue, TComponent, TIntervalSet>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> components,
        in TIntervalSet other,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue> =>
        IsSubsetOf(source, components, other, comparer, backend) &&
        !SetEquals(source, components, other, comparer, backend);

    public static bool IsSupersetOf<TValue, TComponent, TIntervalSet>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> components,
        in TIntervalSet other,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
    {
        ValidateOperand(comparer, other);
        var otherComponents = GetComponents(other, comparer, backend);
        return backend.Create(otherComponents.ToList(), comparer).Except(source).IsEmpty;
    }

    public static bool IsProperSupersetOf<TValue, TComponent, TIntervalSet>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> components,
        in TIntervalSet other,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue> =>
        IsSupersetOf(source, components, other, comparer, backend) &&
        !SetEquals(source, components, other, comparer, backend);

    public static bool Overlaps<TValue, TComponent, TIntervalSet>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> components,
        in TIntervalSet other,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue> =>
        !Intersect(source, components, other, comparer, backend).IsEmpty;

    public static bool SetEquals<TValue, TComponent, TIntervalSet>(
        MultiInterval<TValue> source,
        IEnumerable<TComponent> components,
        in TIntervalSet other,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
    {
        if (IsSameInstance(source, other))
            return true;
        if (!comparer.Equals(other.Comparer))
            return false;

        using var x = components.GetEnumerator();
        using var y = GetComponents(other, comparer, backend).GetEnumerator();
        while (true)
        {
            bool hasX = x.MoveNext();
            bool hasY = y.MoveNext();
            if (hasX != hasY)
                return false;
            if (!hasX)
                return true;
            if (!IntervalEngine.IntervalsEqual(x.Current, y.Current, comparer))
                return false;
        }
    }

    public static int GetIntervalHashCode<TValue, TComponent>(IEnumerable<TComponent> components, IComparer<TValue> comparer)
        where TComponent : IInterval<TValue>
    {
        var hash = new HashCode();
        foreach (var component in components)
            hash.Add(GetIntervalHashCode(component, comparer));
        return hash.ToHashCode();
    }

    static IEnumerable<TComponent> GetComponents<TValue, TComponent, TIntervalSet>(
        in TIntervalSet value,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
    {
        if (TryGetComponent<TValue, TComponent, TIntervalSet>(value, out var component))
            return IntervalEngine.IsEmpty(component, comparer) ? [] : [component];

        return ConvertComponents(value.Components, comparer, backend);
    }

    static IEnumerable<TComponent> ConvertComponents<TValue, TComponent>(
        IEnumerable<IInterval<TValue>> source,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
    {
        foreach (var interval in source)
        {
            if (interval is null)
                throw new ArgumentException("The interval sequence contains a null interval.");
            ValidateComparerCompatibility(comparer, interval.Comparer, null);
            if (!interval.IsEmpty)
                yield return backend.Construct(interval.From, interval.To, comparer);
        }
    }

    static bool TryGetComponent<TValue, TComponent, TIntervalSet>(
        in TIntervalSet value,
        [NotNullWhen(true)] out TComponent? component)
        where TComponent : IInterval<TValue>
        where TIntervalSet : IIntervalSet<TValue>
    {
        if (typeof(TIntervalSet) == typeof(TComponent))
        {
            var copy = value;
            component = Unsafe.As<TIntervalSet, TComponent>(ref copy);
            return true;
        }

        component = default;
        return false;
    }

    static void AddComponents<TValue, TComponent>(
        List<TComponent> destination,
        IEnumerable<IInterval<TValue>> source,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
    {
        destination.AddRange(ConvertComponents(source, comparer, backend));
    }

    static void Subtract<TValue, TComponent>(
        in TComponent source,
        in TComponent subtractor,
        List<TComponent> result,
        IComparer<TValue> comparer,
        IBackend<TValue, TComponent> backend)
        where TComponent : IInterval<TValue>
    {
        var from = IntervalBoundaryEngine.CompareFromBoundaries(source.From, subtractor.From, comparer) >= 0 ? source.From : subtractor.From;
        var to = IntervalBoundaryEngine.CompareToBoundaries(source.To, subtractor.To, comparer) <= 0 ? source.To : subtractor.To;
        var intersection = backend.Construct(from, to, comparer);
        if (IntervalEngine.IsEmpty(intersection, comparer))
        {
            result.Add(source);
            return;
        }

        if (intersection.From.Kind is not IntervalBoundaryKind.NegativeInfinity)
        {
            var left = backend.Construct(source.From, Complement(intersection.From), comparer);
            if (!IntervalEngine.IsEmpty(left, comparer))
                result.Add(left);
        }
        if (intersection.To.Kind is not IntervalBoundaryKind.PositiveInfinity)
        {
            var right = backend.Construct(Complement(intersection.To), source.To, comparer);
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

    static int GetIntervalHashCode<TValue, TComponent>(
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
