using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>Owns the enemy projectile pool, moves active projectiles and checks them against the player.</summary>
public sealed class EnemyProjectileSystem
{
    private readonly ObjectPool<EnemyProjectile> _pool;
    private readonly EnemyProjectile?[] _active;
    private readonly CollisionSystem _collision;
    private int _activeCount;

    /// <summary>Creates the system with a pre-warmed pool of <paramref name="capacity"/> projectiles.</summary>
    public EnemyProjectileSystem(CollisionSystem collision, int capacity)
    {
        ArgumentNullException.ThrowIfNull(collision);

        _collision = collision;
        _pool = new ObjectPool<EnemyProjectile>(capacity, () => new EnemyProjectile(), projectile => projectile.Reset());
        _active = new EnemyProjectile?[capacity];
    }

    /// <summary>Projectiles currently in flight.</summary>
    public int ActiveCount => _activeCount;

    /// <summary>Active projectile at <paramref name="index"/> (0..ActiveCount-1), for drawing.</summary>
    public EnemyProjectile GetActive(int index) => _active[index]!;

    /// <summary>Fires an enemy projectile. Returns false if the pool is exhausted or the direction is zero.</summary>
    public bool Spawn(Vector2 position, Vector2 direction, float damage, Element element)
    {
        if (direction == Vector2.Zero)
        {
            return false;
        }

        EnemyProjectile? projectile = _pool.Get();
        if (projectile is null)
        {
            return false;
        }

        projectile.Launch(
            position,
            direction,
            GameConfig.Enemies.ProjectileSpeed,
            damage,
            element,
            GameConfig.Enemies.ProjectileRange,
            GameConfig.Enemies.ProjectileColliderRadius);

        _active[_activeCount] = projectile;
        _activeCount++;
        return true;
    }

    /// <summary>Moves every projectile, hits the player and returns spent projectiles to the pool.</summary>
    public void Update(Player player, float deltaTime)
    {
        for (int i = _activeCount - 1; i >= 0; i--)
        {
            EnemyProjectile projectile = _active[i]!;
            float step = MathF.Min(projectile.Speed * deltaTime, projectile.MaxRange - projectile.TraveledDistance);
            projectile.Advance(step);
            _collision.ResolveEnemyProjectileHit(projectile, player);

            if (projectile.IsSpent)
            {
                RemoveAt(i);
            }
        }
    }

    /// <summary>Returns every active projectile to the pool.</summary>
    public void Clear()
    {
        for (int i = _activeCount - 1; i >= 0; i--)
        {
            RemoveAt(i);
        }
    }

    private void RemoveAt(int index)
    {
        EnemyProjectile projectile = _active[index]!;
        _activeCount--;
        _active[index] = _active[_activeCount];
        _active[_activeCount] = null;
        _pool.Return(projectile);
    }
}
