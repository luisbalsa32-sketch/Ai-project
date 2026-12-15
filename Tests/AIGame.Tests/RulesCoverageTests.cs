using AIGame.AI;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

/// <summary>Rule checks added in the polish step: run outcome, rates under uneven frame times, large-sample rolls.</summary>
public class RulesCoverageTests
{
    private const int LargeSample = 100_000;
    private const float RollTolerance = 0.01f;

    [Theory]
    [InlineData(true, false, 0, GameState.Playing)]
    [InlineData(true, false, 5, GameState.Playing)]
    [InlineData(true, true, 3, GameState.Playing)]
    [InlineData(true, true, 0, GameState.Victory)]
    [InlineData(false, true, 0, GameState.GameOver)]
    [InlineData(false, false, 12, GameState.GameOver)]
    public void RunOutcome_VictoryNeedsBossDeadAndFieldClear_AndPlayerDeathWins(
        bool playerAlive, bool bossDefeated, int enemiesAlive, GameState expected)
    {
        Assert.Equal(expected, RunOutcome.Evaluate(playerAlive, bossDefeated, enemiesAlive));
    }

    [Theory]
    [InlineData(0f, 30)]
    [InlineData(0f, 60)]
    [InlineData(0f, 144)]
    [InlineData(0f, 0)]
    [InlineData(0.25f, 30)]
    [InlineData(0.25f, 60)]
    [InlineData(0.25f, 144)]
    [InlineData(0.25f, 0)]
    public void AttackRate_Over10Seconds_MatchesTheRate_AtAnyFrameTiming(float fireRateBonus, int framesPerSecond)
    {
        var grid = new SpatialHashGrid(64f, 256, 32, 128);
        var projectiles = new ProjectileSystem(new CollisionSystem(grid, 32), GameConfig.Projectiles.PoolCapacity);
        var attack = new PlayerAttackSystem(projectiles, new CloneSystem(GameConfig.PowerUps.MaxStacksPerType));
        var player = new Player();
        player.Modifiers.FireRateBonus = fireRateBonus;

        // 0 fps means uneven frames: a repeating mix of 30, 144, 60 and 20 fps frames.
        float[] unevenFrames = { 1f / 30f, 1f / 144f, 1f / 60f, 0.05f, 1f / 144f };
        const float duration = 10f;
        float elapsed = 0f;
        int volleys = 0;
        int frame = 0;
        while (elapsed < duration)
        {
            float deltaTime = framesPerSecond > 0 ? 1f / framesPerSecond : unevenFrames[frame % unevenFrames.Length];
            volleys += attack.Update(player, deltaTime);
            elapsed += deltaTime;
            frame++;
        }

        // First shot is immediate, then one per 1 / rate seconds.
        float rate = player.Stats.AttacksPerSecond * (1f + fireRateBonus);
        int expected = (int)(duration * rate) + 1;
        Assert.InRange(volleys, expected - 1, expected + 1);
    }

    [Theory]
    [InlineData(400f)]
    [InlineData(80f)]
    public void Lethora_SettlesAtHerKeepDistance_AndShoots(float startDistance)
    {
        var player = new Player();
        var lethora = new Enemy(0, _ => { });
        lethora.Spawn(EnemyType.Lethora, Element.Arcane, player.Position + new Vector2(startDistance, 0f),
            GameConfig.Boss.Stats, groupId: -1);
        var behavior = new RangedKeepDistanceBehavior();
        var attacks = new FakeAttackContext();
        const float frame = 1f / 64f;

        for (int i = 0; i < 64 * 15; i++)
        {
            player.UpdateTimers(frame);
            lethora.UpdateTimers(frame);
            behavior.Update(lethora, player, attacks, frame);
        }

        // She stops repositioning once inside the arrival tolerance, and holds there (inside the keep band).
        Assert.Equal(GameConfig.Boss.Stats.KeepDistance, EnemyBehaviorHelpers.CenterDistance(lethora, player),
            GameConfig.Enemies.KeepDistanceArrivalTolerance);
        Assert.False(lethora.IsRepositioning);
        Assert.True(attacks.ProjectileCount > 0);
        Assert.Equal(0, attacks.MeleeCount);
    }

