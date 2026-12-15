using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class BossControllerTests
{
    // A power of two, so timers add up exactly.
    private const float Step = 0.25f;

    private static readonly Rectangle View = new(-320, -180, GameConfig.Display.VirtualWidth, GameConfig.Display.VirtualHeight);

    private sealed class Rig
    {
        public Rig(int seed = 2024)
        {
            var player = new Player();
            Phases = new PhaseManager(player);
            Enemies = new EnemySystem(GameConfig.MaxEnemies);
            var groups = new EnemyGroupTracker(Enemies, GameConfig.Spawning.MaxTrackedGroups);
            var random = new Random(seed);
            Pickups = new PickupSystem(new PowerUpSystem(player, Phases), GameConfig.Pickups.MaxPickups);
            Drops = new DropSystem(Enemies, Phases, Pickups, random);
            Boss = new BossController(Phases, Enemies, new GroupSpawner(Enemies, groups, random), Drops);
        }

        public PhaseManager Phases { get; }

        public EnemySystem Enemies { get; }

        public PickupSystem Pickups { get; }

        public DropSystem Drops { get; }

        public BossController Boss { get; }

        /// <summary>Where the player stands for the summon placement (far from the boss by default).</summary>
        public Vector2 PlayerPosition { get; set; }

        public void EnterBossPhase()
        {
            while (Phases.CurrentPhase != PhaseId.Boss)
            {
                Phases.SkipToWaitingForClear();
                Phases.Update(0f, Enemies.AliveCount);
            }
        }

        public void Run(float seconds)
        {
            int steps = (int)MathF.Round(seconds / Step);
            for (int i = 0; i < steps; i++)
            {
                Phases.Update(Step, Enemies.AliveCount);
                Boss.Update(Step, View, PlayerPosition);
                Enemies.RemoveDead();
            }
        }

        public int RegularAlive => Enemies.AliveCount - (Boss.IsBossAlive ? 1 : 0);

        // Kills every living regular enemy except the first <paramref name="spare"/>.
        public void KillRegulars(int spare = 0)
        {
            for (int i = 0; i < Enemies.ActiveCount; i++)
            {
                Enemy enemy = Enemies.GetActive(i);
                if (!enemy.IsAlive || enemy.Type == EnemyType.Lethora)
                {
                    continue;
                }

                if (spare > 0)
                {
                    spare--;
                    continue;
                }

                enemy.TakeDamage(enemy.Hp);
            }
        }
    }

    private static bool IsOutside(Vector2 position, Rectangle view) =>
        position.X < view.Left || position.X > view.Right || position.Y < view.Top || position.Y > view.Bottom;

    [Fact]
    public void BossPhaseStart_SpawnsLethoraOutsideTheView_AndAGroupOf12AroundHer()
    {
        var rig = new Rig();
        rig.EnterBossPhase();

        rig.Run(Step);

        Assert.True(rig.Boss.IsBossAlive);
        Assert.Equal(1, rig.Boss.GroupsSummoned);
        Assert.Equal(12, rig.RegularAlive);
        Assert.Equal(12, rig.Boss.CurrentGroupOriginalSize);
        Enemy boss = rig.Boss.Boss!;
        Assert.True(IsOutside(boss.Position, View));
        for (int i = 0; i < rig.Enemies.ActiveCount; i++)
        {
            Enemy enemy = rig.Enemies.GetActive(i);
            if (enemy != boss)
            {
                float distance = Vector2.Distance(boss.Position, enemy.Position);
                Assert.InRange(distance, SummonPlacement.EffectiveMinRadius - 0.01f, SummonPlacement.EffectiveMaxRadius + 0.01f);
            }
        }
    }

    [Fact]
    public void NothingSpawns_BeforeTheBossPhase()
    {
        var rig = new Rig();

        rig.Run(10f);

        Assert.False(rig.Boss.IsBossAlive);
        Assert.Equal(0, rig.Enemies.AliveCount);
    }

    [Fact]
    public void NextGroup_OnlyAfterTheWholeGroupIsDead_ThenExactlyAfterTheSummonDelay()
    {
        var rig = new Rig();
        rig.EnterBossPhase();
        rig.Run(Step);

        rig.KillRegulars(spare: 1);
        rig.Run(30f);
        Assert.Equal(1, rig.Boss.GroupsSummoned);
        Assert.Null(rig.Boss.SummonTimeRemaining);
        Assert.Equal(1, rig.Boss.CurrentGroupAlive);

        rig.KillRegulars();
        Assert.Equal(GameConfig.Boss.SummonDelay, rig.Boss.SummonTimeRemaining);

        rig.Run(GameConfig.Boss.SummonDelay - Step);
        Assert.Equal(1, rig.Boss.GroupsSummoned);
        Assert.Equal(Step, rig.Boss.SummonTimeRemaining);

        rig.Run(Step);
        Assert.Equal(2, rig.Boss.GroupsSummoned);
        Assert.Equal(12, rig.RegularAlive);
        Assert.Null(rig.Boss.SummonTimeRemaining);
    }

    [Fact]
    public void SummonTimer_OnlyAdvancesThroughUpdate()
    {
        var rig = new Rig();
        rig.EnterBossPhase();
        rig.Run(Step);
        rig.KillRegulars();

        rig.Run(2f);

        // No Update calls while paused: the timer keeps its value.
        Assert.Equal(GameConfig.Boss.SummonDelay - 2f, rig.Boss.SummonTimeRemaining);
        Assert.Equal(GameConfig.Boss.SummonDelay - 2f, rig.Boss.SummonTimeRemaining);
    }

    [Fact]
    public void BossDeath_CancelsTheTimer_DropsExactlyOnce_AndStopsSummoning()
    {
        var rig = new Rig();
        rig.EnterBossPhase();
        rig.Run(Step);
        rig.KillRegulars();
        rig.Run(1f);
        rig.Pickups.Clear();

        // Even with a 100% normal drop chance she drops only her guaranteed drop.
        rig.Drops.AlwaysDrop = true;
        Enemy boss = rig.Boss.Boss!;
        Vector2 position = boss.Position;
        boss.TakeDamage(boss.Hp);

        Assert.False(rig.Boss.IsBossAlive);
        Assert.True(rig.Boss.IsBossDefeated);
        Assert.Null(rig.Boss.SummonTimeRemaining);
        Assert.Equal(1, rig.Pickups.ActiveCount);
        Assert.Equal(position, rig.Pickups.GetActive(0).Position);

        rig.Run(30f);
        Assert.Equal(1, rig.Boss.GroupsSummoned);
        Assert.Equal(0, rig.Enemies.AliveCount);
    }

    [Fact]
    public void BossDeath_LeavesTheRemainingEnemiesAlive()
    {
        var rig = new Rig();
        rig.EnterBossPhase();
        rig.Run(Step);

        Enemy boss = rig.Boss.Boss!;
        boss.TakeDamage(boss.Hp);
        rig.Run(Step);

        // Victory needs both: she is dead, but the field is not clear yet.
        Assert.True(rig.Boss.IsBossDefeated);
        Assert.Equal(12, rig.Enemies.AliveCount);

        rig.KillRegulars();
        Assert.Equal(0, rig.Enemies.AliveCount);
    }

    [Fact]
    public void FullCap_LethoraStillSpawns_AndTheGroupWaitsForRoom()
    {
        var rig = new Rig();
        int regularCap = GameConfig.MaxEnemies - GameConfig.Enemies.ReservedBossSlots;
        rig.EnterBossPhase();
        for (int i = 0; i < regularCap; i++)
        {
            rig.Enemies.Spawn(EnemyType.Orc, Element.Arcane, new Vector2(i, 0f));
        }

        rig.Run(1f);
        Assert.True(rig.Boss.IsBossAlive);
        Assert.Equal(0, rig.Boss.GroupsSummoned);
        Assert.Equal(GameConfig.MaxEnemies, rig.Enemies.AliveCount);

        // Three slots free up at the end of the frame; the pending group spawns with what fits.
        rig.Enemies.GetActive(0).TakeDamage(100000f);
        rig.Enemies.GetActive(1).TakeDamage(100000f);
        rig.Enemies.GetActive(2).TakeDamage(100000f);
        rig.Run(2 * Step);

        Assert.Equal(1, rig.Boss.GroupsSummoned);
        Assert.Equal(3, rig.Boss.CurrentGroupOriginalSize);
        Assert.Equal(GameConfig.MaxEnemies, rig.Enemies.AliveCount);
    }

    [Theory]
    [InlineData(Element.Fire, 1.5f)]
    [InlineData(Element.Lightning, 0.5f)]
    [InlineData(Element.Arcane, 1.0f)]
    public void PlayerDamage_UsesTheElementMultiplier_AgainstArcaneLethora(Element attacker, float multiplier)
    {
        var enemies = new EnemySystem(4);
        Enemy boss = enemies.SpawnBoss(Vector2.Zero)!;

        boss.TakeDamage(CollisionSystem.ComputeDamage(100f, attacker, boss.Element));

        Assert.Equal(GameConfig.Boss.Stats.MaxHp - (100f * multiplier), boss.Hp, 0.01f);
    }

    [Fact]
    public void SetHpFraction_SetsTenPercent_WithoutKilling()
    {
        var enemies = new EnemySystem(4);
        Enemy boss = enemies.SpawnBoss(Vector2.Zero)!;

        boss.SetHpFraction(GameConfig.Boss.DebugHpFraction);

        Assert.Equal(GameConfig.Boss.Stats.MaxHp * 0.1f, boss.Hp, 0.01f);
        Assert.True(boss.IsAlive);
    }

    [Fact]
    public void Reset_ForgetsTheEncounter()
    {
        var rig = new Rig();
        rig.EnterBossPhase();
        rig.Run(Step);
        Enemy boss = rig.Boss.Boss!;
        boss.TakeDamage(boss.Hp);

        rig.Boss.Reset();

        Assert.False(rig.Boss.IsBossAlive);
        Assert.False(rig.Boss.IsBossDefeated);
        Assert.Equal(0, rig.Boss.GroupsSummoned);
        Assert.Null(rig.Boss.SummonTimeRemaining);
    }
}
