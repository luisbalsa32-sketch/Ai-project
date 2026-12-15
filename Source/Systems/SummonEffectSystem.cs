using System;
using AIGame.Core;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>
/// Pool of summon rings with a hard cap: every effect is created up front and reused; when all are playing, a new
/// summon recycles the oldest. Visual only. Updated with the gameplay deltaTime, so it freezes while paused.
/// </summary>
public sealed class SummonEffectSystem
{
    private readonly SummonEffect[] _effects;
    private long _nextOrder;

    /// <summary>Creates <paramref name="capacity"/> effects.</summary>
    public SummonEffectSystem(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _effects = new SummonEffect[capacity];
        for (int i = 0; i < capacity; i++)
        {
            _effects[i] = new SummonEffect();
        }
    }

    public int Capacity => _effects.Length;

    public int ActiveCount { get; private set; }

    /// <summary>The effect in slot <paramref name="index"/> (check <see cref="SummonEffect.IsActive"/>).</summary>
    public SummonEffect GetSlot(int index) => _effects[index];

    /// <summary>Starts a summon ring at <paramref name="position"/>, recycling the oldest effect when the pool is full.</summary>
    public SummonEffect Spawn(Vector2 position)
    {
        SummonEffect slot = FindFreeOrOldest();
        bool wasActive = slot.IsActive;
        slot.Start(position, GameConfig.Boss.SummonEffectDuration, _nextOrder++);
        if (slot.IsActive && !wasActive)
        {
            ActiveCount++;
        }
        else if (!slot.IsActive && wasActive)
        {
            ActiveCount--;
        }

        return slot;
    }

    public void Update(float deltaTime)
    {
        for (int i = 0; i < _effects.Length; i++)
        {
            SummonEffect effect = _effects[i];
            if (!effect.IsActive)
            {
                continue;
            }

            effect.Update(deltaTime);
            if (!effect.IsActive)
            {
                ActiveCount--;
            }
        }
    }

    /// <summary>Ends every effect (new run, back to the menu).</summary>
    public void Clear()
    {
        for (int i = 0; i < _effects.Length; i++)
        {
            _effects[i].Deactivate();
        }

        ActiveCount = 0;
    }

    private SummonEffect FindFreeOrOldest()
    {
        SummonEffect oldest = _effects[0];
        for (int i = 0; i < _effects.Length; i++)
        {
            SummonEffect effect = _effects[i];
            if (!effect.IsActive)
            {
                return effect;
            }

            if (effect.Order < oldest.Order)
            {
                oldest = effect;
            }
        }

        return oldest;
    }
}
