// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Math.Intervals.Engines;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Gapotchenko.FX.Math.Intervals;

partial class MultiInterval<TValue, TComponent>
{
    public sealed class Sparse : MultiInterval<TValue>, IIntervalSet<TValue, TComponent>
    {
        public static Sparse Create(
            IReadOnlyList<TComponent> components,
            int degenerateCount,
            int rangeCount,
            IComparer<TValue> comparer,
            Backend backend)
        {
            Debug.Assert(components.Count != 0);
            Debug.Assert(!(components is [var single] && IntervalEngine.IsInfinite<TComponent, TValue>(single)));

            var values = new List<TValue>(degenerateCount);
            var ranges = new List<TComponent>(rangeCount);

            foreach (var component in components)
            {
                if (IntervalEngine.IsDegenerate(component, comparer))
                    values.Add(component.From.Value);
                else
                    ranges.Add(component);
            }

            return new Sparse(values, ranges, comparer, backend);
        }

        Sparse(
            IReadOnlyList<TValue> values,
            IReadOnlyList<TComponent> ranges,
            IComparer<TValue> comparer,
            Backend backend)
        {
            m_Values = values;
            m_Ranges = ranges;
            Comparer = comparer;
            m_Backend = backend;
        }

        readonly IReadOnlyList<TValue> m_Values;
        readonly IReadOnlyList<TComponent> m_Ranges;
        readonly Backend m_Backend;

        public override IComparer<TValue> Comparer { get; }

        public override IEnumerable<IInterval<TValue>> Components
        {
            get
            {
                foreach (var component in EnumerateComponents())
                    yield return component;
            }
        }

        IEnumerable<TComponent> IIntervalSet<TValue, TComponent>.Components => EnumerateComponents();

        IEnumerable<TComponent> EnumerateComponents()
        {
            int valueIndex = 0;
            int rangeIndex = 0;

            while (valueIndex < m_Values.Count && rangeIndex < m_Ranges.Count)
            {
                var value = m_Values[valueIndex];
                var range = m_Ranges[rangeIndex];

                if (ValuePrecedesRange(value, range))
                {
                    yield return ConstructDegenerateComponent(value);
                    ++valueIndex;
                }
                else
                {
                    yield return range;
                    ++rangeIndex;
                }
            }

            while (valueIndex < m_Values.Count)
                yield return ConstructDegenerateComponent(m_Values[valueIndex++]);

            while (rangeIndex < m_Ranges.Count)
                yield return m_Ranges[rangeIndex++];
        }

        bool ValuePrecedesRange(TValue value, in TComponent range)
        {
            return range.From.Kind switch
            {
                IntervalBoundaryKind.NegativeInfinity => false,
                IntervalBoundaryKind.PositiveInfinity => true,
                _ => Comparer.Compare(value, range.From.Value) < 0
            };
        }

        TComponent ConstructDegenerateComponent(TValue value)
        {
            var boundary = IntervalBoundary.Inclusive(value);
            return m_Backend.ConstructComponent(boundary, boundary, Comparer);
        }

        public override bool IsEmpty => false;

        public override bool IsInfinite => false;

        public override bool IsDegenerate => m_Values.Count == 1 && m_Ranges.Count == 0;

        public override bool Contains(TValue value)
        {
            return
                ContainsValue(value) ||
                MultiIntervalEngine.Contains(m_Ranges, value, Comparer);
        }

        bool ContainsValue(TValue value)
        {
            var values = m_Values;
            int lo = 0;
            int hi = values.Count - 1;

            while (lo <= hi)
            {
                int i = lo + ((hi - lo) >> 1);
                int c = Comparer.Compare(values[i], value);
                if (c < 0)
                    lo = i + 1;
                else if (c > 0)
                    hi = i - 1;
                else
                    return true;
            }

            return false;
        }

        private protected override MultiInterval<TValue> UnionCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> components) =>
            MultiIntervalEngine.Union(this, EnumerateComponents(), other, components, Comparer, m_Backend);

        private protected override MultiInterval<TValue> IntersectCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> components) =>
            MultiIntervalEngine.Intersect(this, EnumerateComponents(), other, components, Comparer, m_Backend);

        private protected override MultiInterval<TValue> ExceptCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> components) =>
            MultiIntervalEngine.Except(this, EnumerateComponents(), other, components, Comparer, m_Backend);

        private protected override MultiInterval<TValue> SymmetricExceptCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> components) =>
            MultiIntervalEngine.SymmetricExcept(this, EnumerateComponents(), other, components, Comparer, m_Backend);

        public override MultiInterval<TValue> Complement() =>
            MultiIntervalEngine.Complement(this, Comparer, m_Backend);

        private protected override bool IsSubsetOfCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents) =>
            MultiIntervalEngine.IsSubsetOf(this, EnumerateComponents(), other, otherComponents, Comparer);

        private protected override bool IsProperSubsetOfCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents) =>
            MultiIntervalEngine.IsProperSubsetOf(this, EnumerateComponents(), other, otherComponents, Comparer);

        private protected override bool IsSupersetOfCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents) =>
            MultiIntervalEngine.IsSupersetOf(this, EnumerateComponents(), other, otherComponents, Comparer);

        private protected override bool IsProperSupersetOfCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents) =>
            MultiIntervalEngine.IsProperSupersetOf(this, EnumerateComponents(), other, otherComponents, Comparer);

        private protected override bool OverlapsCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents) =>
            MultiIntervalEngine.Overlaps(this, EnumerateComponents(), other, otherComponents, Comparer);

        private protected override bool SetEqualsCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> otherComponents) =>
            MultiIntervalEngine.SetEquals(this, EnumerateComponents(), other, otherComponents, Comparer);

        public override bool Equals(object? obj) =>
            obj is IIntervalSet<TValue> other &&
            SetEquals(other);

        public override int GetHashCode() =>
            MultiIntervalEngine.GetSetHashCode(EnumerateComponents(), Comparer);

        private protected override string Format(string? format, IFormatProvider? formatProvider) =>
            MultiIntervalEngine.ToString<TComponent, TValue>(EnumerateComponents(), IsEmpty, IsInfinite, format, formatProvider);

        public static long GetMemoryCost(int componentCost, int rangeCount, int degenerateCount)
        {
            return
                // value list + range list + comparer + this
                IntPtr.Size * 4 +
                (long)componentCost * rangeCount +
                (long)Unsafe.SizeOf<TValue>() * degenerateCount;
        }
    }
}
