using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class PlayerAttackSystemTests
{
    private static (PlayerAttackSystem Attack, ProjectileSystem Projectiles) CreateSystems()
    {
        var grid = new SpatialHashGrid(64f, 256, 32, 128);
        var projectiles = new ProjectileSystem(new CollisionSystem(grid, 32), GameConfig.Projectiles.PoolCapacity);
        return (new PlayerAttackSystem(projectiles, new CloneSystem(GameConfig.PowerUps.MaxStacksPerType)), projectiles);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void FiresOncePerSecond_AtAnyFrameRate(int framesPerSecond)
    {
        var (attack, _) = CreateSystems();
        var player = new Player();
        float deltaTime = 1f / framesPerSecond;
        int volleys = 0;

        // 2.5 s: shots at t = 0, 1 and 2.
        int frames = (int)(2.5f * framesPerSecond);
        for (int i = 0; i < frames; i++)
        {
            volleys += attack.Update(player, deltaTime);
        }

        Assert.Equal(3, volleys);
    }

    [Fact]
    public void FirstShot_IsImmediate()
    {
        var (attack, projectiles) = CreateSystems();
        var player = new Player();

        attack.Update(player, 0.001f);

        Assert.Equal(1, projectiles.ActiveCount);
        Assert.Equal(player.Stats.BaseDamage, projectiles.GetActive(0).Damage);
    }

    [Fact]
    public void Projectile_TakesElementAtFireTime()
    {
        var (attack, projectiles) = CreateSystems();
        var player = new Player { Element = Element.Lightning };

        attack.Update(player, 0.001f);

        Assert.Equal(Element.Lightning, projectiles.GetActive(0).Element);
    }

    [Fact]
    public void ExtraProjectiles_FireAFanCenteredOnAim()
    {
        var (attack, projectiles) = CreateSystems();
        var player = new Player();
        player.Modifiers.ExtraProjectiles = 2;

        attack.Update(player, 0.001f);

        Assert.Equal(3, projectiles.ActiveCount);
        var angles = new List<float>();
        for (int i = 0; i < projectiles.ActiveCount; i++)
        {
            Vector2 direction = projectiles.GetActive(i).Direction;
            angles.Add(MathHelper.ToDegrees(MathF.Atan2(direction.Y, direction.X)));
        }

        angles.Sort();
        float spread = GameConfig.PowerUps.ExtraProjectileSpreadDegrees;
        Assert.Equal(-spread, angles[0], 0.01f);
        Assert.Equal(0f, angles[1], 0.01f);
        Assert.Equal(spread, angles[2], 0.01f);
    }

    [Fact]
    public void Modifiers_ScaleRateAndDamage()
    {
        var (attack, projectiles) = CreateSystems();
        var player = new Player();
        player.Modifiers.FireRateBonus = 1f;
        player.Modifiers.DamageBonus = 0.5f;
        int volleys = 0;

        // Double rate over 1.25 s: shots at t = 0, 0.5 and 1.0.
        for (int i = 0; i < 75; i++)
        {
            volleys += attack.Update(player, 1f / 60f);
        }

        Assert.Equal(3, volleys);
        Assert.Equal(player.Stats.BaseDamage * 1.5f, projectiles.GetActive(0).Damage, 0.001f);
    }

    [Fact]
    public void Reset_MakesNextShotImmediate()
    {
        var (attack, _) = CreateSystems();
        var player = new Player();
        attack.Update(player, 0.001f);

        attack.Reset();

        Assert.Equal(1, attack.Update(player, 0.001f));
    }
}
