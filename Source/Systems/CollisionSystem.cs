using System;
using System.Diagnostics;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>
/// Resolves collisions: player projectiles vs enemies (broad-phase via the grid, swept narrow-phase, pierce and
/// elemental damage), enemy projectiles vs the player (swept, flat damage) and the soft separation between enemies.
/// </summary>
public sealed class CollisionSystem
{
    private readonly SpatialHashGrid _grid;
    private readonly IDamageable[] _candidates;
    private readonly ProjectileHit[] _hits;

    /// <summary>Creates the system over a grid that the caller rebuilds every frame.</summary>
    public CollisionSystem(SpatialHashGrid grid, int maxCandidatesPerQuery)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCandidatesPerQuery);

        _grid = grid;
        _candidates = new IDamageable[maxCandidatesPerQuery];
        _hits = new ProjectileHit[maxCandidatesPerQuery];
    }

    /// <summary>Raised for each player-projectile hit, with the target's position and the projectile's element.</summary>
    public event Action<Vector2, Element>? OnEnemyHit;

    /// <summary>Pickup collection test: the pickup circle overlaps the player circle.</summary>
    public static bool IsPickupTouchingPlayer(Pickup pickup, Player player) =>
        CollisionMath.CirclesOverlap(pickup.Position, pickup.CollisionRadius, player.Position, player.ColliderRadius);

    /// <summary>Final damage of a hit: base damage times the element multiplier.</summary>
    public static float ComputeDamage(float baseDamage, Element attacker, Element target) =>
        baseDamage * ElementRules.GetMultiplier(attacker, target);

    /// <summary>
    /// Tests the projectile's last step (previous -> current position) against the grid and damages the targets it
    /// crossed, nearest first, until its pierce runs out. Each target is hit at most once per projectile.
    /// </summary>
    public void ResolveProjectileHits(Projectile projectile)
    {
        if (projectile.RemainingPierce <= 0)
        {
            return;
        }

        int candidateCount = _grid.QuerySegment(
            projectile.PreviousPosition, projectile.Position, projectile.CollisionRadius, _candidates);
        int hitCount = CollectHitsSortedByDistance(projectile, candidateCount);

        for (int i = 0; i < hitCount && projectile.RemainingPierce > 0; i++)
        {
            ApplyHit(projectile, _hits[i].Target);
        }

        Array.Clear(_candidates, 0, candidateCount);
        Array.Clear(_hits, 0, hitCount);
    }

    /// <summary>
    /// Swept test of an enemy projectile's last step against the player. On contact the projectile is used up and the
    /// player takes its flat damage (ignored while invulnerable). Returns true if the projectile touched the player.
    /// </summary>
    public bool ResolveEnemyProjectileHit(EnemyProjectile projectile, Player player)
    {
        if (projectile.HasHit || !player.IsAlive)
        {
            return false;
        }

        float combinedRadius = player.ColliderRadius + projectile.CollisionRadius;
        if (!CollisionMath.SegmentIntersectsCircle(
                projectile.PreviousPosition, projectile.Position, player.Position, combinedRadius, out _))
        {
            return false;
        }

        projectile.RegisterHit();
        player.TakeDamage(projectile.Damage);
        return true;
    }

    /// <summary>
    /// Soft push-apart of overlapping enemies so they never sit on the same pixel. Uses the grid (rebuilt by the
    /// caller after enemies moved) for neighbours; each overlapping pair is moved apart a fraction per second.
    /// </summary>
    public void SeparateEnemies(EnemySystem enemies, float deltaTime)
    {
        float response = MathF.Min(1f, GameConfig.Enemies.SeparationStrength * deltaTime);
        if (response <= 0f)
        {
            return;
        }

        for (int i = 0; i < enemies.ActiveCount; i++)
        {
            Enemy enemy = enemies.GetActive(i);
            if (enemy.IsAlive)
            {
                enemy.Position += ComputeSeparationPush(enemy) * response;
            }
        }
    }

    private Vector2 ComputeSeparationPush(Enemy enemy)
    {
        float padding = enemy.CollisionRadius + GameConfig.Enemies.MaxColliderRadius;
        int candidateCount = _grid.QuerySegment(enemy.Position, enemy.Position, padding, _candidates);
        Vector2 push = Vector2.Zero;

        for (int i = 0; i < candidateCount; i++)
        {
            if (_candidates[i] is not Enemy other || ReferenceEquals(other, enemy) || !other.IsAlive)
            {
                continue;
            }

            Vector2 offset = enemy.Position - other.Position;
            float minDistance = enemy.CollisionRadius + other.CollisionRadius;
            float distanceSquared = offset.LengthSquared();
            if (distanceSquared >= minDistance * minDistance)
            {
                continue;
            }

            float distance = MathF.Sqrt(distanceSquared);
            Vector2 direction = distance > float.Epsilon ? offset / distance : CoincidentDirection(enemy, other);

            // Each enemy of the pair removes half of the overlap.
            push += direction * ((minDistance - distance) * 0.5f);
        }

        Array.Clear(_candidates, 0, candidateCount);
        return push;
    }

    /// <summary>Deterministic, opposite directions for two enemies standing on exactly the same point.</summary>
    private static Vector2 CoincidentDirection(Enemy enemy, Enemy other)
    {
        float angle = Math.Min(enemy.Id, other.Id) * GameConfig.Enemies.CoincidentSeparationAngleStep;
        var direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        return enemy.Id < other.Id ? direction : -direction;
    }

    private int CollectHitsSortedByDistance(Projectile projectile, int candidateCount)
    {
        int hitCount = 0;
        for (int i = 0; i < candidateCount; i++)
        {
            IDamageable target = _candidates[i];
            if (!target.IsAlive || projectile.HasHit(target))
            {
                continue;
            }

            float combinedRadius = target.CollisionRadius + projectile.CollisionRadius;
            if (CollisionMath.SegmentIntersectsCircle(
                    projectile.PreviousPosition, projectile.Position, target.Position, combinedRadius, out float t))
            {
                InsertSorted(new ProjectileHit(t, target), hitCount);
                hitCount++;
            }
        }

        return hitCount;
    }

    private void InsertSorted(ProjectileHit hit, int count)
    {
        int index = count;
        while (index > 0 && _hits[index - 1].T > hit.T)
        {
            _hits[index] = _hits[index - 1];
            index--;
        }

        _hits[index] = hit;
    }

    private void ApplyHit(Projectile projectile, IDamageable target)
    {
        float finalDamage = ComputeDamage(projectile.Damage, projectile.Element, target.Element);
        projectile.RegisterHit(target);
        target.TakeDamage(finalDamage);
        OnEnemyHit?.Invoke(target.Position, projectile.Element);
        LogHit(projectile, target, finalDamage);
    }

    // Very frequent, so it only formats a line when the hit log is switched on.
    [Conditional("DEBUG")]
    private static void LogHit(Projectile projectile, IDamageable target, float finalDamage)
    {
        if (!DebugLog.VerboseEnabled)
        {
            return;
        }

        float multiplier = ElementRules.GetMultiplier(projectile.Element, target.Element);
        DebugLog.Write(
            $"[Hit] {projectile.Element} -> {target.Element}: {projectile.Damage:0.##} x{multiplier:0.##} = {finalDamage:0.##}");
    }
}
