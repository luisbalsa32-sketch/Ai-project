using System;
using AIGame.Core;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>
/// Broad-phase for circle colliders. Rebuilt every frame with <see cref="Clear"/> + <see cref="Insert"/>.
/// All storage is pre-allocated: each hash bucket is a linked list of entries stored in arrays.
/// </summary>
public sealed class SpatialHashGrid
{
    private const int EmptyEntry = -1;

    private readonly float _cellSize;
    private readonly int _bucketMask;
    private readonly int[] _bucketHeads;
    private readonly int[] _entryNext;
    private readonly int[] _entryItem;
    private readonly IDamageable?[] _items;
    private readonly int[] _itemQueryStamp;

    private int _itemCount;
    private int _entryCount;
    private int _queryStamp;

    /// <summary>Creates the grid.</summary>
    /// <param name="cellSize">Cell side in world pixels.</param>
    /// <param name="bucketCount">Hash table size; must be a power of two.</param>
    /// <param name="maxItems">Maximum colliders per frame.</param>
    /// <param name="maxEntries">Maximum (collider, cell) pairs per frame.</param>
    public SpatialHashGrid(float cellSize, int bucketCount, int maxItems, int maxEntries)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(cellSize);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxItems);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxEntries);
        if (bucketCount <= 0 || (bucketCount & (bucketCount - 1)) != 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bucketCount), bucketCount, "Bucket count must be a power of two.");
        }

        _cellSize = cellSize;
        _bucketMask = bucketCount - 1;
        _bucketHeads = new int[bucketCount];
        _entryNext = new int[maxEntries];
        _entryItem = new int[maxEntries];
        _items = new IDamageable?[maxItems];
        _itemQueryStamp = new int[maxItems];
        Array.Fill(_bucketHeads, EmptyEntry);
    }

    /// <summary>Colliders inserted since the last clear.</summary>
    public int Count => _itemCount;

    /// <summary>Removes every collider.</summary>
    public void Clear()
    {
        Array.Fill(_bucketHeads, EmptyEntry);
        Array.Clear(_items, 0, _itemCount);
        _itemCount = 0;
        _entryCount = 0;
    }

    /// <summary>Adds a collider to every cell its bounding box touches.</summary>
    /// <exception cref="InvalidOperationException">The configured capacity is too small.</exception>
    public void Insert(IDamageable item)
    {
        if (_itemCount == _items.Length)
        {
            throw new InvalidOperationException("Spatial hash grid item capacity exceeded.");
        }

        int itemIndex = _itemCount;
        _items[itemIndex] = item;
        _itemCount++;

        Vector2 position = item.Position;
        float radius = item.CollisionRadius;
        int minX = ToCell(position.X - radius);
        int maxX = ToCell(position.X + radius);
        int minY = ToCell(position.Y - radius);
        int maxY = ToCell(position.Y + radius);

        for (int cellY = minY; cellY <= maxY; cellY++)
        {
            for (int cellX = minX; cellX <= maxX; cellX++)
            {
                AddEntry(cellX, cellY, itemIndex);
            }
        }
    }

    /// <summary>
    /// Writes into <paramref name="results"/> every collider that may touch the segment's bounding box grown by
    /// <paramref name="padding"/>. Each collider appears once. Returns the count (capped at the buffer length).
    /// </summary>
    public int QuerySegment(Vector2 start, Vector2 end, float padding, IDamageable[] results)
    {
        _queryStamp++;

        int minX = ToCell(MathF.Min(start.X, end.X) - padding);
        int maxX = ToCell(MathF.Max(start.X, end.X) + padding);
        int minY = ToCell(MathF.Min(start.Y, end.Y) - padding);
        int maxY = ToCell(MathF.Max(start.Y, end.Y) + padding);
        int count = 0;

        for (int cellY = minY; cellY <= maxY; cellY++)
        {
            for (int cellX = minX; cellX <= maxX; cellX++)
            {
                for (int entry = _bucketHeads[Hash(cellX, cellY)]; entry != EmptyEntry; entry = _entryNext[entry])
                {
                    int itemIndex = _entryItem[entry];
                    if (_itemQueryStamp[itemIndex] == _queryStamp)
                    {
                        continue;
                    }

                    if (count == results.Length)
                    {
                        return count;
                    }

                    _itemQueryStamp[itemIndex] = _queryStamp;
                    results[count] = _items[itemIndex]!;
                    count++;
                }
            }
        }

        return count;
    }

    private void AddEntry(int cellX, int cellY, int itemIndex)
    {
        if (_entryCount == _entryNext.Length)
        {
            throw new InvalidOperationException("Spatial hash grid entry capacity exceeded.");
        }

        int bucket = Hash(cellX, cellY);
        int entry = _entryCount;
        _entryItem[entry] = itemIndex;
        _entryNext[entry] = _bucketHeads[bucket];
        _bucketHeads[bucket] = entry;
        _entryCount++;
    }

    private int ToCell(float coordinate) => (int)MathF.Floor(coordinate / _cellSize);

    private int Hash(int cellX, int cellY) => unchecked((cellX * 73856093) ^ (cellY * 19349663)) & _bucketMask;
}
