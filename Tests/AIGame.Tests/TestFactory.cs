using AIGame.Core;
using AIGame.Systems;

namespace AIGame.Tests;

/// <summary>Builds systems with the game's configuration.</summary>
internal static class TestFactory
{
    public static (CollisionSystem Collision, SpatialHashGrid Grid) CreateCollision()
    {
        var grid = new SpatialHashGrid(
            GameConfig.Collision.GridCellSize,
            GameConfig.Collision.GridBucketCount,
            GameConfig.Collision.MaxColliders,
            GameConfig.Collision.MaxGridEntries);
        return (new CollisionSystem(grid, GameConfig.Collision.MaxCandidatesPerQuery), grid);
    }
}
