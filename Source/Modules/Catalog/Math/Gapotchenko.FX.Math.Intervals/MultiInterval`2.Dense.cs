// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Math.Intervals.Engines;
using System.Diagnostics;
using Gapotchenko.FX.Math.Intervals.Serialization;

#if TFF_JSON
using Gapotchenko.FX.Math.Intervals.Converters.Json;
using System.Text.Json.Serialization;
#endif

namespace Gapotchenko.FX.Math.Intervals;

partial class MultiInterval<TValue, TComponent>
{
#if TFF_JSON
    // System.Text.Json does not inherit the converter attribute from MultiInterval<T>.
    [JsonConverter(typeof(MultiIntervalJsonConverterFactory))]
#endif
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

        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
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
            MultiIntervalEngine.CoversDomain(component, Comparer);

        public override bool IsDegenerate =>
            m_Components is [var component] &&
            MultiIntervalEngine.ContainsSingleValue(component, Comparer);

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

        private protected override bool EqualsCore(IIntervalSet<TValue> other) =>
            MultiIntervalEngine.ShapeEquals(m_Components, other, Comparer);

        public override int GetHashCode() =>
            MultiIntervalEngine.GetShapeHashCode(m_Components, Comparer);

        private protected override string Format(string? format, IFormatProvider? formatProvider) =>
            MultiIntervalFormatter.ToString<TComponent, TValue>(
                m_Components,
                IsEmpty,
                m_Components is [var component] && IntervalEngine.IsInfinite<TComponent, TValue>(component),
                format,
                formatProvider);

        public static long GetMemoryCost(int componentCost, int rangeCount, int degenerateCount)
        {
            return
                // component list + comparer + this
                IntPtr.Size * 3 +
                ((long)rangeCount + degenerateCount) * componentCost;
        }
    }
}
