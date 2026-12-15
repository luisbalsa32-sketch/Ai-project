using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class SummonTests
{
    private const float MinRadius = GameConfig.Boss.SummonRingMinRadius;
    private const float MaxRadius = GameConfig.Boss.SummonRingMaxRadius;
    private static readonly Vector2 FarAway = new(-100000f, -100000f);

    private static int Place(
        Vector2 center, Span<Vector2> result, Vector2 player, int seed = 7, float spacing = GameConfig.Boss.SummonMemberSpacing,
        float minPlayerDistance = GameConfig.Boss.SummonMinPlayerDistance, float minRadius = MinRadius, float maxRadius = MaxRadius) =>
        SummonPlacement.GetPositions(
            center, result.Length, minRadius, maxRadius, player, minPlayerDistance, spacing,
            GameConfig.Boss.SummonMaxAttempts, new Random(seed), result);

    // ---- SummonPlacement ----

    [Fact]
    public void Positions_AreInsideTheRing_OutsideTheCollider_AndFillTheRequestedCount()
    {
        var center = new Vector2(300f, -200f);
        var buffer = new Vector2[16];
        Array.Fill(buffer, new Vector2(float.NaN));

        SummonPlacement.GetPositions(
            center, 12, SummonPlacement.EffectiveMinRadius, SummonPlacement.EffectiveMaxRadius, FarAway,
            GameConfig.Boss.SummonMinPlayerDistance, GameConfig.Boss.SummonMemberSpacing, GameConfig.Boss.SummonMaxAttempts,
            new Random(11), buffer);

        float collider = GameConfig.Boss.Stats.ColliderRadius + GameConfig.Enemies.GetStats(EnemyType.Dragon).ColliderRadius;
        for (int i = 0; i < 12; i++)
        {
            float distance = Vector2.Distance(center, buffer[i]);
            Assert.InRange(distance, SummonPlacement.EffectiveMinRadius - 0.001f, SummonPlacement.EffectiveMaxRadius + 0.001f);
            Assert.True(distance >= collider);
        }

        Assert.True(float.IsNaN(buffer[12].X)); // only the requested count is written
        Assert.True(SummonPlacement.EffectiveMinRadius >= collider);
    }

    [Fact]
    public void Placement_IsDeterministic_ForASeed()
    {
        var a = new Vector2[12];
        var b = new Vector2[12];
        Place(Vector2.Zero, a, FarAway, seed: 5);
        Place(Vector2.Zero, b, FarAway, seed: 5);
        Assert.Equal(a, b);
    }

    [Fact]
    public void FarPlayer_RejectsNothing()
    {
        var buffer = new Vector2[12];
        Assert.Equal(0, Place(new Vector2(50f, 50f), buffer, FarAway, spacing: 0f));
    }

    [Fact]
    public void PlayerInsideTheRing_IsNeverCrowded_WhenAValidCandidateExists()
    {
        var center = new Vector2(1000f, 1000f);
        var player = center + new Vector2(60f, 0f);
        for (int seed = 0; seed < 20; seed++)
        {
            var buffer = new Vector2[12];
            Place(center, buffer, player, seed);
            foreach (Vector2 position in buffer)
            {
                Assert.True(Vector2.Distance(position, player) >= GameConfig.Boss.SummonMinPlayerDistance, $"seed {seed}");
            }
        }
    }

    [Fact]
    public void NoValidCandidate_StillTerminates_AndKeepsTheFarthest()
    {
        var buffer = new Vector2[12];
        int rejected = Place(Vector2.Zero, buffer, Vector2.Zero, minPlayerDistance: 1000f, minRadius: 40f, maxRadius: 41f);

        Assert.Equal(12 * GameConfig.Boss.SummonMaxAttempts, rejected);
        Assert.All(buffer, p => Assert.InRange(p.Length(), 39.99f, 41.01f));
    }

    [Fact]
    public void Distances_AreUniformOverTheRingArea()
    {
        var buffer = new Vector2[50];
        var random = new Random(3);
        double sum = 0;
        int samples = 0;
        for (int batch = 0; batch < 400; batch++)
        {
            SummonPlacement.GetPositions(Vector2.Zero, buffer.Length, MinRadius, MaxRadius, FarAway, 0f, 0f, 1, random, buffer);
            foreach (Vector2 p in buffer)
            {
                sum += p.Length();
                samples++;
            }
        }

        double mean = sum / samples;
        double r = MinRadius;
        double big = MaxRadius;
        double areaUniform = 2.0 / 3.0 * ((big * big * big) - (r * r * r)) / ((big * big) - (r * r)); // ~68.2
        double radiusUniform = (r + big) / 2.0; // 65
        Assert.InRange(mean, areaUniform - 0.6, areaUniform + 0.6);
        Assert.True(Math.Abs(mean - radiusUniform) > 2.0);
    }

    [Fact]
    public void Members_KeepTheirSpacing_WhenTheRingHasRoom()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            var buffer = new Vector2[12];
            Place(Vector2.Zero, buffer, FarAway, seed);
            for (int i = 0; i < buffer.Length; i++)
            {
                for (int j = 0; j < i; j++)
                {
                    Assert.True(Vector2.Distance(buffer[i], buffer[j]) >= GameConfig.Boss.SummonMemberSpacing, $"seed {seed}");
                }
            }
        }
    }

    // ---- BossController ----

    private static readonly Rectangle View = new(-320, -180, GameConfig.Display.VirtualWidth, GameConfig.Display.VirtualHeight);
    private const float Step = 0.25f;

    private sealed class Rig
    {
        public Rig()
        {
            var player = new Player();
            Phases = new PhaseManager(player);
            Enemies = new EnemySystem(GameConfig.MaxEnemies);
            Groups = new EnemyGroupTracker(Enemies, GameConfig.Spawning.MaxTrackedGroups);
            var random = new Random(77);
            Spawner = new GroupSpawner(Enemies, Groups, random);
            var pickups = new PickupSystem(new PowerUpSystem(player, Phases), GameConfig.Pickups.MaxPickups);
            Boss = new BossController(Phases, Enemies, Spawner, new DropSystem(Enemies, Phases, pickups, random));
            Boss.OnEnemySummoned += p => Summoned.Add(p);
        }

        public PhaseManager Phases { get; }

        public EnemySystem Enemies { get; }

        public EnemyGroupTracker Groups { get; }

        public GroupSpawner Spawner { get; }

        public BossController Boss { get; }

        public List<Vector2> Summoned { get; } = new();

        public Rectangle Camera { get; set; } = View;

        public Vector2 Player { get; set; } = FarAway;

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
            for (int i = 0; i < (int)MathF.Round(seconds / Step); i++)
            {
                Phases.Update(Step, Enemies.AliveCount);
                Boss.Update(Step, Camera, Player);
                Enemies.RemoveDead();
            }
        }

        public void KillRegulars(int spare = 0)
        {
            for (int i = 0; i < Enemies.ActiveCount; i++)
            {
                Enemy enemy = Enemies.GetActive(i);
                if (enemy.IsAlive && enemy.Type != EnemyType.Lethora && spare-- <= 0)
                {
                    enemy.TakeDamage(enemy.Hp);
                }
            }

            Enemies.RemoveDead();
        }

        public void AssertGroupAround(Vector2 center)
        {
            for (int i = 0; i < Enemies.ActiveCount; i++)
            {
                Enemy enemy = Enemies.GetActive(i);
                if (enemy.Type != EnemyType.Lethora)
                {
                    Assert.InRange(Vector2.Distance(center, enemy.Position), 0f, SummonPlacement.EffectiveMaxRadius + 0.01f);
                }
            }
        }
    }

    [Fact]
    public void FirstGroup_AppearsAroundLethora_WithEffectsForEachMember()
    {
        var rig = new Rig();
        rig.EnterBossPhase();
        rig.Run(Step);

        Assert.Equal(12, rig.Enemies.AliveCount - 1);
        rig.AssertGroupAround(rig.Boss.Boss!.Position);
        Assert.Equal(12, rig.Summoned.Count);
        Assert.Equal(AnimationState.Attack, rig.Boss.Boss.Animator.State);
        Assert.True(rig.Boss.AuraBoost > 0f);
    }

    [Fact]
    public void LaterGroup_UsesLethorasNewPosition_EvenWithTheCameraFarAway()
    {
        var rig = new Rig();
        rig.EnterBossPhase();
        rig.Run(Step);

        // Regression: she moved far from the camera; the old code spawned the group just outside the view.
        rig.Boss.Boss!.Position = new Vector2(1000f, 1000f);
        rig.Camera = new Rectangle(-5000, -5000, GameConfig.Display.VirtualWidth, GameConfig.Display.VirtualHeight);
        rig.Player = Vector2.Zero;
        rig.KillRegulars();
        rig.Run(GameConfig.Boss.SummonDelay + Step);

        Assert.Equal(2, rig.Boss.GroupsSummoned);
        Assert.Equal(12, rig.Enemies.AliveCount - 1);
        rig.AssertGroupAround(new Vector2(1000f, 1000f));
    }

    [Fact]
    public void SummonTimer_StillWaitsForTheWholeGroup()
    {
        var rig = new Rig();
        rig.EnterBossPhase();
        rig.Run(Step);

        rig.KillRegulars(spare: 1);
        rig.Run(GameConfig.Boss.SummonDelay * 2f);
        Assert.Equal(1, rig.Boss.GroupsSummoned);
        Assert.Null(rig.Boss.SummonTimeRemaining);
    }

    [Fact]
    public void GroupIds_AreSharedWithThePhaseSpawner()
    {
        var rig = new Rig();
        int phaseGroupId = rig.Spawner.SpawnGroup(
            GameConfig.Phases.GetDefinition(PhaseId.Phase1), PhaseId.Phase1, 3, View, "Test")!.GroupId; // group objects are pooled: keep the id
        rig.KillRegulars(); // the phase change waits for a clear field
        rig.EnterBossPhase();
        rig.Run(Step);

        Enemy member = rig.Enemies.GetActive(rig.Enemies.ActiveCount - 1);
        Assert.Equal(EnemyType.Lethora, rig.Enemies.GetActive(0).Type);
        Assert.Equal(phaseGroupId + 1, member.GroupId);
    }

    // ---- Grace window and fade-in ----

    private static (EnemySystem Enemies, EnemyAttackContext Attacks, Player Player) CreateField()
    {
        var enemies = new EnemySystem(GameConfig.MaxEnemies);
        var projectiles = new EnemyProjectileSystem(TestFactory.CreateCollision().Collision, 16);
        return (enemies, new EnemyAttackContext(projectiles), new Player());
    }

    [Fact]
    public void Grace_StopsMovementAndAttacks_ButNotDamage()
    {
        var (enemies, attacks, player) = CreateField();
        Enemy orc = enemies.Spawn(EnemyType.Orc, Element.Fire, player.Position + new Vector2(10f, 0f))!;
        orc.StartSummonEmergence(GameConfig.Boss.SummonGraceTime, GameConfig.Boss.SummonEmergeDuration);
        Vector2 start = orc.Position;
        float hp = player.Hp;

        Assert.Equal(0f, orc.EmergeAlpha);
        for (int i = 0; i < 20; i++)
        {
            enemies.Update(player, attacks, 1f / 60f); // 0.33 s
        }

        Assert.Equal(start, orc.Position);
        Assert.Equal(hp, player.Hp);
        Assert.Equal(1, enemies.AliveCount);
        orc.TakeDamage(10f);
        Assert.Equal(orc.MaxHp - 10f, orc.Hp);

        for (int i = 0; i < 20; i++)
        {
            enemies.Update(player, attacks, 1f / 60f); // past 0.5 s
        }

        Assert.False(orc.IsInSummonGrace);
        Assert.Equal(1f, orc.EmergeAlpha);
        Assert.True(player.Hp < hp); // attacks once the window is over
    }

    [Fact]
    public void Grace_CanStillDie()
    {
        var (enemies, _, _) = CreateField();
        Enemy orc = enemies.Spawn(EnemyType.Orc, Element.Fire, Vector2.Zero)!;
        orc.StartSummonEmergence(GameConfig.Boss.SummonGraceTime, GameConfig.Boss.SummonEmergeDuration);

        orc.TakeDamage(orc.Hp);

        Assert.False(orc.IsAlive);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void Grace_IsFrameRateIndependent(int fps)
    {
        var (enemies, attacks, player) = CreateField();
        Enemy orc = enemies.Spawn(EnemyType.Orc, Element.Fire, player.Position + new Vector2(200f, 0f))!;
        orc.StartSummonEmergence(GameConfig.Boss.SummonGraceTime, GameConfig.Boss.SummonEmergeDuration);

        for (int i = 0; i < fps; i++)
        {
            enemies.Update(player, attacks, 1f / fps); // 1 s: 0.5 s still, then 0.5 s walking
        }

        float walked = 200f - Vector2.Distance(player.Position, orc.Position);
        float expected = orc.Stats.MoveSpeed * (1f - GameConfig.Boss.SummonGraceTime);
        Assert.InRange(walked, expected - (orc.Stats.MoveSpeed / 30f) - 0.01f, expected + (orc.Stats.MoveSpeed / 30f) + 0.01f);
    }

    [Fact]
    public void ReusedEnemy_HasNoLeftoverGraceOrFade()
    {
        var enemies = new EnemySystem(2); // one regular slot plus the slot reserved for Lethora
        Enemy first = enemies.Spawn(EnemyType.Orc, Element.Fire, Vector2.Zero)!;
        first.StartSummonEmergence(5f, 5f);
        first.TakeDamage(first.Hp);
        enemies.RemoveDead();

        Enemy second = enemies.Spawn(EnemyType.Demon, Element.Arcane, Vector2.Zero)!;

        Assert.Same(first, second);
        Assert.False(second.IsInSummonGrace);
        Assert.Equal(0f, second.SummonGraceRemaining);
        Assert.Equal(1f, second.EmergeAlpha);
    }

    [Fact]
    public void PhaseSpawnerEnemies_HaveNoGraceOrFade()
    {
        var enemies = new EnemySystem(GameConfig.MaxEnemies);
        var groups = new EnemyGroupTracker(enemies, GameConfig.Spawning.MaxTrackedGroups);
        var spawner = new GroupSpawner(enemies, groups, new Random(1));
        spawner.SpawnGroup(GameConfig.Phases.GetDefinition(PhaseId.Phase3), PhaseId.Phase3, 10, View, "Test");

        Assert.Equal(10, enemies.AliveCount);
        for (int i = 0; i < enemies.ActiveCount; i++)
        {
            Assert.False(enemies.GetActive(i).IsInSummonGrace);
            Assert.Equal(1f, enemies.GetActive(i).EmergeAlpha);
        }
    }

    // ---- Summon effects ----

    [Fact]
    public void SummonEffects_RespectTheCap_AndRecycleTheOldest()
    {
        var effects = new SummonEffectSystem(3);
        SummonEffect first = effects.Spawn(new Vector2(1f, 0f));
        effects.Spawn(new Vector2(2f, 0f));
        effects.Spawn(new Vector2(3f, 0f));

        SummonEffect fourth = effects.Spawn(new Vector2(4f, 0f));

        Assert.Same(first, fourth);
        Assert.Equal(new Vector2(4f, 0f), fourth.Position);
        Assert.Equal(3, effects.ActiveCount);
        Assert.Equal(3, effects.Capacity);

        effects.Update(GameConfig.Boss.SummonEffectDuration + 0.01f);
        Assert.Equal(0, effects.ActiveCount);
    }

    [Fact]
    public void SummonEffects_DoNotGrow_AfterWarmUp()
    {
        var effects = new SummonEffectSystem(GameConfig.Boss.SummonEffectCap);
        for (int round = 0; round < 3; round++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < GameConfig.Boss.SummonEffectCap * 2; i++)
            {
                effects.Spawn(new Vector2(i, 0f));
            }

            effects.Update(1f / 60f);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.Equal(GameConfig.Boss.SummonEffectCap, effects.ActiveCount);
            if (round > 0)
            {
                Assert.Equal(0, allocated);
            }
        }
    }
}
