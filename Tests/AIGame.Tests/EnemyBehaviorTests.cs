using AIGame.AI;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class EnemyBehaviorTests
{
    // A power of two, so timers add up exactly and boundaries (t = 0.5, 1, 3 s) are hit on the right frame.
    private const float ExactFrame = 1f / 64f;

    private static Enemy CreateEnemy(EnemyType type, Vector2 position)
    {
        var enemy = new Enemy(0, _ => { });
        enemy.Spawn(type, Element.Fire, position, GameConfig.Enemies.GetStats(type), groupId: -1);
        return enemy;
    }

    private static void Run(IEnemyBehavior behavior, Enemy enemy, Player player, IEnemyAttackContext attacks, float seconds, float frame)
    {
        int frames = (int)MathF.Round(seconds / frame);
        for (int i = 0; i < frames; i++)
        {
            player.UpdateTimers(frame);
            enemy.UpdateTimers(frame);
            behavior.Update(enemy, player, attacks, frame);
        }
    }

    [Theory]
    [InlineData(30f)]
    [InlineData(60f)]
    [InlineData(144f)]
    public void Orc_InMelee_AttacksTwicePerSecond_AtAnyFrameRate(float fps)
    {
        var player = new Player();
        var orc = CreateEnemy(EnemyType.Orc, player.Position + new Vector2(20f, 0f));
        var attacks = new FakeAttackContext();

        Run(new MeleeChaseBehavior(), orc, player, attacks, 10f, 1f / fps);

        Assert.InRange(attacks.MeleeCount, 20, 21);
        Assert.Equal(0, attacks.ProjectileCount);
    }

    [Fact]
    public void Orc_ChasesUntilMeleeRange_AndDoesNotAttackFromFar()
    {
        var player = new Player();
        var orc = CreateEnemy(EnemyType.Orc, player.Position + new Vector2(300f, 0f));
        var attacks = new FakeAttackContext();
        var behavior = new MeleeChaseBehavior();

        Run(behavior, orc, player, attacks, 1f, ExactFrame);
        Assert.Equal(0, attacks.MeleeCount);
        Assert.Equal(300f - 90f, orc.Position.X, 0.01f);

        Run(behavior, orc, player, attacks, 5f, ExactFrame);
        Assert.True(attacks.MeleeCount > 0);
        Assert.True(EnemyBehaviorHelpers.EdgeDistance(orc, player) <= orc.Stats.MeleeRange);
        Assert.True(EnemyBehaviorHelpers.EdgeDistance(orc, player) > 0f, "The orc stops before touching the player.");
    }

    [Fact]
    public void Orc_WithRealPlayer_LandsTwoHitsPerSecond_ForSixtyDamageEach()
    {
        var player = new Player();
        var projectiles = new EnemyProjectileSystem(TestFactory.CreateCollision().Collision, 8);
        var context = new EnemyAttackContext(projectiles);
        var orc = CreateEnemy(EnemyType.Orc, player.Position + new Vector2(20f, 0f));

        // Attacks at t = 1/64, 0.5, 1.0, 1.5 and 2.0 s. The invulnerability (0.3 s) always ends before the next
        // attack, so every attack lands: exactly 2 hits per second.
        Assert.True(GameConfig.Player.InvulnerabilityDuration < 1f / GameConfig.Enemies.GetStats(EnemyType.Orc).AttacksPerSecond);
        Run(new MeleeChaseBehavior(), orc, player, context, 2f, ExactFrame);

        Assert.Equal(player.MaxHp - (5 * 60f), player.Hp);
    }

    [Theory]
    [InlineData(30f)]
    [InlineData(60f)]
    [InlineData(64f)]
    [InlineData(144f)]
    public void Demon_PrefersRangedWhenAvailable_EvenInMeleeRange_ThenMeleeUntilCooldownEnds(float fps)
    {
        var player = new Player();
        var demon = CreateEnemy(EnemyType.Demon, player.Position + new Vector2(20f, 0f));
        var attacks = new FakeAttackContext();

        // Attacks at t = 0, 1, 2, 3, 4, 5: the ranged one every 3 s, never slipping to 4 s.
        Run(new MeleeRangedBehavior(), demon, player, attacks, 5.5f, 1f / fps);

        Assert.Equal(new[] { 'R', 'M', 'M', 'R', 'M', 'M' }, attacks.Sequence);
    }

    [Fact]
    public void Demon_ShootsWithin180_AndKeepsChasing()
    {
        var player = new Player();
        var demon = CreateEnemy(EnemyType.Demon, player.Position + new Vector2(170f, 0f));
        var attacks = new FakeAttackContext();

        Run(new MeleeRangedBehavior(), demon, player, attacks, ExactFrame, ExactFrame);

        Assert.Equal(1, attacks.ProjectileCount);
        Assert.Equal(-Vector2.UnitX, attacks.LastProjectileDirection);
        Assert.True(demon.Position.X < 170f, "The demon keeps moving toward the player while shooting.");
    }

    [Fact]
    public void Demon_OutOfBothRanges_DoesNotAttack()
    {
        var player = new Player();
        var demon = CreateEnemy(EnemyType.Demon, player.Position + new Vector2(400f, 0f));
        var attacks = new FakeAttackContext();

        Run(new MeleeRangedBehavior(), demon, player, attacks, 1f, ExactFrame);

        Assert.Empty(attacks.Sequence);
    }

    [Theory]
    [InlineData(400f)]
    [InlineData(60f)]
    public void Dragon_SettlesAtKeepDistance(float startDistance)
    {
        var player = new Player();
        var dragon = CreateEnemy(EnemyType.Dragon, player.Position + new Vector2(startDistance, 0f));

        Run(new RangedKeepDistanceBehavior(), dragon, player, new FakeAttackContext(), 10f, ExactFrame);

        Assert.Equal(dragon.Stats.KeepDistance, EnemyBehaviorHelpers.CenterDistance(dragon, player), 0.5f);
        Assert.False(dragon.IsRepositioning);
    }

    [Fact]
    public void Dragon_BacksAway_WhenThePlayerApproaches()
    {
        var player = new Player();
        var dragon = CreateEnemy(EnemyType.Dragon, player.Position + new Vector2(200f, 0f));
        var behavior = new RangedKeepDistanceBehavior();

        player.Position += new Vector2(40f, 0f);
        Run(behavior, dragon, player, new FakeAttackContext(), ExactFrame, ExactFrame);

        Assert.True(dragon.Position.X > 200f, "The dragon backs away when the player gets too close.");
    }

    [Fact]
    public void Dragon_InsideTolerance_HoldsPosition_AndShootsOncePerSecond()
    {
        var player = new Player();
        Vector2 start = player.Position + new Vector2(215f, 0f);
        var dragon = CreateEnemy(EnemyType.Dragon, start);
        var attacks = new FakeAttackContext();

        // Shots at t = 0, 1, 2, 3, 4.
        Run(new RangedKeepDistanceBehavior(), dragon, player, attacks, 4.5f, ExactFrame);

        Assert.Equal(start, dragon.Position);
        Assert.Equal(5, attacks.ProjectileCount);
        Assert.Equal(0, attacks.MeleeCount);
    }
}
