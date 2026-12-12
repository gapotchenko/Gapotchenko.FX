// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using System.Runtime.CompilerServices;
using System.Text;

namespace Gapotchenko.FX.Math.Intervals;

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
                int c = CompareFromBoundary(x.From, y.From, comparer);
                return c != 0 ? c : CompareToBoundary(x.To, y.To, comparer);
            });

        var result = new List<TComponent>();
        var current = source[0];
        for (int i = 1, n = source.Count; i < n; ++i)
        {
            var next = source[i];
            if (CanCoalesce(current, next, comparer))
            {
                var to = CompareToBoundary(current.To, next.To, comparer) >= 0 ? current.To : next.To;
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

        int c = CompareLimit(left.To, right.From, comparer);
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

    static int CompareFromBoundary<TValue>(
        IntervalBoundary<TValue> x,
        IntervalBoundary<TValue> y,
        IComparer<TValue> comparer)
    {
        int c = CompareLimit(x, y, comparer);
        return c != 0 ? c : GetFromKindOrder(x.Kind).CompareTo(GetFromKindOrder(y.Kind));
    }

    static int CompareToBoundary<TValue>(
        IntervalBoundary<TValue> x,
        IntervalBoundary<TValue> y,
        IComparer<TValue> comparer)
    {
        int c = CompareLimit(x, y, comparer);
        return c != 0 ? c : GetToKindOrder(x.Kind).CompareTo(GetToKindOrder(y.Kind));
    }

    static int CompareLimit<TValue>(
        IntervalBoundary<TValue> x,
        IntervalBoundary<TValue> y,
        IComparer<TValue> comparer)
    {
        if (x.Kind == y.Kind && x.Kind is IntervalBoundaryKind.NegativeInfinity or IntervalBoundaryKind.PositiveInfinity)
            return 0;
        if (x.Kind is IntervalBoundaryKind.NegativeInfinity || y.Kind is IntervalBoundaryKind.PositiveInfinity)
            return -1;
        if (x.Kind is IntervalBoundaryKind.PositiveInfinity || y.Kind is IntervalBoundaryKind.NegativeInfinity)
            return 1;
        return comparer.Compare(x.Value, y.Value);
    }

    static int GetFromKindOrder(IntervalBoundaryKind kind) =>
        kind switch
        {
            IntervalBoundaryKind.NegativeInfinity => 0,
            IntervalBoundaryKind.Inclusive => 1,
            IntervalBoundaryKind.Exclusive => 2,
            IntervalBoundaryKind.PositiveInfinity => 3,
            _ => throw new InvalidOperationException()
        };

    static int GetToKindOrder(IntervalBoundaryKind kind) =>
        kind switch
        {
            IntervalBoundaryKind.NegativeInfinity => 0,
            IntervalBoundaryKind.Exclusive => 1,
            IntervalBoundaryKind.Inclusive => 2,
            IntervalBoundaryKind.PositiveInfinity => 3,
            _ => throw new InvalidOperationException()
        };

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
}
