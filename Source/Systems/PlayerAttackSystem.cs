using System;
using AIGame.Core;
using AIGame.Entities;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>Auto-fire: shoots toward the player's aim at the effective attack rate, as a fan when there are extra projectiles.</summary>
public sealed class PlayerAttackSystem
{
    private readonly ProjectileSystem _projectiles;
    private float _timeUntilNextShot;

    /// <summary>Creates the system firing into <paramref name="projectiles"/>.</summary>
    public PlayerAttackSystem(ProjectileSystem projectiles)
    {
        ArgumentNullException.ThrowIfNull(projectiles);
        _projectiles = projectiles;
    }

    /// <summary>Makes the next shot available immediately (start of a run).</summary>
    public void Reset() => _timeUntilNextShot = 0f;

    /// <summary>Advances the cooldown and fires every volley that is due. Returns how many volleys were fired.</summary>
    public int Update(Player player, float deltaTime)
    {
        float attacksPerSecond = player.Stats.AttacksPerSecond * (1f + player.Modifiers.FireRateBonus);
        if (attacksPerSecond <= 0f)
        {
            return 0;
        }

        float interval = 1f / attacksPerSecond;
        int volleys = 0;
        _timeUntilNextShot -= deltaTime;

        // The remainder carries over, so the rate stays exact at any frame rate.
        while (_timeUntilNextShot <= 0f)
        {
            FireVolley(player);
            _timeUntilNextShot += interval;
            volleys++;
        }

        return volleys;
    }

    private void FireVolley(Player player)
    {
        int projectileCount = 1 + Math.Max(0, player.Modifiers.ExtraProjectiles);
        float damage = player.Stats.BaseDamage * (1f + player.Modifiers.DamageBonus);
        float spread = MathHelper.ToRadians(GameConfig.PowerUps.ExtraProjectileSpreadDegrees);
        float firstAngle = -spread * (projectileCount - 1) * 0.5f;

        for (int i = 0; i < projectileCount; i++)
        {
            Vector2 direction = CollisionMath.Rotate(player.AimDirection, firstAngle + (i * spread));
            _projectiles.SpawnPlayerProjectile(player.Position, direction, damage, player.Element);
        }
    }
}