    [Fact]
    public void PhaseTimer_DoesNotAdvance_WithoutUpdate_OrWithZeroDelta()
    {
        var phases = new PhaseManager(new Player());
        phases.Update(10f, enemiesAlive: 3);
        float elapsed = phases.PhaseElapsed;

        // Paused: PlayingState is not updated, so the manager gets no Update at all, or a zero delta.
        phases.Update(0f, enemiesAlive: 3);

        Assert.Equal(elapsed, phases.PhaseElapsed);
        Assert.Equal(PhaseState.Running, phases.State);
    }

    [Fact]
    public void ObjectPool_DoesNotGrow_UnderRepeatedGetAndReturn_AndResetsItems()
    {
        int created = 0;
        int resets = 0;
        var pool = new ObjectPool<List<int>>(8, () => { created++; return new List<int>(); }, item => { item.Clear(); resets++; });
        var held = new List<int>[8];

        for (int round = 0; round < 1000; round++)
        {
            for (int i = 0; i < held.Length; i++)
            {
                held[i] = pool.Get()!;
                Assert.Empty(held[i]);
                held[i].Add(round);
            }

            Assert.Null(pool.Get());
            for (int i = 0; i < held.Length; i++)
            {
                pool.Return(held[i]);
            }
        }

        Assert.Equal(8, created);
        Assert.Equal(8 * 1000, resets);
        Assert.Equal(8, pool.Capacity);
    }

    [Theory]
    [InlineData(5, true)]
    [InlineData(7, true)]
    [InlineData(10, true)]
    [InlineData(12, false)]
    public void Group_WithOneSurvivor_IsActiveOnlyIfThatIsAtLeastTenPercent(int size, bool activeWithOneSurvivor)
    {
        var group = new EnemyGroup();
        group.Start(groupId: 1, size, PhaseId.Phase1);

        for (int i = 0; i < size - 1; i++)
        {
            Assert.True(group.IsActive);
            group.RegisterDeath();
        }

        Assert.Equal(activeWithOneSurvivor, group.IsActive);
        group.RegisterDeath();
        Assert.False(group.IsActive);
    }

    [Theory]
    [InlineData(PhaseId.Phase1, 0.85f, 0.15f, 0f)]
    [InlineData(PhaseId.Phase2, 0.50f, 0.40f, 0.10f)]
    [InlineData(PhaseId.Phase3, 0.20f, 0.50f, 0.30f)]
    [InlineData(PhaseId.Boss, 0.20f, 0.50f, 0.30f)]
    public void EnemyTypeRoll_Over100kRolls_MatchesThePhaseWeights(PhaseId phase, float orc, float demon, float dragon)
    {
        var random = new Random(7);
        PhaseDefinition definition = GameConfig.Phases.GetDefinition(phase);
        var counts = new int[GameConfig.Enemies.RegularTypeCount];

        for (int i = 0; i < LargeSample; i++)
        {
            counts[(int)GroupSpawner.RollEnemyType(definition, random)]++;
        }

        AssertShare(orc, counts[(int)EnemyType.Orc]);
        AssertShare(demon, counts[(int)EnemyType.Demon]);
        AssertShare(dragon, counts[(int)EnemyType.Dragon]);
        if (dragon == 0f)
        {
            Assert.Equal(0, counts[(int)EnemyType.Dragon]);
        }
    }

    [Fact]
    public void ElementRoll_Over100kRolls_IsAThirdEach()
    {
        var random = new Random(11);
        var counts = new int[3];

        for (int i = 0; i < LargeSample; i++)
        {
            counts[(int)ElementRules.RollRandom(random)]++;
        }

        for (int i = 0; i < counts.Length; i++)
        {
            AssertShare(1f / 3f, counts[i]);
        }
    }

    [Theory]
    [InlineData(PhaseId.Phase1, 0.20f)]
    [InlineData(PhaseId.Phase2, 0.30f)]
    [InlineData(PhaseId.Phase3, 0.40f)]
    [InlineData(PhaseId.Boss, 0.40f)]
    public void DropChance_PerPhase_MatchesTheDesign(PhaseId phase, float chance)
    {
        Assert.Equal(chance, GameConfig.Phases.GetDefinition(phase).DropChance);
    }

    private static void AssertShare(float expected, int count) =>
        Assert.InRange(count / (float)LargeSample, expected - RollTolerance, expected + RollTolerance);
}
