using System;
using AIGame.Core;
using AIGame.Entities;
using Microsoft.Xna.Framework;

namespace AIGame.AI;

/// <summary>Movement, distance and attack-timer helpers shared by the enemy behaviors.</summary>
public static class EnemyBehaviorHelpers
{
    private const float MinDirectionLength = 0.0001f;

    /// <summary>Centre-to-centre distance between the enemy and the player.</summary>
    public static float CenterDistance(Enemy enemy, Player player) => Vector2.Distance(enemy.Position, player.Position);

    /// <summary>Gap between the two colliders (negative when they overlap).</summary>
    public static float EdgeDistance(Enemy enemy, Player player) =>
        CenterDistance(enemy, player) - enemy.CollisionRadius - player.ColliderRadius;

    /// <summary>Normalized direction from <paramref name="from"/> to <paramref name="to"/>, or zero if they coincide.</summary>
    public static Vector2 DirectionTo(Vector2 from, Vector2 to)
    {
        Vector2 offset = to - from;
        float length = offset.Length();
        return length > MinDirectionLength ? offset / length : Vector2.Zero;
    }

    /// <summary>Moves the enemy along <paramref name="direction"/> at its speed, never further than <paramref name="maxDistance"/>.</summary>
    public static void Move(Enemy enemy, Vector2 direction, float maxDistance, float deltaTime)
    {
        if (maxDistance <= 0f || direction == Vector2.Zero)
        {
            return;
        }

        float step = MathF.Min(enemy.Stats.MoveSpeed * deltaTime, maxDistance);
        enemy.Position += direction * step;
    }

    /// <summary>
    /// Moves toward the player until the collider gap is a fraction of the melee range (from GameConfig).
    /// Returns the collider gap after moving.
    /// </summary>
    public static float ChaseToMeleeRange(Enemy enemy, Player player, float deltaTime)
    {
        float stopGap = enemy.Stats.MeleeRange * GameConfig.Enemies.MeleeApproachFraction;
        float gap = EdgeDistance(enemy, player);
        Move(enemy, DirectionTo(enemy.Position, player.Position), gap - stopGap, deltaTime);
        return EdgeDistance(enemy, player);
    }

    /// <summary>Counts the attack timer down.</summary>
    public static void TickAttackTimer(Enemy enemy, float deltaTime) => enemy.AttackTimer -= deltaTime;

    /// <summary>True when an attack is due.</summary>
    public static bool IsAttackReady(Enemy enemy) => enemy.Stats.AttacksPerSecond > 0f && enemy.AttackTimer <= 0f;

    /// <summary>Starts the next attack interval. The negative remainder carries over, so the rate is exact at any frame rate.</summary>
    public static void ConsumeAttack(Enemy enemy) => enemy.AttackTimer += 1f / enemy.Stats.AttacksPerSecond;

    /// <summary>
    /// Call after the attack loop: an attack that is ready but had no valid target waits at "ready" instead of
    /// building up, so there is never a burst when a target comes into range.
    /// </summary>
    public static void HoldReadyAttack(Enemy enemy)
    {
        if (enemy.AttackTimer < 0f)
        {
            enemy.AttackTimer = 0f;
        }
    }
}
