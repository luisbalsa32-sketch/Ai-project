using System;
using System.Diagnostics;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;

namespace AIGame.Systems;

/// <summary>Resolves projectile hits: broad-phase via the grid, swept narrow-phase, pierce and elemental damage.</summary>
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

    private static void ApplyHit(Projectile projectile, IDamageable target)
    {
        float finalDamage = ComputeDamage(projectile.Damage, projectile.Element, target.Element);
        projectile.RegisterHit(target);
        target.TakeDamage(finalDamage);
        LogHit(projectile, target, finalDamage);
    }

    [Conditional("DEBUG")]
    private static void LogHit(Projectile projectile, IDamageable target, float finalDamage)
    {
        float multiplier = ElementRules.GetMultiplier(projectile.Element, target.Element);
        Debug.WriteLine(
            $"[Hit] {projectile.Element} -> {target.Element}: {projectile.Damage:0.##} x{multiplier:0.##} = {finalDamage:0.##}");
    }
}
