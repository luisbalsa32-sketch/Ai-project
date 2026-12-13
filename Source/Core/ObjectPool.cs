using System;

namespace AIGame.Core;

/// <summary>
/// Fixed-capacity pool. All instances are created up front, so Get and Return never allocate.
/// </summary>
/// <typeparam name="T">Pooled reference type.</typeparam>
public sealed class ObjectPool<T>
    where T : class
{
    private readonly T[] _available;
    private readonly Action<T>? _reset;
    private int _availableCount;

    /// <summary>Creates the pool and pre-warms it with <paramref name="capacity"/> instances.</summary>
    /// <param name="capacity">Number of instances to create. Must be positive.</param>
    /// <param name="factory">Creates one instance. Only called during construction.</param>
    /// <param name="reset">Optional callback that clears an instance when it is returned.</param>
    public ObjectPool(int capacity, Func<T> factory, Action<T>? reset = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        ArgumentNullException.ThrowIfNull(factory);

        _available = new T[capacity];
        _reset = reset;

        for (int i = 0; i < capacity; i++)
        {
            _available[i] = factory();
        }

        _availableCount = capacity;
    }

    /// <summary>Total number of instances owned by the pool.</summary>
    public int Capacity => _available.Length;

    /// <summary>Instances ready to be handed out.</summary>
    public int AvailableCount => _availableCount;

    /// <summary>Instances currently handed out.</summary>
    public int ActiveCount => Capacity - _availableCount;

    /// <summary>Takes an instance from the pool, or returns null when the pool is exhausted.</summary>
    public T? Get()
    {
        if (_availableCount == 0)
        {
            return null;
        }

        _availableCount--;
        T item = _available[_availableCount];
        _available[_availableCount] = null!;
        return item;
    }

    /// <summary>Resets an instance and gives it back to the pool.</summary>
    /// <exception cref="InvalidOperationException">The pool is already full, or (Debug builds) the instance was already returned.</exception>
    public void Return(T item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (_availableCount == Capacity)
        {
            throw new InvalidOperationException("More items were returned than were taken from the pool.");
        }

        AssertNotAlreadyReturned(item);

        _reset?.Invoke(item);
        _available[_availableCount] = item;
        _availableCount++;
    }

    [System.Diagnostics.Conditional("DEBUG")]
    private void AssertNotAlreadyReturned(T item)
    {
        for (int i = 0; i < _availableCount; i++)
        {
            if (ReferenceEquals(_available[i], item))
            {
                throw new InvalidOperationException("The item was returned to the pool twice.");
            }
        }
    }
}
