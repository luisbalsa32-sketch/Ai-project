using AIGame.Core;
using AIGame.Entities;
using Microsoft.Xna.Framework;

namespace AIGame.AI;

/// <summary>
/// Demon: chases the player. Each time its shared attack timer is ready it fires the long-range attack if that is
/// off cooldown and the player is in range (always preferred), otherwise it attacks in melee if the player is close.
/// </summary>
public sealed class MeleeRangedBehavior : IEnemyBehavior
{
    public void Update(Enemy enemy, Player player, IEnemyAttackContext attacks, float deltaTime)
    {
        EnemyBehaviorHelpers.TickAttackTimer(enemy, deltaTime);
        float gap = EnemyBehaviorHelpers.ChaseToMeleeRange(enemy, player, deltaTime);
        float centerDistance = EnemyBehaviorHelpers.CenterDistance(enemy, player);

        while (player.IsAlive && EnemyBehaviorHelpers.IsAttackReady(enemy))
        {
            if (enemy.RangedCooldownRemaining <= GameConfig.Enemies.TimerEpsilon
                && centerDistance <= enemy.Stats.RangedAttackRange)
            {
                Vector2 direction = EnemyBehaviorHelpers.DirectionTo(enemy.Position, player.Position);
                attacks.FireProjectile(enemy, direction);

                // Carry the attack timer's remainder so the cooldown stays aligned with the 1/s attack ticks
                // (otherwise a 3 s cooldown can slip by one frame and turn into 4 s).
                enemy.RangedCooldownRemaining = enemy.Stats.RangedAttackCooldown + enemy.AttackTimer;
            }
            else if (gap <= enemy.Stats.MeleeRange)
            {
                attacks.MeleeHit(enemy, player);
            }
            else
            {
                break;
            }

            EnemyBehaviorHelpers.ConsumeAttack(enemy);
        }

        EnemyBehaviorHelpers.HoldReadyAttack(enemy);
    }
}
