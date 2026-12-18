// Gapotchenko.FX
//
// Copyright © Gapotchenko and Contributors
//
// File introduced by: Oleksiy Gapotchenko
// Year of introduction: 2026

using System.Collections;

namespace Gapotchenko.FX.Math.Intervals.Utils;

// An AVL tree stored in a list. Indices stay valid as the list grows, and removed slots can be reused.
sealed class OrderedSet<T>(IComparer<T> comparer) : IReadOnlyCollection<T>
{
    struct Node
    {
        public T Value;
        public int Left;
        public int Right;
        public int Height;
    }

    readonly List<Node> m_Nodes = [];
    int m_Root;
    int m_Free;

    public int Count { get; private set; }

    public void Add(T value) => m_Root = Insert(m_Root, value);

    public bool Remove(T value)
    {
        int count = Count;
        m_Root = Remove(m_Root, value);
        return Count != count;
    }

    public bool TryGetFirst([MaybeNullWhen(false)] out T value)
    {
        int index = m_Root;
        if (index != 0)
        {
            var node = m_Nodes[index - 1];
            while (node.Left != 0)
                node = m_Nodes[node.Left - 1];
            value = node.Value;
            return true;
        }

        value = default;
        return false;
    }

    public bool TryGetFloor(T key, [MaybeNullWhen(false)] out T value) =>
        TryGetBound(key, upper: false, inclusive: true, out value);

    public bool TryGetCeiling(T key, [MaybeNullWhen(false)] out T value, bool inclusive = true) =>
        TryGetBound(key, upper: true, inclusive, out value);

    bool TryGetBound(T key, bool upper, bool inclusive, [MaybeNullWhen(false)] out T value)
    {
        int index = m_Root;
        int candidate = 0;
        while (index != 0)
        {
            var node = m_Nodes[index - 1];
            int order = comparer.Compare(node.Value, key);
            if (order == 0 && inclusive)
            {
                value = node.Value;
                return true;
            }

            if (upper ? order > 0 : order < 0)
            {
                candidate = index;
                index = upper ? node.Left : node.Right;
            }
            else
            {
                index = upper ? node.Right : node.Left;
            }
        }

        if (candidate != 0)
        {
            value = m_Nodes[candidate - 1].Value;
            return true;
        }

        value = default;
        return false;
    }

    public void Clear()
    {
        m_Nodes.Clear();
        m_Root = m_Free = Count = 0;
    }

    int Insert(int index, T value)
    {
        if (index == 0)
        {
            var added = new Node { Value = value, Height = 1 };
            ++Count;
            if (m_Free == 0)
            {
                m_Nodes.Add(added);
                return m_Nodes.Count;
            }

            index = m_Free;
            m_Free = m_Nodes[index - 1].Left;
            m_Nodes[index - 1] = added;
            return index;
        }

        var node = m_Nodes[index - 1];
        int order = comparer.Compare(value, node.Value);
        if (order < 0)
            node.Left = Insert(node.Left, value);
        else if (order > 0)
            node.Right = Insert(node.Right, value);
        else
            return index;

        return Balance(index, node);
    }

    int Remove(int index, T value)
    {
        if (index == 0)
            return 0;

        var node = m_Nodes[index - 1];
        int order = comparer.Compare(value, node.Value);
        if (order < 0)
        {
            node.Left = Remove(node.Left, value);
        }
        else if (order > 0)
        {
            node.Right = Remove(node.Right, value);
        }
        else if (node.Left == 0 || node.Right == 0)
        {
            Free(index);
            return node.Left == 0 ? node.Right : node.Left;
        }
        else
        {
            node.Right = RemoveFirst(node.Right, out node.Value);
        }

        return Balance(index, node);
    }

    int RemoveFirst(int index, out T value)
    {
        var node = m_Nodes[index - 1];
        if (node.Left == 0)
        {
            value = node.Value;
            Free(index);
            return node.Right;
        }

        node.Left = RemoveFirst(node.Left, out value);
        return Balance(index, node);
    }

    void Free(int index)
    {
        m_Nodes[index - 1] = new Node { Left = m_Free };
        m_Free = index;
        --Count;
    }

    int Height(int index) => index == 0 ? 0 : m_Nodes[index - 1].Height;

    void Save(int index, Node node)
    {
        node.Height = System.Math.Max(Height(node.Left), Height(node.Right)) + 1;
        m_Nodes[index - 1] = node;
    }

    int Balance(int index, Node node)
    {
        int difference = Height(node.Left) - Height(node.Right);
        if (difference > 1)
        {
            var child = m_Nodes[node.Left - 1];
            if (Height(child.Right) > Height(child.Left))
                node.Left = RotateLeft(node.Left, child);
            return RotateRight(index, node);
        }
        if (difference < -1)
        {
            var child = m_Nodes[node.Right - 1];
            if (Height(child.Left) > Height(child.Right))
                node.Right = RotateRight(node.Right, child);
            return RotateLeft(index, node);
        }

        Save(index, node);
        return index;
    }

    int RotateLeft(int index, Node node)
    {
        int pivotIndex = node.Right;
        var pivot = m_Nodes[pivotIndex - 1];
        node.Right = pivot.Left;
        pivot.Left = index;
        Save(index, node);
        Save(pivotIndex, pivot);
        return pivotIndex;
    }

    int RotateRight(int index, Node node)
    {
        int pivotIndex = node.Left;
        var pivot = m_Nodes[pivotIndex - 1];
        node.Left = pivot.Right;
        pivot.Right = index;
        Save(index, node);
        Save(pivotIndex, pivot);
        return pivotIndex;
    }

    public IEnumerator<T> GetEnumerator()
    {
        int index = m_Root;
        if (index == 0)
            yield break;

        int[] ancestors = new int[Height(index)];
        int depth = 0;
        do
        {
            while (index != 0)
            {
                ancestors[depth++] = index;
                index = m_Nodes[index - 1].Left;
            }
            var node = m_Nodes[ancestors[--depth] - 1];
            yield return node.Value;
            index = node.Right;
        }
        while (index != 0 || depth != 0);
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
