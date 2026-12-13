using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class EnemyProjectileSystemTests
{
    private static EnemyProjectileSystem CreateSystem() =>
        new(TestFactory.CreateCollision().Collision, GameConfig.Enemies.ProjectilePoolCapacity);

    private static void Simulate(EnemyProjectileSystem projectiles, Player player, float seconds, float frame)
    {
        int frames = (int)MathF.Ceiling(seconds / frame);
        for (int i = 0; i < frames; i++)
        {
            player.UpdateTimers(frame);
            projectiles.Update(player, frame);
        }
    }

    [Fact]
    public void Projectile_DoesNotTunnelAtLowFps_HitsOnce_WithFlatDamage()
    {
        var player = new Player { Element = Element.Lightning };
        var projectiles = CreateSystem();

        // At 10 fps one step is 22 px, more than the 18 px combined diameter.
        projectiles.Spawn(player.Position + new Vector2(-150f, 0f), Vector2.UnitX, 200f, Element.Fire);
        Simulate(projectiles, player, 2f, 0.1f);

        // Fire vs Lightning would be x0.5 for the player; enemy attacks ignore elements.
        Assert.Equal(player.MaxHp - 200f, player.Hp);
        Assert.Equal(0, projectiles.ActiveCount);
    }

    [Fact]
    public void Projectile_DisappearsAfterItsRange()
    {
        var player = new Player();
        var projectiles = CreateSystem();
        projectiles.Spawn(player.Position + new Vector2(0f, 100f), Vector2.UnitX, 100f, Element.Arcane);

        Simulate(projectiles, player, (GameConfig.Enemies.ProjectileRange / GameConfig.Enemies.ProjectileSpeed) - 0.1f, 1f / 60f);
        Assert.Equal(1, projectiles.ActiveCount);

        Simulate(projectiles, player, 0.2f, 1f / 60f);
        Assert.Equal(0, projectiles.ActiveCount);
        Assert.Equal(player.MaxHp, player.Hp);
    }

    [Fact]
    public void Projectile_IsConsumedEvenWhenThePlayerIsInvulnerable()
    {
        var player = new Player();
        player.TakeDamage(10f);
        var projectiles = CreateSystem();
        projectiles.Spawn(player.Position + new Vector2(-20f, 0f), Vector2.UnitX, 100f, Element.Arcane);

        Simulate(projectiles, player, 0.1f, 1f / 60f);

        Assert.Equal(player.MaxHp - 10f, player.Hp);
        Assert.Equal(0, projectiles.ActiveCount);
    }

    [Fact]
    public void Clear_ReturnsAllProjectiles()
    {
        var projectiles = CreateSystem();
        for (int i = 0; i < 5; i++)
        {
            projectiles.Spawn(Vector2.Zero, Vector2.UnitY, 1f, Element.Fire);
        }

        projectiles.Clear();

        Assert.Equal(0, projectiles.ActiveCount);
    }
}
