// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Linq;
using Gapotchenko.FX.Math.Intervals.Engines;
using System.Diagnostics;
using System.Runtime.CompilerServices;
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
    public sealed class Inverted : MultiInterval<TValue>, IIntervalSet<TValue, TComponent>
    {
        public static Inverted Create(
            IReadOnlyList<TComponent> components,
            int degenerateCountHint,
            int rangeCountHint,
            IComparer<TValue> comparer,
            Backend backend)
        {
            Debug.Assert(components.Count != 0);

            var values = new List<TValue>(degenerateCountHint);
            var ranges = new List<IntervalModel<TValue>>(rangeCountHint);

            foreach (var hole in MultiIntervalEngine.EnumerateComplementModels(components, comparer))
            {
                if (IntervalEngine.IsDegenerate(hole, comparer))
                    values.Add(hole.From.Value);
                else
                    ranges.Add(hole);
            }

            return new Inverted(values, ranges, comparer, backend);
        }

        Inverted(IReadOnlyList<TValue> values, IReadOnlyList<IntervalModel<TValue>> ranges, IComparer<TValue> comparer, Backend backend)
        {
            m_Values = values;
            m_Ranges = ranges;
            Comparer = comparer;
            m_Backend = backend;
        }

        readonly IReadOnlyList<TValue> m_Values;
        readonly IReadOnlyList<IntervalModel<TValue>> m_Ranges;

        [DebuggerBrowsable(DebuggerBrowsableState.Never)]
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

        IEnumerable<TComponent> EnumerateComponents() =>
            MultiIntervalEngine.EnumerateComplement(EnumerateHoles(), Comparer, m_Backend);

        IEnumerable<IntervalModel<TValue>> EnumerateHoles()
        {
            int valueIndex = 0;
            int rangeIndex = 0;

            while (valueIndex < m_Values.Count && rangeIndex < m_Ranges.Count)
            {
                var value = m_Values[valueIndex];
                var range = m_Ranges[rangeIndex];

                if (ValuePrecedesRange(value, range))
                {
                    var boundary = IntervalBoundary.Inclusive(value);
                    yield return new(boundary, boundary);
                    ++valueIndex;
                }
                else
                {
                    yield return range;
                    ++rangeIndex;
                }
            }

            while (valueIndex < m_Values.Count)
            {
                var boundary = IntervalBoundary.Inclusive(m_Values[valueIndex++]);
                yield return new(boundary, boundary);
            }

            while (rangeIndex < m_Ranges.Count)
                yield return m_Ranges[rangeIndex++];

            bool ValuePrecedesRange(TValue value, in IntervalModel<TValue> range)
            {
                return range.From.Kind switch
                {
                    IntervalBoundaryKind.NegativeInfinity => false,
                    IntervalBoundaryKind.PositiveInfinity => true,
                    _ => Comparer.Compare(value, range.From.Value) < 0
                };
            }
        }

        public override bool IsEmpty => false;

        public override bool IsInfinite => false;

        public override bool IsDegenerate
        {
            get
            {
                using var enumerator = EnumerateComponents().GetEnumerator();
                return
                    enumerator.MoveNext() &&
                    MultiIntervalEngine.ContainsSingleValue(enumerator.Current, Comparer) &&
                    !enumerator.MoveNext();
            }
        }

        public override bool Contains(TValue value)
        {
            return
                !MultiIntervalEngine.Contains(m_Values, value, Comparer) &&
                !MultiIntervalEngine.Contains(m_Ranges, value, Comparer);
        }

        private protected override MultiInterval<TValue> UnionCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> components) =>
            MultiIntervalEngine.Union(this, EnumerateComponents(), other, components, Comparer, m_Backend);

        private protected override MultiInterval<TValue> IntersectCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> components) =>
            MultiIntervalEngine.Intersect(this, EnumerateComponents(), other, components, Comparer, m_Backend);

        private protected override MultiInterval<TValue> ExceptCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> components) =>
            MultiIntervalEngine.Except(this, EnumerateComponents(), other, components, Comparer, m_Backend);

        private protected override MultiInterval<TValue> SymmetricExceptCore<TIntervalSet, TInterval>(in TIntervalSet other, IEnumerable<TInterval> components) =>
            MultiIntervalEngine.SymmetricExcept(this, EnumerateComponents(), other, components, Comparer, m_Backend);

        public override MultiInterval<TValue> Complement()
        {
            return CreateRepresentation(
                EnumerateHoles()
                    .Select(x => m_Backend.ConstructComponent(x.From, x.To, Comparer))
                    .ReifyList(),
                Comparer,
                m_Backend);
        }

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

        private protected override bool EqualsCore(IIntervalSet<TValue> other) =>
            MultiIntervalEngine.ShapeEquals(EnumerateComponents(), other, Comparer);

        public override int GetHashCode() =>
            MultiIntervalEngine.GetShapeHashCode(EnumerateComponents(), Comparer);

        private protected override string Format(string? format, IFormatProvider? formatProvider) =>
            MultiIntervalFormatter.ToString<TComponent, TValue>(EnumerateComponents(), IsEmpty, IsInfinite, format, formatProvider);

        public static long GetMemoryCost(int rangeCount, int degenerateCount)
        {
            return
                // value list + range list + comparer + this
                IntPtr.Size * 4 +
                (long)IntervalModel<TValue>.GetMemoryCost() * rangeCount +
                (long)Unsafe.SizeOf<TValue>() * degenerateCount;
        }
    }
}
