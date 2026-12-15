using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Rendering.Animation;

namespace AIGame.Systems;

/// <summary>
/// Drives the animators of the player and the enemies from what the gameplay already does: movement (position change),
/// the player's volleys (Cast pulse) and the enemies' attacks (through <see cref="EnemyAttackContext.OnAttackPerformed"/>).
/// Visual only: it observes the gameplay and never changes it. Clones copy the player's animator when drawn.
/// </summary>
public sealed class CharacterAnimationSystem
{
    /// <summary>Creates the system and starts observing the enemy attacks.</summary>
    public CharacterAnimationSystem(EnemyAttackContext attacks)
    {
        ArgumentNullException.ThrowIfNull(attacks);
        attacks.OnAttackPerformed += OnAttackPerformed;
    }

    /// <summary>Call once per frame after the gameplay update, with the volleys the player fired this frame.</summary>
    public void Update(Player player, EnemySystem enemies, int volleysFired, float deltaTime)
    {
        player.Animator.UpdateFromPosition(AnimationClips.Mage, GameConfig.Animation.Mage, deltaTime, player.Position);
        if (volleysFired > 0)
        {
            player.Animator.Trigger(AnimationClips.Mage, AttackKind.Cast);
        }

        for (int i = 0; i < enemies.ActiveCount; i++)
        {
            Enemy enemy = enemies.GetActive(i);
            if (enemy.IsAlive)
            {
                enemy.Animator.UpdateFromPosition(
                    AnimationClips.GetEnemy(enemy.Type), GameConfig.Animation.GetEnemy(enemy.Type), deltaTime, enemy.Position);
            }
        }
    }

    // Melee swings and shots (the Demon's long-range attack included) play the Attack clip.
    private static void OnAttackPerformed(Enemy enemy, AttackKind kind) =>
        enemy.Animator.Trigger(AnimationClips.GetEnemy(enemy.Type), kind);
}
