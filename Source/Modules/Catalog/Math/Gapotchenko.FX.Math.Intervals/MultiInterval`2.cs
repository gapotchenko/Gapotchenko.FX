// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;

namespace Gapotchenko.FX.Math.Intervals;

delegate TComponent MultiIntervalComponentConstructor<TValue, out TComponent>(
    IntervalBoundary<TValue> from,
    IntervalBoundary<TValue> to,
    IComparer<TValue> comparer)
    where TComponent : IInterval<TValue>;

sealed class MultiInterval<TValue, TComponent> : MultiInterval<TValue>
    where TComponent : IInterval<TValue>
{
    MultiInterval(
        IReadOnlyList<TComponent> components,
        IComparer<TValue> comparer,
        MultiIntervalComponentConstructor<TValue, TComponent> constructor)
    {
        m_Components = components;
        Comparer = comparer;
        m_Constructor = constructor;
    }

    MultiInterval<TValue, TComponent> New(IReadOnlyList<TComponent> components) =>
        new(components, Comparer, m_Constructor);

    readonly MultiIntervalComponentConstructor<TValue, TComponent> m_Constructor;

    public override IComparer<TValue> Comparer { get; }

    public override IEnumerable<IInterval<TValue>> Components
    {
        get
        {
            foreach (var component in m_Components)
                yield return component;
        }
    }

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    IReadOnlyList<TComponent> m_Components;

    public override bool IsEmpty => m_Components.Count == 0;

    public override bool IsInfinite =>
        m_Components is [var component] &&
        IntervalEngine.IsInfinite<TComponent, TValue>(component);

    public override bool IsDegenerate =>
        m_Components is [var component] &&
        IntervalEngine.IsDegenerate(component, Comparer);

    public override bool Contains(TValue value)
    {
        var components = m_Components;
        int lo = 0;
        int hi = components.Count - 1;

        while (lo <= hi)
        {
            int i = lo + ((hi - lo) >> 1);
            int c = IntervalEngine.CompareTo(components[i], value, Comparer);
            if (c < 0)
                lo = i + 1;
            else if (c > 0)
                hi = i - 1;
            else
                return true;
        }

        return false;
    }

    public override MultiInterval<TValue> Clone() =>
        new MultiInterval<TValue, TComponent>(m_Components, Comparer, m_Constructor);

    public override void Clear() => m_Components = [];

    private protected override void UnionWithCore<TIntervalSet>(in TIntervalSet other) =>
        ReplaceWith((MultiInterval<TValue, TComponent>)UnionCore(other));

    private protected override void IntersectWithCore<TIntervalSet>(in TIntervalSet other) =>
        ReplaceWith((MultiInterval<TValue, TComponent>)IntersectCore(other));

    private protected override void ExceptWithCore<TIntervalSet>(in TIntervalSet other) =>
        ReplaceWith((MultiInterval<TValue, TComponent>)ExceptCore(other));

    private protected override void SymmetricExceptWithCore<TIntervalSet>(in TIntervalSet other) =>
        ReplaceWith((MultiInterval<TValue, TComponent>)SymmetricExceptCore(other));

    public override void ComplementWith() =>
        ReplaceWith((MultiInterval<TValue, TComponent>)Complement());

    private protected override MultiInterval<TValue> UnionCore<TIntervalSet>(in TIntervalSet other)
    {
        ValidateOperand(other);

        if (other.IsEmpty || IsThis(other))
            return Clone();

        var components = new List<TComponent>(m_Components.Count + 1);
        components.AddRange(m_Components);
        if (TryGetComponent(other, out var component))
            components.Add(component);
        else
            AddComponents(components, other.Components);
        return New(Normalize(components));
    }

    private protected override MultiInterval<TValue> IntersectCore<TIntervalSet>(in TIntervalSet other)
    {
        ValidateOperand(other);

        if (IsEmpty || other.IsEmpty)
            return New([]);
        if (IsThis(other))
            return Clone();

        var x = m_Components;
        var y = Materialize(other);
        var result = new List<TComponent>();
        int i = 0;
        int j = 0;

        while (i < x.Count && j < y.Count)
        {
            var a = x[i];
            var b = y[j];
            var from = CompareFromBoundary(a.From, b.From) >= 0 ? a.From : b.From;
            var to = CompareToBoundary(a.To, b.To) <= 0 ? a.To : b.To;
            var intersection = ConstructComponent(from, to);

            if (!IntervalEngine.IsEmpty(intersection, Comparer))
                result.Add(intersection);

            int c = CompareToBoundary(a.To, b.To);
            if (c <= 0)
                ++i;
            if (c >= 0)
                ++j;
        }

        return New(result);
    }

    private protected override MultiInterval<TValue> ExceptCore<TIntervalSet>(in TIntervalSet other)
    {
        ValidateOperand(other);

        if (IsEmpty || other.IsEmpty)
            return Clone();
        if (IsThis(other))
            return New([]);

        var subtractors = Materialize(other);
        var result = new List<TComponent>();

        foreach (var component in m_Components)
        {
            var fragments = new List<TComponent> { component };
            foreach (var subtractor in subtractors)
            {
                if (fragments.Count == 0)
                    break;

                var next = new List<TComponent>(fragments.Count + 1);
                foreach (var fragment in fragments)
                    Subtract(fragment, subtractor, next);
                fragments = next;
            }
            result.AddRange(fragments);
        }

        return New(result);
    }

    private protected override MultiInterval<TValue> SymmetricExceptCore<TIntervalSet>(in TIntervalSet other)
    {
        ValidateOperand(other);
        var union = (MultiInterval<TValue, TComponent>)UnionCore(other);
        var intersection = IntersectCore(other);
        return union.Except(intersection);
    }

    public override MultiInterval<TValue> Complement()
    {
        var infinite = Infinite(Comparer, m_Constructor);
        return infinite.Except(this);
    }

    private protected override bool IsSubsetOfCore<TIntervalSet>(in TIntervalSet other) =>
        ExceptCore(other).IsEmpty;

    private protected override bool IsProperSubsetOfCore<TIntervalSet>(in TIntervalSet other) =>
        IsSubsetOfCore(other) && !SetEqualsCore(other);

    private protected override bool IsSupersetOfCore<TIntervalSet>(in TIntervalSet other)
    {
        ValidateOperand(other);
        return New(Materialize(other)).Except(this).IsEmpty;
    }

    private protected override bool IsProperSupersetOfCore<TIntervalSet>(in TIntervalSet other) =>
        IsSupersetOfCore(other) && !SetEqualsCore(other);

    private protected override bool OverlapsCore<TIntervalSet>(in TIntervalSet other) =>
        !IntersectCore(other).IsEmpty;

    private protected override bool SetEqualsCore<TIntervalSet>(in TIntervalSet other)
    {
        if (IsThis(other))
            return true;
        if (!Comparer.Equals(other.Comparer))
            return false;

        var otherComponents = Materialize(other);
        var components = m_Components;

        if (components.Count != otherComponents.Count)
            return false;

        for (int i = 0; i < components.Count; ++i)
        {
            if (!IntervalEngine.IntervalsEqual(components[i], otherComponents[i], Comparer))
                return false;
        }
        return true;
    }

    public override bool Equals(object? obj) =>
        obj is IIntervalSet<TValue> other &&
        SetEquals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var component in m_Components)
            hash.Add(GetIntervalHashCode(component));
        return hash.ToHashCode();
    }

    public override string ToString()
    {
        if (IsEmpty)
            return "∅";

        var builder = new StringBuilder();
        foreach (var component in m_Components)
        {
            if (builder.Length != 0)
                builder.Append(" ∪ ");
            builder.Append(IntervalEngine.ToString<TComponent, TValue>(component, null, null));
        }
        return builder.ToString();
    }

    void ReplaceWith(MultiInterval<TValue, TComponent> value) => m_Components = value.m_Components;

    TComponent ConstructComponent(IntervalBoundary<TValue> from, IntervalBoundary<TValue> to) =>
        m_Constructor(from, to, Comparer);

    void ValidateOperand<TIntervalSet>(
        in TIntervalSet other,
        [CallerArgumentExpression(nameof(other))] string? parameterName = null)
        where TIntervalSet : IIntervalSet<TValue>
    {
        if (!Comparer.Equals(other.Comparer))
            throw new ArgumentException("The interval set uses an incompatible comparer.", parameterName);
    }

    bool IsThis<TIntervalSet>(in TIntervalSet other) where TIntervalSet : IIntervalSet<TValue> =>
        !typeof(TIntervalSet).IsValueType &&
        ReferenceEquals(other, this);

    IReadOnlyList<TComponent> Materialize<TIntervalSet>(in TIntervalSet value)
        where TIntervalSet : IIntervalSet<TValue>
    {
        if (value is MultiInterval<TValue, TComponent> set)
            return set.m_Components;
        if (TryGetComponent(value, out var component))
            return IntervalEngine.IsEmpty(component, Comparer) ? [] : [component];

        var result = new List<TComponent>();
        AddComponents(result, value.Components);
        return Normalize(result);
    }

    static bool TryGetComponent<TIntervalSet>(in TIntervalSet value, [NotNullWhen(true)] out TComponent? component)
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

    void AddComponents(List<TComponent> destination, IEnumerable<IInterval<TValue>> source)
    {
        foreach (var interval in source)
        {
            if (interval is null)
                throw new ArgumentException("The interval sequence contains a null interval.");
            ValidateComparerCompatibility(Comparer, interval.Comparer, null);
            if (!interval.IsEmpty)
                destination.Add(ConstructComponent(interval.From, interval.To));
        }
    }

    IReadOnlyList<TComponent> Normalize(List<TComponent> components)
    {
        components.RemoveAll(x => IntervalEngine.IsEmpty(x, Comparer));
        if (components.Count == 0)
            return [];

        components.Sort(
            (x, y) =>
            {
                int c = CompareFromBoundary(x.From, y.From);
                return c != 0 ? c : CompareToBoundary(x.To, y.To);
            });

        var result = new List<TComponent>(components.Count);
        var current = components[0];
        for (int i = 1; i < components.Count; ++i)
        {
            var next = components[i];
            if (CanCoalesce(current, next))
            {
                var to = CompareToBoundary(current.To, next.To) >= 0 ? current.To : next.To;
                current = ConstructComponent(current.From, to);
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

    bool CanCoalesce(in TComponent left, in TComponent right)
    {
        if (left.To.Kind is IntervalBoundaryKind.PositiveInfinity)
            return true;
        int c = CompareLimit(left.To, right.From);
        return c > 0 || c == 0 &&
            (left.To.Kind is IntervalBoundaryKind.Inclusive || right.From.Kind is IntervalBoundaryKind.Inclusive);
    }

    void Subtract(in TComponent source, in TComponent subtractor, List<TComponent> result)
    {
        var from = CompareFromBoundary(source.From, subtractor.From) >= 0 ? source.From : subtractor.From;
        var to = CompareToBoundary(source.To, subtractor.To) <= 0 ? source.To : subtractor.To;
        var intersection = ConstructComponent(from, to);
        if (IntervalEngine.IsEmpty(intersection, Comparer))
        {
            result.Add(source);
            return;
        }

        if (intersection.From.Kind is not IntervalBoundaryKind.NegativeInfinity)
        {
            var left = ConstructComponent(source.From, Complement(intersection.From));
            if (!IntervalEngine.IsEmpty(left, Comparer))
                result.Add(left);
        }
        if (intersection.To.Kind is not IntervalBoundaryKind.PositiveInfinity)
        {
            var right = ConstructComponent(Complement(intersection.To), source.To);
            if (!IntervalEngine.IsEmpty(right, Comparer))
                result.Add(right);
        }
    }

    int GetIntervalHashCode(in TComponent component)
    {
        if (IntervalEngine.IsEmpty(component, Comparer))
        {
            return 0;
        }
        else if (Comparer is IEqualityComparer<TValue> equalityComparer)
        {
            return HashCode.Combine(
                component.From.GetHashCode(equalityComparer),
                component.To.GetHashCode(equalityComparer));
        }
        else if (Comparer<TValue>.Default.Equals(Comparer))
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

    int CompareFromBoundary(IntervalBoundary<TValue> x, IntervalBoundary<TValue> y)
    {
        int c = CompareLimit(x, y);
        return c != 0 ? c : GetFromKindOrder(x.Kind).CompareTo(GetFromKindOrder(y.Kind));
    }

    int CompareToBoundary(IntervalBoundary<TValue> x, IntervalBoundary<TValue> y)
    {
        int c = CompareLimit(x, y);
        return c != 0 ? c : GetToKindOrder(x.Kind).CompareTo(GetToKindOrder(y.Kind));
    }

    int CompareLimit(IntervalBoundary<TValue> x, IntervalBoundary<TValue> y)
    {
        if (x.Kind == y.Kind && x.Kind is IntervalBoundaryKind.NegativeInfinity or IntervalBoundaryKind.PositiveInfinity)
            return 0;
        if (x.Kind is IntervalBoundaryKind.NegativeInfinity || y.Kind is IntervalBoundaryKind.PositiveInfinity)
            return -1;
        if (x.Kind is IntervalBoundaryKind.PositiveInfinity || y.Kind is IntervalBoundaryKind.NegativeInfinity)
            return 1;
        return Comparer.Compare(x.Value, y.Value);
    }

    static IntervalBoundary<TValue> Complement(IntervalBoundary<TValue> boundary) =>
        boundary.Kind switch
        {
            IntervalBoundaryKind.Inclusive => IntervalBoundary.Exclusive(boundary.Value),
            IntervalBoundaryKind.Exclusive => IntervalBoundary.Inclusive(boundary.Value),
            _ => boundary
        };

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

    static void ValidateComparerCompatibility(
        IComparer<TValue> comparer,
        IComparer<TValue> other,
        string? parameterName)
    {
        if (!comparer.Equals(other))
            throw new ArgumentException("The interval uses an incompatible comparer.", parameterName);
    }

    public static MultiInterval<TValue, TComponent> Empty(
        IComparer<TValue> comparer,
        MultiIntervalComponentConstructor<TValue, TComponent> constructor) =>
        new([], comparer, constructor);

    public static MultiInterval<TValue, TComponent> Infinite(
        IComparer<TValue> comparer,
        MultiIntervalComponentConstructor<TValue, TComponent> constructor) =>
        new(
            [constructor(IntervalBoundary<TValue>.NegativeInfinity, IntervalBoundary<TValue>.PositiveInfinity, comparer)],
            comparer,
            constructor);

    public static MultiInterval<TValue, TComponent> Create<TSource>(
        IEnumerable<TSource> intervals,
        IComparer<TValue>? comparer,
        MultiIntervalComponentConstructor<TValue, TComponent> constructor)
        where TSource : IInterval<TValue>
    {
        ArgumentNullException.ThrowIfNull(intervals);

        var source = new List<TSource>();
        foreach (var interval in intervals)
        {
            if (interval is null)
                throw new ArgumentException("The interval sequence contains a null interval.", nameof(intervals));
            comparer ??= interval.Comparer;
            ValidateComparerCompatibility(comparer, interval.Comparer, nameof(intervals));
            source.Add(interval);
        }

        comparer ??= Comparer<TValue>.Default;
        var result = new MultiInterval<TValue, TComponent>([], comparer, constructor);
        var components = new List<TComponent>(source.Count);
        foreach (var interval in source)
        {
            if (!interval.IsEmpty)
                components.Add(result.ConstructComponent(interval.From, interval.To));
        }
        result.m_Components = result.Normalize(components);
        return result;
    }
}
