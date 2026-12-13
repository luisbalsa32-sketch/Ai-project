#if DEBUG
using System;
using AIGame.Core;
using AIGame.Core.Enums;
using Microsoft.Xna.Framework;

namespace AIGame.Entities.DevTools;

/// <summary>Debug-only target with a large HP pool. Flashes when hit and respawns at full HP shortly after dying.</summary>
public sealed class TargetDummy : IDamageable
{
    private float _respawnTimeRemaining;

    public Vector2 Position { get; private set; }

    public float CollisionRadius => GameConfig.DebugTargets.ColliderRadius;

    public Element Element { get; private set; }

    public float Hp { get; private set; }

    public float MaxHp => GameConfig.DebugTargets.Hp;

    public bool IsAlive => Hp > 0f;

    /// <summary>Remaining time of the white hit flash.</summary>
    public float FlashTimeRemaining { get; private set; }

    /// <summary>Places the dummy at full HP.</summary>
    public void Place(Vector2 position, Element element)
    {
        Position = position;
        Element = element;
        Hp = MaxHp;
        FlashTimeRemaining = 0f;
        _respawnTimeRemaining = 0f;
    }

    public void TakeDamage(float amount)
    {
        if (!IsAlive)
        {
            return;
        }

        Hp = MathF.Max(0f, Hp - amount);
        FlashTimeRemaining = GameConfig.DebugTargets.FlashDuration;
        if (!IsAlive)
        {
            _respawnTimeRemaining = GameConfig.DebugTargets.RespawnDelay;
        }
    }

    /// <summary>Advances the flash and respawn timers.</summary>
    public void Update(float deltaTime)
    {
        FlashTimeRemaining = MathF.Max(0f, FlashTimeRemaining - deltaTime);
        if (IsAlive)
        {
            return;
        }

        _respawnTimeRemaining -= deltaTime;
        if (_respawnTimeRemaining <= 0f)
        {
            Hp = MaxHp;
        }
    }
}
#endif
