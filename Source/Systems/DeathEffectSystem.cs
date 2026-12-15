using System;
using AIGame.Core;
using AIGame.Core.Enums;

namespace AIGame.Systems;

/// <summary>
/// Pool of dissolve effects with a hard cap: every effect is created up front and reused; when all are playing, a new
/// death recycles the oldest. Starts an effect on every enemy death (the death itself is unchanged). Visual only.
/// </summary>
public sealed class DeathEffectSystem
{
    private readonly DeathEffect[] _effects;
    private long _nextOrder;

    /// <summary>Creates <paramref name="capacity"/> effects and starts listening to the enemy deaths.</summary>
    public DeathEffectSystem(int capacity, EnemySystem enemies)
        : this(capacity)
    {
        ArgumentNullException.ThrowIfNull(enemies);
        enemies.OnEnemyDied += OnEnemyDied;
    }

    /// <summary>Creates <paramref name="capacity"/> effects without listening to anything (tests).</summary>
    public DeathEffectSystem(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _effects = new DeathEffect[capacity];
        for (int i = 0; i < capacity; i++)
        {
            _effects[i] = new DeathEffect();
        }
    }

    public int Capacity => _effects.Length;

    public int ActiveCount { get; private set; }

    /// <summary>The effect in slot <paramref name="index"/> (check <see cref="DeathEffect.IsActive"/>).</summary>
    public DeathEffect GetSlot(int index) => _effects[index];

    /// <summary>Starts a dissolve, recycling the oldest effect when the pool is full.</summary>
    public DeathEffect Spawn(EnemyDiedArgs death)
    {
        bool isBoss = death.Type == EnemyType.Lethora;
        float duration = isBoss ? GameConfig.Animation.BossDissolveDuration : GameConfig.Animation.DissolveDuration;
        DeathEffect slot = FindFreeOrOldest();
        if (!slot.IsActive)
        {
            ActiveCount++;
        }

        slot.Start(death.Type, death.Element, death.FacingLeft, death.Position, duration, GameConfig.Animation.DissolveStages, _nextOrder++);
        return slot;
    }

    public void Update(float deltaTime)
    {
        for (int i = 0; i < _effects.Length; i++)
        {
            DeathEffect effect = _effects[i];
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
        foreach (DeathEffect effect in _effects)
        {
            effect.Deactivate();
        }

        ActiveCount = 0;
    }

    private void OnEnemyDied(EnemyDiedArgs death) => Spawn(death);

    private DeathEffect FindFreeOrOldest()
    {
        DeathEffect oldest = _effects[0];
        for (int i = 0; i < _effects.Length; i++)
        {
            DeathEffect effect = _effects[i];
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
