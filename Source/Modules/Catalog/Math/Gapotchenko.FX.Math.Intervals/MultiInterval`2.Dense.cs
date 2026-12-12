// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Math.Intervals.Engines;
using System.Diagnostics;

namespace Gapotchenko.FX.Math.Intervals;

partial class MultiInterval<TValue, TComponent>
{
    public sealed class Dense : MultiInterval<TValue>, IIntervalSet<TValue, TComponent>
    {
        public Dense(
            IReadOnlyList<TComponent> components,
            IComparer<TValue>? comparer,
            Backend backend,
            bool normalize = false)
        {
            Comparer = comparer ?? Comparer<TValue>.Default;
            m_Backend = backend;
            m_Components = normalize ?
                MultiIntervalEngine.Normalize(components, Comparer, backend) :
                components;
        }

        readonly Backend m_Backend;

        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
        readonly IReadOnlyList<TComponent> m_Components;

        public override IComparer<TValue> Comparer { get; }

        public override IEnumerable<IInterval<TValue>> Components
        {
            get
            {
                foreach (var component in m_Components)
                    yield return component;
            }
        }

        IEnumerable<TComponent> IIntervalSet<TValue, TComponent>.Components => m_Components;

        public override bool IsEmpty => m_Components.Count == 0;

        public override bool IsInfinite =>
            m_Components is [var component] &&
            IntervalEngine.IsInfinite<TComponent, TValue>(component);

        public override bool IsDegenerate =>
            m_Components is [var component] &&
            IntervalEngine.IsDegenerate(component, Comparer);

        public override bool Contains(TValue value) =>
            MultiIntervalEngine.Contains(m_Components, value, Comparer);

        private protected override MultiInterval<TValue> UnionCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents) =>
            MultiIntervalEngine.Union(this, m_Components, other, otherComponents, Comparer, m_Backend);

        private protected override MultiInterval<TValue> IntersectCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents) =>
            MultiIntervalEngine.Intersect(this, m_Components, other, otherComponents, Comparer, m_Backend);

        private protected override MultiInterval<TValue> ExceptCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents) =>
            MultiIntervalEngine.Except(this, m_Components, other, otherComponents, Comparer, m_Backend);

        private protected override MultiInterval<TValue> SymmetricExceptCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents) =>
            MultiIntervalEngine.SymmetricExcept(this, m_Components, other, otherComponents, Comparer, m_Backend);

        public override MultiInterval<TValue> Complement() =>
            MultiIntervalEngine.Complement(this, Comparer, m_Backend);

        private protected override bool IsSubsetOfCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents) =>
            MultiIntervalEngine.IsSubsetOf(this, m_Components, other, otherComponents, Comparer);

        private protected override bool IsProperSubsetOfCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents) =>
            MultiIntervalEngine.IsProperSubsetOf(this, m_Components, other, otherComponents, Comparer);

        private protected override bool IsSupersetOfCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents) =>
            MultiIntervalEngine.IsSupersetOf(this, m_Components, other, otherComponents, Comparer);

        private protected override bool IsProperSupersetOfCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents) =>
            MultiIntervalEngine.IsProperSupersetOf(this, m_Components, other, otherComponents, Comparer);

        private protected override bool OverlapsCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents) =>
            MultiIntervalEngine.Overlaps(this, m_Components, other, otherComponents, Comparer);

        private protected override bool SetEqualsCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents) =>
            MultiIntervalEngine.SetEquals(this, m_Components, other, otherComponents, Comparer);

        public override bool Equals(object? obj) =>
            obj is IIntervalSet<TValue> other &&
            SetEquals(other);

        public override int GetHashCode() =>
            MultiIntervalEngine.GetIntervalHashCode(m_Components, Comparer);

        public override string ToString() =>
            MultiIntervalEngine.ToString<TComponent, TValue>(m_Components);

        public static Dense Empty(IComparer<TValue>? comparer, Backend backend) =>
            backend.Empty(comparer);

        public static Dense Infinite(IComparer<TValue>? comparer, Backend backend) =>
            backend.Infinite(comparer);

        public static MultiInterval<TValue> FromValues(
            IEnumerable<TValue> values,
            IComparer<TValue>? comparer,
            Backend backend)
        {
            comparer ??= Comparer<TValue>.Default;

            var components = new List<TComponent>();
            foreach (var value in values)
            {
                var boundary = IntervalBoundary.Inclusive(value);
                components.Add(backend.Construct(boundary, boundary, comparer));
            }

            return CreateRepresentation(
                MultiIntervalEngine.Normalize(components, comparer, backend),
                comparer,
                backend);
        }

        public static MultiInterval<TValue> Create<TSource>(
            IEnumerable<TSource> intervals,
            IComparer<TValue>? comparer,
            Backend backend)
            where TSource : IInterval<TValue>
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
            comparer ??= Comparer<TValue>.Default;

            var components = new List<TComponent>(source.Count);
            foreach (var interval in source)
            {
                if (!interval.IsEmpty)
                    components.Add(backend.Construct(interval.From, interval.To, comparer));
            }

            return CreateRepresentation(
                MultiIntervalEngine.Normalize(components, comparer, backend),
                comparer,
                backend);
        }

        static void ValidateComparerCompatibility(
            IComparer<TValue> comparer,
            IComparer<TValue> other,
            string? parameterName)
        {
            if (!comparer.Equals(other))
                throw new ArgumentException("The interval uses an incompatible comparer.", parameterName);
        }
    }
}
