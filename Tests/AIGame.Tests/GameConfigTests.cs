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
        Assert.Equal(expected, GameConfig.Spawning.GetGroupSize(phase));
    }

    [Fact]
    public void SpawnChances_SumToOneInEveryPhase()
    {
        foreach (PhaseId phase in Enum.GetValues<PhaseId>())
        {
            PhaseSpawnTable table = GameConfig.Spawning.GetTable(phase);
            Assert.Equal(1f, table.OrcChance + table.DemonChance + table.DragonChance, Tolerance);
        }
    }

    [Fact]
    public void DropSplit_IsConsistent()
    {
        int powerUpTypes = Enum.GetValues<PowerUpType>().Length;
        int elements = Enum.GetValues<Element>().Length;

        Assert.Equal(1f, GameConfig.Pickups.TimedPowerUpShare + GameConfig.Pickups.ElementChangeShare, Tolerance);
        Assert.Equal(GameConfig.Pickups.TimedPowerUpShare, GameConfig.Pickups.ChancePerPowerUpType * powerUpTypes, Tolerance);
        Assert.Equal(GameConfig.Pickups.ElementChangeShare, GameConfig.Pickups.ChancePerElement * elements, Tolerance);
        Assert.Equal(GameConfig.Elements.Count, elements);
    }

    [Fact]
    public void BossFight_UsesPhase3PlayerStats()
    {
        Assert.Equal(GameConfig.Player.GetStats(PhaseId.Phase3), GameConfig.Player.GetStats(PhaseId.Boss));
    }
}
