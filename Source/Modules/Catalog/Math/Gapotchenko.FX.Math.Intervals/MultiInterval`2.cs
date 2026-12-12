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

sealed class MultiInterval<T, TComponent> : MultiInterval<T>
    where TComponent : IInterval<T>
{
    public MultiInterval(
        IReadOnlyList<TComponent> components,
        IComparer<T>? comparer,
        MultiIntervalBackend<T, TComponent> backend,
        bool normalize = false)
    {
        Comparer = comparer ?? Comparer<T>.Default;
        m_Backend = backend;
        m_Components = normalize ? Normalize((List<TComponent>)components) : components;
    }

    MultiInterval<T, TComponent> New(IReadOnlyList<TComponent> components) =>
        components.Count == 0 ?
            m_Backend.Empty(Comparer) :
            new(components, Comparer, m_Backend);

    readonly MultiIntervalBackend<T, TComponent> m_Backend;

    public override IComparer<T> Comparer { get; }

    public override IEnumerable<IInterval<T>> Components
    {
        get
        {
            foreach (var component in m_Components)
                yield return component;
        }
    }

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    readonly IReadOnlyList<TComponent> m_Components;

    public override bool IsEmpty => m_Components.Count == 0;

    public override bool IsInfinite =>
        m_Components is [var component] &&
        IntervalEngine.IsInfinite<TComponent, T>(component);

    public override bool IsDegenerate =>
        m_Components is [var component] &&
        IntervalEngine.IsDegenerate(component, Comparer);

    public override bool Contains(T value)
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

    private protected override MultiInterval<T> UnionCore<TIntervalSet>(in TIntervalSet other)
    {
        ValidateOperand(other);

        if (other.IsEmpty || IsThis(other))
            return this;

        var components = new List<TComponent>(m_Components.Count + 1);
        components.AddRange(m_Components);
        if (TryGetComponent(other, out var component))
            components.Add(component);
        else
            AddComponents(components, other.Components);
        return New(Normalize(components));
    }

    private protected override MultiInterval<T> IntersectCore<TIntervalSet>(in TIntervalSet other)
    {
        ValidateOperand(other);

        if (IsEmpty)
            return this;
        if (other.IsEmpty)
            return other is MultiInterval<T> multiInterval ? multiInterval : New([]);
        if (IsThis(other))
            return this;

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

    private protected override MultiInterval<T> ExceptCore<TIntervalSet>(in TIntervalSet other)
    {
        ValidateOperand(other);

        if (IsEmpty || other.IsEmpty)
            return this;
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

    private protected override MultiInterval<T> SymmetricExceptCore<TIntervalSet>(in TIntervalSet other)
    {
        ValidateOperand(other);
        var union = (MultiInterval<T, TComponent>)UnionCore(other);
        var intersection = IntersectCore(other);
        return union.Except(intersection);
    }

    public override MultiInterval<T> Complement()
    {
        var infinite = m_Backend.Infinite(Comparer);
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
        obj is IIntervalSet<T> other &&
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
            builder.Append(IntervalEngine.ToString<TComponent, T>(component, null, null));
        }
        return builder.ToString();
    }

    TComponent ConstructComponent(IntervalBoundary<T> from, IntervalBoundary<T> to) =>
        m_Backend.Construct(from, to, Comparer);

    void ValidateOperand<TIntervalSet>(
        in TIntervalSet other,
        [CallerArgumentExpression(nameof(other))] string? parameterName = null)
        where TIntervalSet : IIntervalSet<T>
    {
        if (!Comparer.Equals(other.Comparer))
            throw new ArgumentException("The interval set uses an incompatible comparer.", parameterName);
    }

    bool IsThis<TIntervalSet>(in TIntervalSet other) where TIntervalSet : IIntervalSet<T> =>
        !typeof(TIntervalSet).IsValueType &&
        ReferenceEquals(other, this);

    IReadOnlyList<TComponent> Materialize<TIntervalSet>(in TIntervalSet value)
        where TIntervalSet : IIntervalSet<T>
    {
        if (value is MultiInterval<T, TComponent> set)
            return set.m_Components;
        if (TryGetComponent(value, out var component))
            return IntervalEngine.IsEmpty(component, Comparer) ? [] : [component];

        var result = new List<TComponent>();
        AddComponents(result, value.Components);
        return Normalize(result);
    }

    static bool TryGetComponent<TIntervalSet>(in TIntervalSet value, [NotNullWhen(true)] out TComponent? component)
        where TIntervalSet : IIntervalSet<T>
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

    void AddComponents(List<TComponent> destination, IEnumerable<IInterval<T>> source)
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
            IntervalEngine.AreAdjacent(left.To.Value, right.From.Value, Comparer);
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
        else if (Comparer is IEqualityComparer<T> equalityComparer)
        {
            return HashCode.Combine(
                component.From.GetHashCode(equalityComparer),
                component.To.GetHashCode(equalityComparer));
        }
        else if (Comparer<T>.Default.Equals(Comparer))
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

    int CompareFromBoundary(IntervalBoundary<T> x, IntervalBoundary<T> y)
    {
        int c = CompareLimit(x, y);
        return c != 0 ? c : GetFromKindOrder(x.Kind).CompareTo(GetFromKindOrder(y.Kind));
    }

    int CompareToBoundary(IntervalBoundary<T> x, IntervalBoundary<T> y)
    {
        int c = CompareLimit(x, y);
        return c != 0 ? c : GetToKindOrder(x.Kind).CompareTo(GetToKindOrder(y.Kind));
    }

    int CompareLimit(IntervalBoundary<T> x, IntervalBoundary<T> y)
    {
        if (x.Kind == y.Kind && x.Kind is IntervalBoundaryKind.NegativeInfinity or IntervalBoundaryKind.PositiveInfinity)
            return 0;
        if (x.Kind is IntervalBoundaryKind.NegativeInfinity || y.Kind is IntervalBoundaryKind.PositiveInfinity)
            return -1;
        if (x.Kind is IntervalBoundaryKind.PositiveInfinity || y.Kind is IntervalBoundaryKind.NegativeInfinity)
            return 1;
        return Comparer.Compare(x.Value, y.Value);
    }

    static IntervalBoundary<T> Complement(IntervalBoundary<T> boundary) =>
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
        IComparer<T> comparer,
        IComparer<T> other,
        string? parameterName)
    {
        if (!comparer.Equals(other))
            throw new ArgumentException("The interval uses an incompatible comparer.", parameterName);
    }

    public static MultiInterval<T, TComponent> Empty(
        IComparer<T>? comparer,
        MultiIntervalBackend<T, TComponent> backend) =>
        backend.Empty(comparer);

    public static MultiInterval<T, TComponent> Infinite(
        IComparer<T>? comparer,
        MultiIntervalBackend<T, TComponent> backend) =>
        backend.Infinite(comparer);

    public static MultiInterval<T, TComponent> FromValues(
        IEnumerable<T> values,
        IComparer<T>? comparer,
        MultiIntervalBackend<T, TComponent> backend)
    {
        var components = new List<TComponent>();
        foreach (var value in values)
        {
            var boundary = IntervalBoundary.Inclusive(value);
            components.Add(backend.Construct(boundary, boundary, comparer));
        }

        if (components.Count == 0)
            return backend.Empty(comparer);
        return new MultiInterval<T, TComponent>(components, comparer, backend, normalize: true);
    }

    public static MultiInterval<T, TComponent> Create<TSource>(
        IEnumerable<TSource> intervals,
        IComparer<T>? comparer,
        MultiIntervalBackend<T, TComponent> backend)
        where TSource : IInterval<T>
    {
        var source = new List<TSource>();
        foreach (var interval in intervals)
        {
            if (interval is null)
                throw new ArgumentException("The interval sequence contains a null interval.", nameof(intervals));
            comparer ??= interval.Comparer;
            ValidateComparerCompatibility(comparer, interval.Comparer, nameof(intervals));
            source.Add(interval);
        }
        comparer ??= Comparer<T>.Default;

        var components = new List<TComponent>(source.Count);
        foreach (var interval in source)
        {
            if (!interval.IsEmpty)
                components.Add(backend.Construct(interval.From, interval.To, comparer));
        }

        if (components.Count == 0)
            return backend.Empty(comparer);
        return new MultiInterval<T, TComponent>(components, comparer, backend, normalize: true);
    }
}

sealed class MultiIntervalBackend<T, TComponent>
    where TComponent : IInterval<T>
{
    public MultiIntervalBackend(MultiIntervalComponentConstructor<T, TComponent> constructor)
    {
        m_Constructor = constructor;
        var comparer = Comparer<T>.Default;
        m_DefaultEmpty = new([], comparer, this);
        m_DefaultInfinite = new(
            [Construct(IntervalBoundary<T>.NegativeInfinity, IntervalBoundary<T>.PositiveInfinity, comparer)],
            comparer,
            this);
    }

    readonly MultiIntervalComponentConstructor<T, TComponent> m_Constructor;

    readonly MultiInterval<T, TComponent> m_DefaultEmpty;

    readonly MultiInterval<T, TComponent> m_DefaultInfinite;

    public TComponent Construct(IntervalBoundary<T> from, IntervalBoundary<T> to, IComparer<T>? comparer) =>
        m_Constructor(from, to, comparer);

    public MultiInterval<T, TComponent> Empty(IComparer<T>? comparer)
    {
        return FX.Empty.Nullify(comparer) is null
            ? m_DefaultEmpty
            : new([], comparer!, this);
    }

    public MultiInterval<T, TComponent> Infinite(IComparer<T>? comparer)
    {
        return FX.Empty.Nullify(comparer) is null
            ? m_DefaultInfinite
            : new(
                [Construct(IntervalBoundary<T>.NegativeInfinity, IntervalBoundary<T>.PositiveInfinity, comparer!)],
                comparer!,
                this);
    }
}

delegate TComponent MultiIntervalComponentConstructor<T, out TComponent>(
    IntervalBoundary<T> from,
    IntervalBoundary<T> to,
    IComparer<T>? comparer)
    where TComponent : IInterval<T>;
