// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using Gapotchenko.FX.Math.Intervals.Engines;

namespace Gapotchenko.FX.Math.Intervals;

partial class MultiInterval<TValue, TComponent>
{
    public sealed class Backend : MultiIntervalEngine.IBackend<TValue, TComponent>
    {
        public Backend(
            MultiIntervalEngine.ComponentConstructor<TValue, TComponent> constructor,
            int componentCost)
        {
            m_Constructor = constructor;
            ComponentCost = componentCost;

            var comparer = Comparer<TValue>.Default;
            m_DefaultEmpty = new([], comparer, this);
            m_DefaultInfinite = new(
                [ConstructComponent(IntervalBoundary<TValue>.NegativeInfinity, IntervalBoundary<TValue>.PositiveInfinity, comparer)],
                comparer,
                this);
        }

        readonly MultiIntervalEngine.ComponentConstructor<TValue, TComponent> m_Constructor;

        readonly Dense m_DefaultEmpty;

        readonly Dense m_DefaultInfinite;

        public int ComponentCost { get; }

        public TComponent ConstructComponent(IntervalBoundary<TValue> from, IntervalBoundary<TValue> to, IComparer<TValue>? comparer) =>
            m_Constructor(from, to, comparer);

        public Dense Empty(IComparer<TValue>? comparer)
        {
            return FX.Empty.Nullify(comparer) is null
                ? m_DefaultEmpty
                : new([], comparer!, this);
        }

        public Dense Infinite(IComparer<TValue>? comparer)
        {
            return FX.Empty.Nullify(comparer) is null
                ? m_DefaultInfinite
                : new(
                    [ConstructComponent(IntervalBoundary<TValue>.NegativeInfinity, IntervalBoundary<TValue>.PositiveInfinity, comparer!)],
                    comparer!,
                    this);
        }

        MultiInterval<TValue> MultiIntervalEngine.IBackend<TValue, TComponent>.Empty(IComparer<TValue>? comparer) =>
            Empty(comparer);

        MultiInterval<TValue> MultiIntervalEngine.IBackend<TValue, TComponent>.Infinite(IComparer<TValue>? comparer) =>
            Infinite(comparer);

        MultiInterval<TValue> MultiIntervalEngine.IBackend<TValue, TComponent>.CreateRepresentation(
            IReadOnlyList<TComponent> components,
            IComparer<TValue> comparer)
        {
            return CreateRepresentation(components, comparer, this);
        }
    }
}
