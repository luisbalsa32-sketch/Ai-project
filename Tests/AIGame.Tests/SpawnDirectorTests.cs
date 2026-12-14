using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class SpawnDirectorTests
{
    private const float Step = 0.25f;

    private static readonly Rectangle View = new(-320, -180, GameConfig.Display.VirtualWidth, GameConfig.Display.VirtualHeight);

    private sealed class Rig
    {
        public Rig(int seed = 1234)
        {
            Player = new Player();
            Phases = new PhaseManager(Player);
            Enemies = new EnemySystem(GameConfig.MaxEnemies);
            Groups = new EnemyGroupTracker(Enemies, GameConfig.Spawning.MaxTrackedGroups);
            Director = new SpawnDirector(Phases, Groups, new GroupSpawner(Enemies, Groups, new Random(seed)));
        }

        public Player Player { get; }

        public PhaseManager Phases { get; }

        public EnemySystem Enemies { get; }

        public EnemyGroupTracker Groups { get; }

        public SpawnDirector Director { get; }

        public int SpawnedGroups { get; private set; }

        public void Run(float seconds)
        {
            int steps = (int)MathF.Round(seconds / Step);
            for (int i = 0; i < steps; i++)
            {
                Phases.Update(Step, Enemies.AliveCount);
                if (Director.Update(Step, View))
                {
                    SpawnedGroups++;
                }

                Enemies.RemoveDead();
            }
        }

        public void KillGroup(int groupId)
        {
            for (int i = 0; i < Enemies.ActiveCount; i++)
            {
                Enemy enemy = Enemies.GetActive(i);
                if (enemy.IsAlive && enemy.GroupId == groupId)
                {
                    enemy.TakeDamage(enemy.Hp);
                }
            }

            Enemies.RemoveDead();
        }
    }

    [Fact]
    public void Phase1_FirstGroupSpawnsImmediately_WithFiveEnemies_ThenEveryEightSeconds()
    {
        var rig = new Rig();

        rig.Run(Step);
        Assert.Equal(1, rig.SpawnedGroups);
        Assert.Equal(5, rig.Enemies.AliveCount);

        rig.Run(7.5f);
        Assert.Equal(1, rig.SpawnedGroups);

        rig.Run(0.5f);
        Assert.Equal(2, rig.SpawnedGroups);
        Assert.Equal(10, rig.Enemies.AliveCount);
    }

    [Fact]
    public void NeverMoreThanThreeActiveGroups_WhenNothingDies()
    {
        var rig = new Rig();

        rig.Run(100f);

        Assert.Equal(GameConfig.Spawning.MaxActiveGroups, rig.Groups.ActiveCount);
        Assert.Equal(GameConfig.Spawning.MaxActiveGroups, rig.SpawnedGroups);
    }

    [Fact]
    public void BlockedGroup_SpawnsAsSoonAsASlotFreesUp()
    {
        var rig = new Rig();
        rig.Run(30f);
        Assert.Equal(3, rig.SpawnedGroups);

        rig.KillGroup(rig.Groups.GetTracked(0).GroupId);
        rig.Run(Step);

        Assert.Equal(4, rig.SpawnedGroups);
        Assert.Equal(3, rig.Groups.ActiveCount);
    }

    [Fact]
    public void InactiveGroupWithSurvivors_FreesASlot()
    {
        var rig = new Rig();
        EnemyGroup big = rig.Groups.CreateGroup(12, PhaseId.Phase1)!;
        for (int i = 0; i < 12; i++)
        {
            rig.Enemies.Spawn(EnemyType.Orc, Element.Arcane, new Vector2(1000f, 0f), big.GroupId);
        }

        rig.Run(30f);
        Assert.Equal(2, rig.SpawnedGroups);

        for (int i = 0, killed = 0; i < rig.Enemies.ActiveCount && killed < 11; i++)
        {
            Enemy enemy = rig.Enemies.GetActive(i);
            if (enemy.GroupId == big.GroupId)
            {
                enemy.TakeDamage(enemy.Hp);
                killed++;
            }
        }

        rig.Run(Step);

        Assert.Equal(3, rig.SpawnedGroups);
        Assert.Equal(1, big.AliveCount);
    }

    [Fact]
    public void Phase1_NeverSpawnsDragons_AndGroupsAppearOutsideTheView()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            var rig = new Rig(seed);
            rig.Run(20f);

            for (int i = 0; i < rig.Enemies.ActiveCount; i++)
            {
                Enemy enemy = rig.Enemies.GetActive(i);
                Assert.NotEqual(EnemyType.Dragon, enemy.Type);
                Assert.False(View.Contains(enemy.Position), $"Enemy spawned inside the view at {enemy.Position}.");
            }
        }
    }

    [Fact]
    public void GroupSizes_FollowIntensity_InEachPhase()
    {
        var rig = new Rig();
        int[] expected = { 5, 7, 10 };

        for (int phase = 0; phase < expected.Length; phase++)
        {
            rig.Run(Step);
            Assert.Equal(expected[phase], rig.Groups.GetTracked(0).OriginalSize);

            rig.Phases.SkipToWaitingForClear();
            rig.Enemies.KillAll();
            rig.Run(Step);
        }

        Assert.Equal(PhaseId.Boss, rig.Phases.CurrentPhase);
    }

    [Fact]
    public void NoSpawning_WhileWaitingForClear_OrInBossPhase()
    {
        var rig = new Rig();
        rig.Phases.SkipToWaitingForClear();
        rig.Enemies.Spawn(EnemyType.Orc, Element.Arcane, Vector2.Zero);

        rig.Run(30f);
        Assert.Equal(0, rig.SpawnedGroups);

        while (rig.Phases.CurrentPhase != PhaseId.Boss)
        {
            rig.Phases.SkipToWaitingForClear();
            rig.Enemies.KillAll();
            rig.Run(Step);
        }

        int spawnedBeforeBoss = rig.SpawnedGroups;

        rig.Run(60f);
        Assert.Equal(spawnedBeforeBoss, rig.SpawnedGroups);
        Assert.Equal(0, rig.Enemies.AliveCount);
    }

    [Fact]
    public void EnemyCap_SpawnsASmallerGroup_AndNoGroupWhenFull()
    {
        var rig = new Rig();
        // Regular enemies fill the cap minus Lethora's reserved slot.
        int regularCap = GameConfig.MaxEnemies - GameConfig.Enemies.ReservedBossSlots;
        for (int i = 0; i < regularCap - 2; i++)
        {
            rig.Enemies.Spawn(EnemyType.Orc, Element.Arcane, Vector2.Zero);
        }

        rig.Run(Step);
        Assert.Equal(1, rig.SpawnedGroups);
        Assert.Equal(2, rig.Groups.GetTracked(0).OriginalSize);
        Assert.Equal(regularCap, rig.Enemies.AliveCount);

        rig.Run(20f);
        Assert.Equal(1, rig.SpawnedGroups);
        Assert.Equal(1, rig.Groups.TrackedCount);

        // The blocked group was due long ago, so it spawns as soon as room frees up
        // (dead enemies return their slot at the end of the frame, so one frame later).
        rig.Enemies.GetActive(0).TakeDamage(10000f);
        rig.Enemies.GetActive(1).TakeDamage(10000f);
        rig.Run(2 * Step);
        Assert.Equal(2, rig.SpawnedGroups);
        Assert.Equal(2, rig.Groups.GetTracked(1).OriginalSize);
    }

    [Fact]
    public void RollEnemyType_FollowsWeights_AndNeverPicksZeroWeight()
    {
        var random = new Random(42);
        PhaseDefinition phase3 = GameConfig.Phases.GetDefinition(PhaseId.Phase3);
        PhaseDefinition phase1 = GameConfig.Phases.GetDefinition(PhaseId.Phase1);
        var counts = new int[GameConfig.Enemies.RegularTypeCount];
        const int rolls = 20000;

        for (int i = 0; i < rolls; i++)
        {
            counts[(int)GroupSpawner.RollEnemyType(phase3, random)]++;
            Assert.NotEqual(EnemyType.Dragon, GroupSpawner.RollEnemyType(phase1, random));
        }

        Assert.InRange(counts[(int)EnemyType.Orc] / (float)rolls, 0.18f, 0.22f);
        Assert.InRange(counts[(int)EnemyType.Demon] / (float)rolls, 0.48f, 0.52f);
        Assert.InRange(counts[(int)EnemyType.Dragon] / (float)rolls, 0.28f, 0.32f);
    }

    [Fact]
    public void ClusterCenter_KeepsTheWholeClusterOutsideTheViewPlusMargin()
    {
        float margin = GameConfig.Spawning.SpawnMarginOutsideView;
        float radius = GameConfig.Spawning.GroupClusterRadius;
        var grown = new Rectangle(View.X - (int)margin, View.Y - (int)margin, View.Width + (2 * (int)margin), View.Height + (2 * (int)margin));

        for (int i = 0; i < 360; i++)
        {
            Vector2 center = GroupSpawner.PickClusterCenter(View, MathHelper.ToRadians(i));
            float dx = MathF.Max(MathF.Max(grown.Left - center.X, center.X - grown.Right), 0f);
            float dy = MathF.Max(MathF.Max(grown.Top - center.Y, center.Y - grown.Bottom), 0f);
            float distanceToGrownView = MathF.Sqrt((dx * dx) + (dy * dy));

            Assert.True(distanceToGrownView >= radius - 0.01f, $"Angle {i}: cluster reaches the view ({distanceToGrownView}).");
        }
    }
}
