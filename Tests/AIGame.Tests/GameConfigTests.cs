using AIGame.Core;
using AIGame.Core.Enums;

namespace AIGame.Tests;

public class GameConfigTests
{
    private const float Tolerance = 0.0001f;

    [Theory]
    [InlineData(PhaseId.Phase1, 5)]
    [InlineData(PhaseId.Phase2, 7)]
    [InlineData(PhaseId.Phase3, 10)]
    [InlineData(PhaseId.Boss, 12)]
    public void GroupSize_MatchesDesign(PhaseId phase, int expected)
    {
        Assert.Equal(expected, GameConfig.Spawning.GetGroupSize(GameConfig.Phases.GetDefinition(phase).Intensity));
    }

    [Fact]
    public void SpawnWeights_SumToOneHundredInEveryPhase()
    {
        foreach (PhaseId phase in Enum.GetValues<PhaseId>())
        {
            Assert.Equal(GameConfig.Phases.SpawnWeightTotal, GameConfig.Phases.GetDefinition(phase).TotalSpawnWeight);
        }
    }

    [Theory]
    [InlineData(PhaseId.Phase1, 0.4f, 85, 15, 0, 0.20f)]
    [InlineData(PhaseId.Phase2, 0.6f, 50, 40, 10, 0.30f)]
    [InlineData(PhaseId.Phase3, 0.8f, 20, 50, 30, 0.40f)]
    [InlineData(PhaseId.Boss, 1.0f, 20, 50, 30, 0.40f)]
    public void PhaseDefinitions_MatchDesign(PhaseId phase, float intensity, int orc, int demon, int dragon, float drop)
    {
        PhaseDefinition definition = GameConfig.Phases.GetDefinition(phase);

        Assert.Equal(intensity, definition.Intensity, Tolerance);
        Assert.Equal(orc, definition.OrcWeight);
        Assert.Equal(demon, definition.DemonWeight);
        Assert.Equal(dragon, definition.DragonWeight);
        Assert.Equal(drop, definition.DropChance, Tolerance);
        Assert.Equal(GameConfig.Spawning.GroupInterval, definition.GroupInterval);
        Assert.Equal(phase != PhaseId.Boss, definition.IsTimed);
    }

    [Fact]
    public void EnemyTypeCount_MatchesEnum()
    {
        // Every regular type plus Lethora, who is last and never rolled.
        Assert.Equal(GameConfig.Enemies.RegularTypeCount + 1, Enum.GetValues<EnemyType>().Length);
        Assert.Equal(GameConfig.Enemies.RegularTypeCount, (int)EnemyType.Lethora);
    }

    [Fact]
    public void DropSplit_IsConsistent()
    {
        int powerUpTypes = Enum.GetValues<PowerUpType>().Length;
        int elements = Enum.GetValues<Element>().Length;

        // 70% timed power-ups (14% each) + 30% type-changes (10% each) = 100.
        Assert.Equal(70, GameConfig.Pickups.WeightPerPowerUpType * powerUpTypes);
        Assert.Equal(30, GameConfig.Pickups.WeightPerElement * elements);
        Assert.Equal(GameConfig.Pickups.DropWeightTotal, (GameConfig.Pickups.WeightPerPowerUpType * powerUpTypes) + (GameConfig.Pickups.WeightPerElement * elements));
        Assert.Equal(GameConfig.Elements.Count, elements);
        Assert.Equal(GameConfig.PowerUps.TypeCount, powerUpTypes);
    }

    [Fact]
    public void BossFight_UsesPhase3PlayerStats()
    {
        Assert.Equal(GameConfig.Player.GetStats(PhaseId.Phase3), GameConfig.Player.GetStats(PhaseId.Boss));
    }
}
