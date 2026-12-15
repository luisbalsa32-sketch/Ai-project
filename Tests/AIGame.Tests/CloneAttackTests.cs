using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class CloneAttackTests
{
    private static (PlayerAttackSystem Attack, ProjectileSystem Projectiles, CloneSystem Clones) Create()
    {
        var projectiles = new ProjectileSystem(TestFactory.CreateCollision().Collision, GameConfig.Projectiles.PoolCapacity);
        var clones = new CloneSystem(GameConfig.PowerUps.MaxStacksPerType);
        return (new PlayerAttackSystem(projectiles, clones), projectiles, clones);
    }

    [Theory]
    [InlineData(1, 0.8f)]
    [InlineData(2, 2f / 3f)]
    public void FireRateStacks_ShortenTheInterval(int stacks, float expectedInterval)
    {
        var (attack, _, _) = Create();
        var player = new Player();
        player.Modifiers.FireRateBonus = GameConfig.PowerUps.FireRateBonusPerStack * stacks;
        const float frame = 1f / 120f;
        int volleys = 0;

        // 9.9 s, so no shot falls exactly on the window's edge: the first is immediate, then one per interval.
        const float seconds = 9.9f;
        for (int i = 0; i < (int)MathF.Round(seconds / frame); i++)
        {
            volleys += attack.Update(player, frame);
        }

        Assert.Equal((int)MathF.Floor(seconds / expectedInterval) + 1, volleys);
    }

    [Fact]
    public void SlotPositions_AlternateSides_AndGrowOutward()
    {
        float d = GameConfig.PowerUps.CloneOffsetDistance;

        Vector2 first = CloneSystem.GetSlotPosition(0, Vector2.Zero, Vector2.UnitX);
        Vector2 second = CloneSystem.GetSlotPosition(1, Vector2.Zero, Vector2.UnitX);
        Vector2 third = CloneSystem.GetSlotPosition(2, Vector2.Zero, Vector2.UnitX);

        Assert.Equal(0f, first.X, 0.001f);
        Assert.Equal(d, first.Y, 0.001f);
        Assert.Equal(-d, second.Y, 0.001f);
        Assert.Equal(2f * d, third.Y, 0.001f);
    }

    [Fact]
    public void Clones_SettleOnTheirSlots_AndFollowTheCloneCount()
    {
        var (_, _, clones) = Create();
        var player = new Player();
        player.Modifiers.CloneCount = 2;

        for (int i = 0; i < 120; i++)
        {
            clones.Update(player, 1f / 60f);
        }

        Assert.Equal(2, clones.ActiveCount);
        Vector2 slot = CloneSystem.GetSlotPosition(1, player.Position, player.AimDirection);
        Assert.True(Vector2.Distance(slot, clones.GetActive(1).Position) < 0.5f);

        player.Modifiers.CloneCount = 0;
        clones.Update(player, 1f / 60f);
        Assert.Equal(0, clones.ActiveCount);
    }

    [Fact]
    public void Clone_FiresTheSameFanTheOppositeWay_WithTheCurrentElementAndDamage()
    {
        var (attack, projectiles, clones) = Create();
        var player = new Player { Element = Element.Fire };
        player.Modifiers.CloneCount = 1;
        player.Modifiers.ExtraProjectiles = 1;
        player.Modifiers.DamageBonus = 0.5f;
        clones.Update(player, 1f / 60f);

        attack.Update(player, 1f / 60f);

        Assert.Equal(4, projectiles.ActiveCount);
        int forward = 0;
        int backward = 0;
        for (int i = 0; i < projectiles.ActiveCount; i++)
        {
            Projectile projectile = projectiles.GetActive(i);
            Assert.Equal(Element.Fire, projectile.Element);
            Assert.Equal(player.Stats.BaseDamage * 1.5f * GameConfig.PowerUps.CloneDamageMultiplier, projectile.Damage);
            if (projectile.Direction.X > 0f)
            {
                forward++;
            }
            else
            {
                backward++;
            }
        }

        Assert.Equal(2, forward);
        Assert.Equal(2, backward);
    }

    [Fact]
    public void ElementChange_AppliesToTheVeryNextShot()
    {
        var (attack, projectiles, _) = Create();
        var player = new Player();

        attack.Update(player, 0.5f);
        player.Element = Element.Lightning;
        attack.Update(player, 0.5f);

        Assert.Equal(Element.Arcane, projectiles.GetActive(0).Element);
        Assert.Equal(Element.Lightning, projectiles.GetActive(1).Element);
    }
}
