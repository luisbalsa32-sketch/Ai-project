using AIGame.Entities;

namespace AIGame.AI;

/// <summary>Orc: runs straight at the player and attacks in melee at its attack rate while in range.</summary>
public sealed class MeleeChaseBehavior : IEnemyBehavior
{
    public void Update(Enemy enemy, Player player, IEnemyAttackContext attacks, float deltaTime)
    {
        EnemyBehaviorHelpers.TickAttackTimer(enemy, deltaTime);
        float gap = EnemyBehaviorHelpers.ChaseToMeleeRange(enemy, player, deltaTime);
        bool inMeleeRange = gap <= enemy.Stats.MeleeRange;

        while (inMeleeRange && player.IsAlive && EnemyBehaviorHelpers.IsAttackReady(enemy))
        {
            attacks.MeleeHit(enemy, player);
            EnemyBehaviorHelpers.ConsumeAttack(enemy);
        }

        EnemyBehaviorHelpers.HoldReadyAttack(enemy);
    }
}
