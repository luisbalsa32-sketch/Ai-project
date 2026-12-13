using System;
using AIGame.Core;
using AIGame.Entities;
using Microsoft.Xna.Framework;

namespace AIGame.AI;

/// <summary>
/// Dragon (and later Lethora): ranged only. Moves closer when farther than keep-distance + tolerance, backs away
/// when closer than keep-distance - tolerance, holds otherwise, and shoots at its attack rate while in range.
/// </summary>
public sealed class RangedKeepDistanceBehavior : IEnemyBehavior
{
    public void Update(Enemy enemy, Player player, IEnemyAttackContext attacks, float deltaTime)
    {
        EnemyBehaviorHelpers.TickAttackTimer(enemy, deltaTime);
        KeepDistance(enemy, player, deltaTime);

        float centerDistance = EnemyBehaviorHelpers.CenterDistance(enemy, player);
        Vector2 direction = EnemyBehaviorHelpers.DirectionTo(enemy.Position, player.Position);
        bool canShoot = centerDistance <= enemy.Stats.RangedAttackRange && direction != Vector2.Zero;

        while (canShoot && player.IsAlive && EnemyBehaviorHelpers.IsAttackReady(enemy))
        {
            attacks.FireProjectile(enemy, direction);
            EnemyBehaviorHelpers.ConsumeAttack(enemy);
        }

        EnemyBehaviorHelpers.HoldReadyAttack(enemy);
    }

    private static void KeepDistance(Enemy enemy, Player player, float deltaTime)
    {
        float distance = EnemyBehaviorHelpers.CenterDistance(enemy, player);
        float keep = enemy.Stats.KeepDistance;

        // Leaving the tolerance band starts a correction that only ends at the exact keep-distance,
        // so the enemy does not jitter along the band edges.
        if (MathF.Abs(distance - keep) > enemy.Stats.KeepDistanceTolerance)
        {
            enemy.IsRepositioning = true;
        }

        if (!enemy.IsRepositioning)
        {
            return;
        }

        Vector2 toPlayer = EnemyBehaviorHelpers.DirectionTo(enemy.Position, player.Position);
        Vector2 direction = distance > keep ? toPlayer : -toPlayer;
        EnemyBehaviorHelpers.Move(enemy, direction, MathF.Abs(distance - keep), deltaTime);

        if (MathF.Abs(EnemyBehaviorHelpers.CenterDistance(enemy, player) - keep) <= GameConfig.Enemies.KeepDistanceArrivalTolerance)
        {
            enemy.IsRepositioning = false;
        }
    }
}
