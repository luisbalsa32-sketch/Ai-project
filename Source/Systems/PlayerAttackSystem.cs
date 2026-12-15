using System;
using AIGame.Core;
using AIGame.Entities;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>
/// Auto-fire: shoots toward the player's aim at the effective attack rate, as a fan when there are extra projectiles.
/// Every clone fires the same fan at the same moment, from its own position, centred on its own slot direction
/// (CloneSlots), computed from the current aim, never from the clone's smoothed position.
/// </summary>
public sealed class PlayerAttackSystem
{
    private readonly ProjectileSystem _projectiles;
    private readonly CloneSystem _clones;
    private float _timeUntilNextShot;

    /// <summary>Creates the system firing into <paramref name="projectiles"/>, for the player and its <paramref name="clones"/>.</summary>
    public PlayerAttackSystem(ProjectileSystem projectiles, CloneSystem clones)
    {
        ArgumentNullException.ThrowIfNull(projectiles);
        ArgumentNullException.ThrowIfNull(clones);
        _projectiles = projectiles;
        _clones = clones;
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

    // The element is read here, at the moment of firing, so a type-change applies to the very next shot.
    private void FireVolley(Player player)
    {
        int projectileCount = 1 + Math.Max(0, player.Modifiers.ExtraProjectiles);
        float damage = player.Stats.BaseDamage * (1f + player.Modifiers.DamageBonus);
        FireFan(player.Position, player.AimDirection, projectileCount, damage, player);

        if (_clones.ActiveCount == 0)
        {
            return;
        }

        float cloneDamage = damage * GameConfig.PowerUps.CloneDamageMultiplier;

        for (int i = 0; i < _clones.ActiveCount; i++)
        {
            Vector2 direction = CloneSlots.GetDirection(player.AimDirection, i);
            FireFan(_clones.GetActive(i).Position, direction, projectileCount, cloneDamage, player);
        }
    }

    // Fan centred on the direction, with the configured angle between neighbours.
    private void FireFan(Vector2 origin, Vector2 centerDirection, int projectileCount, float damage, Player player)
    {
        float spread = MathHelper.ToRadians(GameConfig.PowerUps.ExtraProjectileSpreadDegrees);
        float firstAngle = -spread * (projectileCount - 1) * 0.5f;

        for (int i = 0; i < projectileCount; i++)
        {
            Vector2 direction = CollisionMath.Rotate(centerDirection, firstAngle + (i * spread));
            _projectiles.SpawnPlayerProjectile(origin, direction, damage, player.Element);
        }
    }
}
