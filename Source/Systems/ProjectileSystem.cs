using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>Owns the projectile pool, moves active projectiles and hands them to the collision system.</summary>
public sealed class ProjectileSystem
{
    private readonly ObjectPool<Projectile> _pool;
    private readonly Projectile?[] _active;
    private readonly CollisionSystem _collision;
    private int _activeCount;

    /// <summary>Creates the system with a pre-warmed pool of <paramref name="capacity"/> projectiles.</summary>
    public ProjectileSystem(CollisionSystem collision, int capacity)
    {
        ArgumentNullException.ThrowIfNull(collision);

        _collision = collision;
        _pool = new ObjectPool<Projectile>(
            capacity, () => new Projectile(GameConfig.Player.ProjectileMaxPierce), projectile => projectile.Reset());
        _active = new Projectile?[capacity];
    }

    /// <summary>Projectiles currently in flight.</summary>
    public int ActiveCount => _activeCount;

    /// <summary>Active projectile at <paramref name="index"/> (0..ActiveCount-1), for drawing.</summary>
    public Projectile GetActive(int index) => _active[index]!;

    /// <summary>Fires a player projectile. Returns false (and fires nothing) if the pool is exhausted.</summary>
    public bool SpawnPlayerProjectile(Vector2 position, Vector2 direction, float damage, Element element)
    {
        Projectile? projectile = _pool.Get();
        if (projectile is null)
        {
            return false;
        }

        projectile.Launch(
            position,
            direction,
            GameConfig.Player.ProjectileSpeed,
            damage,
            element,
            GameConfig.Player.ProjectileRange,
            GameConfig.Player.ProjectileMaxPierce,
            GameConfig.Player.ProjectileColliderRadius);

        _active[_activeCount] = projectile;
        _activeCount++;
        return true;
    }

    /// <summary>Moves every projectile, resolves hits and returns spent projectiles to the pool.</summary>
    public void Update(float deltaTime)
    {
        // Backwards, so swap-removal only moves projectiles that were already processed.
        for (int i = _activeCount - 1; i >= 0; i--)
        {
            Projectile projectile = _active[i]!;
            float step = MathF.Min(projectile.Speed * deltaTime, projectile.MaxRange - projectile.TraveledDistance);
            projectile.Advance(step);
            _collision.ResolveProjectileHits(projectile);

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
        Projectile projectile = _active[index]!;
        _activeCount--;
        _active[index] = _active[_activeCount];
        _active[_activeCount] = null;
        _pool.Return(projectile);
    }
}
