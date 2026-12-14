using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class DropSystemTests
{
    private sealed class Rig
    {
        public Rig(int seed = 7)
        {
            var player = new Player();
            Phases = new PhaseManager(player);
            Enemies = new EnemySystem(GameConfig.MaxEnemies);
            Pickups = new PickupSystem(new PowerUpSystem(player, Phases), GameConfig.Pickups.MaxPickups);
            Drops = new DropSystem(Enemies, Phases, Pickups, new Random(seed));
        }

        public PhaseManager Phases { get; }

        public EnemySystem Enemies { get; }

        public PickupSystem Pickups { get; }

        public DropSystem Drops { get; }

        // Kills in small batches so the 64-pickup limit never recycles anything while counting.
        public int CountDrops(int kills)
        {
            const int batch = 20;
            int drops = 0;
            for (int done = 0; done < kills; done += batch)
            {
                for (int i = 0; i < batch; i++)
                {
                    Enemies.Spawn(EnemyType.Orc, Element.Arcane, new Vector2(i, 0f));
                }

                Enemies.KillAll();
                Enemies.RemoveDead();
                drops += Pickups.ActiveCount;
                Pickups.Clear();
            }

            return drops;
        }

        public void AdvanceTo(PhaseId phase)
        {
            while (Phases.CurrentPhase != phase)
            {
                Phases.SkipToWaitingForClear();
                Phases.Update(0.1f, enemiesAlive: 0);
            }
        }
    }

    [Theory]
    [InlineData(PhaseId.Phase1, 0.20f)]
    [InlineData(PhaseId.Phase2, 0.30f)]
    [InlineData(PhaseId.Phase3, 0.40f)]
    [InlineData(PhaseId.Boss, 0.40f)]
    public void DropRate_FollowsTheCurrentPhase(PhaseId phase, float expected)
    {
        var rig = new Rig();
        rig.AdvanceTo(phase);
        const int kills = 10000;

        float rate = rig.CountDrops(kills) / (float)kills;

        Assert.InRange(rate, expected - 0.02f, expected + 0.02f);
    }

    [Fact]
    public void WaitingForClear_StillUsesThatPhasesChance()
    {
        var rig = new Rig();
        rig.Phases.SkipToWaitingForClear();
        const int kills = 10000;

        float rate = rig.CountDrops(kills) / (float)kills;

        Assert.Equal(PhaseState.WaitingForClear, rig.Phases.State);
        Assert.InRange(rate, 0.18f, 0.22f);
    }

    [Fact]
    public void AlwaysDrop_MakesEveryKillDrop_AndResetTurnsItOff()
    {
        var rig = new Rig { Drops = { AlwaysDrop = true } };

        Assert.Equal(100, rig.CountDrops(100));

        rig.Drops.Reset();
        Assert.False(rig.Drops.AlwaysDrop);
    }

    [Fact]
    public void DebugSpawnedEnemies_DropToo()
    {
        var rig = new Rig { Drops = { AlwaysDrop = true } };
        rig.Enemies.Spawn(EnemyType.Dragon, Element.Fire, new Vector2(12f, 34f), GameConfig.Spawning.NoGroup);

        rig.Enemies.KillAll();

        Assert.Equal(1, rig.Pickups.ActiveCount);
        Assert.Equal(new Vector2(12f, 34f), rig.Pickups.GetActive(0).Position);
    }

    [Fact]
    public void GuaranteedDrop_AlwaysSpawnsAPickup()
    {
        var rig = new Rig();

        rig.Drops.SpawnGuaranteedDrop(new Vector2(5f, 5f));

        Assert.Equal(1, rig.Pickups.ActiveCount);
    }

    [Fact]
    public void Split_Is14PercentPerPowerUp_And10PercentPerElement()
    {
        var random = new Random(99);
        var powerUps = new int[GameConfig.PowerUps.TypeCount];
        var elements = new int[GameConfig.Elements.Count];
        const int rolls = 100000;

        for (int i = 0; i < rolls; i++)
        {
            PickupContent content = DropSystem.RollContent(random);
            if (content.Kind == PickupKind.TimedPowerUp)
            {
                powerUps[(int)content.PowerUp]++;
            }
            else
            {
                elements[(int)content.Element]++;
            }
        }

        foreach (int count in powerUps)
        {
            Assert.InRange(count / (float)rolls, 0.13f, 0.15f);
        }

        foreach (int count in elements)
        {
            Assert.InRange(count / (float)rolls, 0.09f, 0.11f);
        }
    }
}
