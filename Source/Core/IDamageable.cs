using AIGame.Core.Enums;
using Microsoft.Xna.Framework;

namespace AIGame.Core;

/// <summary>Anything player projectiles can hit: enemies, the boss and debug targets.</summary>
public interface IDamageable
{
    /// <summary>Centre of the circle collider in world space.</summary>
    Vector2 Position { get; }

    float CollisionRadius { get; }

    /// <summary>Element used for the attacker-vs-target damage multiplier.</summary>
    Element Element { get; }

    /// <summary>Dead targets are ignored by collision.</summary>
    bool IsAlive { get; }

    /// <summary>Applies final damage (element multiplier already included).</summary>
    void TakeDamage(float amount);
}
