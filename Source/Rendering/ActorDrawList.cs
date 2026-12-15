using System;

namespace AIGame.Rendering;

/// <summary>What an <see cref="ActorDrawItem"/> refers to.</summary>
public enum ActorKind
{
    Player,
    Clone,
    Enemy,
}

/// <summary>One character to draw: its kind, its index in the owning system and the Y it is sorted by.</summary>
public readonly record struct ActorDrawItem(ActorKind Kind, int Index, float SortY);

/// <summary>
/// Preallocated list of the characters to draw this frame, sorted by Y (lower on screen = drawn later = in front).
/// The sort is a stable insertion sort: nearly sorted from one frame to the next, so it is close to linear, and it
/// never allocates.
/// </summary>
public sealed class ActorDrawList
{
    private readonly ActorDrawItem[] _items;

    /// <summary>Creates a list that holds up to <paramref name="capacity"/> items.</summary>
    public ActorDrawList(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _items = new ActorDrawItem[capacity];
    }

    public int Count { get; private set; }

    public int Capacity => _items.Length;

    /// <summary>The item at <paramref name="index"/> (after <see cref="Sort"/>, in draw order).</summary>
    public ActorDrawItem this[int index] => _items[index];

    public void Clear() => Count = 0;

    /// <summary>Adds an item. Returns false (and drops it) when the list is full.</summary>
    public bool Add(ActorKind kind, int index, float sortY)
    {
        if (Count >= _items.Length)
        {
            return false;
        }

        _items[Count++] = new ActorDrawItem(kind, index, sortY);
        return true;
    }

    /// <summary>Stable sort by ascending Y; items with equal Y keep the order they were added in.</summary>
    public void Sort()
    {
        for (int i = 1; i < Count; i++)
        {
            ActorDrawItem item = _items[i];
            int j = i - 1;
            while (j >= 0 && _items[j].SortY > item.SortY)
            {
                _items[j + 1] = _items[j];
                j--;
            }

            _items[j + 1] = item;
        }
    }
}
