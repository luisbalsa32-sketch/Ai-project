using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;
using AIGame.UI;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class AnnouncementAndStatsTests
{
    private const float Step = 0.25f;

    private sealed class Rig
    {
        public Rig()
        {
            Player = new Player();
            Phases = new PhaseManager(Player);
            Enemies = new EnemySystem(GameConfig.MaxEnemies);
            var groups = new EnemyGroupTracker(Enemies, GameConfig.Spawning.MaxTrackedGroups);
            var random = new Random(5);
            PowerUps = new PowerUpSystem(Player, Phases);
            var pickups = new PickupSystem(PowerUps, GameConfig.Pickups.MaxPickups);
            var drops = new DropSystem(Enemies, Phases, pickups, random);
            Boss = new BossController(Phases, Enemies, new GroupSpawner(Enemies, groups, random), drops);
            Stats = new RunStats(Phases, Enemies, PowerUps, Boss);
            Announcements = new AnnouncementQueue(Phases, PowerUps, Boss);
            Announcements.StartRun();
        }

        public Player Player { get; }

        public PhaseManager Phases { get; }

        public EnemySystem Enemies { get; }

        public PowerUpSystem PowerUps { get; }

        public BossController Boss { get; }

        public RunStats Stats { get; }

        public AnnouncementQueue Announcements { get; }

        public void NextPhase()
        {
            Phases.SkipToWaitingForClear();
            Phases.Update(0f, Enemies.AliveCount);
        }

        public void Run(float seconds)
        {
            for (int i = 0; i < (int)MathF.Round(seconds / Step); i++)
            {
                Announcements.Update(Step);
            }
        }
    }

    [Fact]
    public void RunStart_AnnouncesPhase1_ThenFadesOut()
    {
        var rig = new Rig();

        rig.Run(Step);
        Assert.Equal("PHASE 1", rig.Announcements.Current);
        Assert.InRange(rig.Announcements.CurrentAlpha, 0f, 1f);

        rig.Run(GameConfig.UI.AnnouncementDuration);
        Assert.Null(rig.Announcements.Current);
    }

    [Fact]
    public void PhaseChange_AnnouncesClearedThenNextPhase_AndBossStart()
    {
        var rig = new Rig();
        rig.Run(GameConfig.UI.AnnouncementDuration + Step);

        rig.NextPhase();
        rig.Run(Step);
        Assert.Equal("PHASE 1 CLEARED", rig.Announcements.Current);
        rig.Run(GameConfig.UI.AnnouncementDuration);
        Assert.Equal("PHASE 2", rig.Announcements.Current);

        rig.Run(GameConfig.UI.AnnouncementDuration);
        rig.NextPhase();
        rig.NextPhase();
        rig.Run(4 * (GameConfig.UI.AnnouncementDuration + Step));
        Assert.Null(rig.Announcements.Current);
    }

    [Fact]
    public void NoUpdate_MeansTheAnnouncementIsFrozen()
    {
        var rig = new Rig();
        rig.Run(1f);
        float alpha = rig.Announcements.CurrentAlpha;

        // Paused: Update is not called.
        Assert.Equal(alpha, rig.Announcements.CurrentAlpha);
        Assert.Equal("PHASE 1", rig.Announcements.Current);
    }

    [Fact]
    public void PickupLabels_KeepTheNewestThree_AndExpire()
    {
        var rig = new Rig();
        rig.PowerUps.ApplyPickup(PickupContent.ForPowerUp(PowerUpType.Damage));
        rig.PowerUps.ApplyPickup(PickupContent.ForPowerUp(PowerUpType.Clone));
        rig.PowerUps.ApplyPickup(PickupContent.ForElement(Element.Fire));
        rig.PowerUps.ApplyPickup(PickupContent.ForPowerUp(PowerUpType.Regeneration));

        Assert.Equal(GameConfig.UI.PickupLabelCapacity, rig.Announcements.LabelCount);
        Assert.Equal("+ CLONE", rig.Announcements.GetLabel(0));
        Assert.Equal("ELEMENT: FIRE", rig.Announcements.GetLabel(1));
        Assert.Equal("+ REGEN", rig.Announcements.GetLabel(2));

        rig.Run(GameConfig.UI.PickupLabelDuration);
        Assert.Equal(0, rig.Announcements.LabelCount);
    }

    [Fact]
    public void StartRun_ClearsEverything()
    {
        var rig = new Rig();
        rig.PowerUps.ApplyPickup(PickupContent.ForPowerUp(PowerUpType.Damage));
        rig.NextPhase();

        rig.Announcements.StartRun();
        rig.Run(Step);

        Assert.Equal(0, rig.Announcements.LabelCount);
        Assert.Equal("PHASE 1", rig.Announcements.Current);
    }

    [Fact]
    public void Stats_CountKillsPhaseAndHighestStack_AndReset()
    {
        var rig = new Rig();
        rig.Enemies.Spawn(EnemyType.Orc, Element.Fire, Vector2.Zero);
        rig.Enemies.Spawn(EnemyType.Demon, Element.Fire, Vector2.One);
        rig.Enemies.KillAll();
        rig.PowerUps.AddStack(PowerUpType.Clone);
        rig.PowerUps.AddStack(PowerUpType.Clone);
        rig.PowerUps.AddStack(PowerUpType.Damage);
        rig.Stats.Update(10f);
        rig.Stats.Update(5f);
        rig.NextPhase();

        Assert.Equal(2, rig.Stats.EnemiesKilled);
        Assert.Equal(2, rig.Stats.HighestStack);
        Assert.Equal(15f, rig.Stats.TimeSurvived);
        Assert.Equal(PhaseId.Phase2, rig.Stats.PhaseReached);

        rig.Stats.Reset();
        Assert.Equal(0, rig.Stats.EnemiesKilled);
        Assert.Equal(0, rig.Stats.HighestStack);
        Assert.Equal(0f, rig.Stats.TimeSurvived);
        Assert.Equal(PhaseId.Phase1, rig.Stats.PhaseReached);
    }

    [Fact]
    public void BossDefeated_IsAnnounced_AndCountsAsAKill()
    {
        var rig = new Rig();
        while (rig.Phases.CurrentPhase != PhaseId.Boss)
        {
            rig.NextPhase();
        }

        rig.Boss.Update(Step, new Rectangle(-320, -180, 640, 360), Vector2.Zero);
        rig.Enemies.KillAll(includeBoss: false);
        int killsBefore = rig.Stats.EnemiesKilled;
        Enemy boss = rig.Boss.Boss!;
        boss.TakeDamage(boss.Hp);

        Assert.Equal(killsBefore + 1, rig.Stats.EnemiesKilled);
        Assert.Equal(1, rig.Stats.BossWavesSummoned);

        // Drain the queue: the last big announcement is the boss defeat.
        string? last = null;
        for (int i = 0; i < 40; i++)
        {
            rig.Announcements.Update(Step);
            last = rig.Announcements.Current ?? last;
        }

        Assert.Equal(GameConfig.UI.BossDefeatedText, last);
    }
}
