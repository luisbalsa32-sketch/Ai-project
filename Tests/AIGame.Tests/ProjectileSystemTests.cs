using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class ProjectileSystemTests
{
    private const float FrameTime = 1f / 60f;

    private static (ProjectileSystem Projectiles, SpatialHashGrid Grid) CreateSystems()
    {
        var grid = new SpatialHashGrid(
            GameConfig.Collision.GridCellSize,
            GameConfig.Collision.GridBucketCount,
            GameConfig.Collision.MaxColliders,
            GameConfig.Collision.MaxGridEntries);
        var collision = new CollisionSystem(grid, GameConfig.Collision.MaxCandidatesPerQuery);
        return (new ProjectileSystem(collision, GameConfig.Projectiles.PoolCapacity), grid);
    }

    private static void Simulate(ProjectileSystem projectiles, float seconds)
    {
        int frames = (int)MathF.Ceiling(seconds / FrameTime);
        for (int i = 0; i < frames; i++)
        {
            projectiles.Update(FrameTime);
        }
    }

    [Fact]
    public void RowOfTwelve_HitsFirstTenOnceEach_InOrder_ThenStops()
    {
        var (projectiles, grid) = CreateSystems();
        var row = new FakeTarget[12];
        for (int i = 0; i < row.Length; i++)
        {
            row[i] = new FakeTarget(new Vector2(60f + (i * 14f), 0f));
            grid.Insert(row[i]);
        }

        projectiles.SpawnPlayerProjectile(Vector2.Zero, Vector2.UnitX, 100f, Element.Arcane);
        Simulate(projectiles, 2f);

        for (int i = 0; i < 10; i++)
        {
            Assert.Equal(1, row[i].HitCount);
        }

        Assert.Equal(0, row[10].HitCount);
        Assert.Equal(0, row[11].HitCount);
        for (int i = 1; i < 10; i++)
        {
            Assert.True(row[i].FirstHitSequence > row[i - 1].FirstHitSequence, $"Target {i} was hit out of order.");
        }

        Assert.Equal(0, projectiles.ActiveCount);
    }

    [Fact]
    public void Projectile_ExpiresAfterRange()
    {
        var (projectiles, _) = CreateSystems();
        projectiles.SpawnPlayerProjectile(Vector2.Zero, Vector2.UnitX, 100f, Element.Arcane);

        Simulate(projectiles, 0.9f);
        Assert.Equal(1, projectiles.ActiveCount);
        Assert.True(projectiles.GetActive(0).Position.X <= GameConfig.Player.ProjectileRange);

        Simulate(projectiles, 0.2f);
        Assert.Equal(0, projectiles.ActiveCount);
    }

    [Fact]
    public void Projectile_DoesNotTunnelAtLowFrameRate()
    {
        var (projectiles, grid) = CreateSystems();
        var target = new FakeTarget(new Vector2(100f, 0f), radius: 2f);
        grid.Insert(target);

        projectiles.SpawnPlayerProjectile(Vector2.Zero, Vector2.UnitX, 100f, Element.Arcane);
        for (int i = 0; i < 10; i++)
        {
            projectiles.Update(GameConfig.Time.MaxDeltaTime);
        }

        Assert.Equal(1, target.HitCount);
    }

    [Fact]
    public void DeadTarget_IsIgnored()
    {
        var (projectiles, grid) = CreateSystems();
        var dead = new FakeTarget(new Vector2(50f, 0f)) { IsAlive = false };
        grid.Insert(dead);

        projectiles.SpawnPlayerProjectile(Vector2.Zero, Vector2.UnitX, 100f, Element.Arcane);
        Simulate(projectiles, 1f);

        Assert.Equal(0, dead.HitCount);
    }

    [Theory]
    [InlineData(Element.Fire, Element.Arcane, 150f)]
    [InlineData(Element.Arcane, Element.Fire, 50f)]
    [InlineData(Element.Lightning, Element.Fire, 150f)]
    [InlineData(Element.Fire, Element.Lightning, 50f)]
    [InlineData(Element.Arcane, Element.Lightning, 150f)]
    [InlineData(Element.Lightning, Element.Arcane, 50f)]
    [InlineData(Element.Fire, Element.Fire, 100f)]
    public void Hit_AppliesElementMultiplier(Element projectileElement, Element targetElement, float expectedDamage)
    {
        var (projectiles, grid) = CreateSystems();
        var target = new FakeTarget(new Vector2(50f, 0f), targetElement);
        grid.Insert(target);

        projectiles.SpawnPlayerProjectile(Vector2.Zero, Vector2.UnitX, 100f, projectileElement);
        Simulate(projectiles, 0.5f);

        Assert.Equal(1, target.HitCount);
        Assert.Equal(expectedDamage, target.LastDamage, 0.001f);
    }

    [Fact]
    public void Clear_ReturnsAllProjectilesToPool()
    {
        var (projectiles, _) = CreateSystems();
        for (int i = 0; i < 5; i++)
        {
            projectiles.SpawnPlayerProjectile(Vector2.Zero, Vector2.UnitX, 100f, Element.Arcane);
        }

        projectiles.Clear();

        Assert.Equal(0, projectiles.ActiveCount);
    }

    [Fact]
    public void ReusedProjectile_ForgetsPreviousHits()
    {
        var (projectiles, grid) = CreateSystems();
        var target = new FakeTarget(new Vector2(50f, 0f));
        grid.Insert(target);

        for (int shot = 0; shot < 3; shot++)
        {
            projectiles.SpawnPlayerProjectile(Vector2.Zero, Vector2.UnitX, 100f, Element.Arcane);
            Simulate(projectiles, 1.1f);
        }

        Assert.Equal(3, target.HitCount);
    }
}
