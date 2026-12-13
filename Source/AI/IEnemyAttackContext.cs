using AIGame.Entities;
using Microsoft.Xna.Framework;

namespace AIGame.AI;

/// <summary>What an enemy behavior can do to attack. Damage is flat and comes from the attacker's stats.</summary>
public interface IEnemyAttackContext
{
    /// <summary>Fires a projectile from the attacker in <paramref name="direction"/> (normalized). Returns false if none could be fired.</summary>
    bool FireProjectile(Enemy attacker, Vector2 direction);

    /// <summary>Applies a melee hit to the player. Returns true if the damage landed (not blocked by invulnerability).</summary>
    bool MeleeHit(Enemy attacker, Player target);
}
