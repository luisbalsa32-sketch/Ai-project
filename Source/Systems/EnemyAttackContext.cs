using System;
using AIGame.AI;
using AIGame.Core.Enums;
using AIGame.Entities;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>Turns enemy attacks into game effects: projectiles go to the enemy projectile system, melee hits the player directly.</summary>
public sealed class EnemyAttackContext : IEnemyAttackContext
{
    private readonly EnemyProjectileSystem _projectiles;

    /// <summary>Creates the context firing into <paramref name="projectiles"/>.</summary>
    public EnemyAttackContext(EnemyProjectileSystem projectiles)
    {
        ArgumentNullException.ThrowIfNull(projectiles);
        _projectiles = projectiles;
    }

    /// <summary>
    /// Raised each time a behavior performs an attack (a melee swing, even into invulnerability, or a shot), before its
    /// effect. Visual hook only (attack animations): it never changes the attack, its timing or its damage.
    /// </summary>
    public event Action<Enemy, AttackKind>? OnAttackPerformed;

    public bool FireProjectile(Enemy attacker, Vector2 direction)
    {
        OnAttackPerformed?.Invoke(attacker, AttackKind.Ranged);
        return _projectiles.Spawn(attacker.Position, direction, attacker.Stats.Damage, attacker.Element);
    }

    // Enemy damage to the player is flat: no element modifier.
    public bool MeleeHit(Enemy attacker, Player target)
    {
        OnAttackPerformed?.Invoke(attacker, AttackKind.Melee);
        return target.TakeDamage(attacker.Stats.Damage);
    }
}
