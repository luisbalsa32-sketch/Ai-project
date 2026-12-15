using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Rendering;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

/// <summary>Facing, draw order and ground tile choice: the parts of the sprite drawing that need no GraphicsDevice.</summary>
public class SpriteDrawTests
{
    [Theory]
    [InlineData(false, -0.5f, true)]
    [InlineData(true, 0.5f, false)]
    [InlineData(false, -0.05f, false)] // inside the dead zone: keeps facing right
    [InlineData(true, 0.05f, true)] // inside the dead zone: keeps facing left
    public void Facing_FlipsOutsideTheDeadZone_AndHoldsInsideIt(bool current, float horizontal, bool expected)
    {
        Assert.Equal(expected, FacingRules.ResolveFacingLeft(current, horizontal, deadZone: 0.15f));
    }

    [Fact]
    public void PlayerController_SetsFacing_FromTheAim()
    {
        var player = new Player();
        player.Reset(Vector2.Zero);
        var controller = new PlayerController();

        controller.UpdateAim(player, new Vector2(-100f, 0f));
        Assert.True(player.FacingLeft);

        controller.UpdateAim(player, new Vector2(1f, 100f)); // almost straight down: inside the dead zone
        Assert.True(player.FacingLeft);

        controller.UpdateAim(player, new Vector2(100f, 0f));
        Assert.False(player.FacingLeft);
    }

    [Fact]
    public void Player_FacesRight_AfterReset()
    {
        var player = new Player();
        player.FacingLeft = true;

        player.Reset(Vector2.Zero);

        Assert.False(player.FacingLeft);
    }

    [Fact]
    public void Enemies_FaceThePlayer_WithHysteresis()
    {
        var enemies = new EnemySystem(GameConfig.MaxEnemies);
        var player = new Player();
        player.Reset(Vector2.Zero);
        player.IgnoresDamage = true;
        Enemy? orc = enemies.Spawn(EnemyType.Orc, Element.Fire, new Vector2(100f, 0f));
        Assert.NotNull(orc);
        var attacks = new FakeAttackContext();

        enemies.Update(player, attacks, 0f);
        Assert.True(orc.FacingLeft); // the player is to the left

        orc.Position = new Vector2(GameConfig.Sprites.EnemyFacingDeadZone / 2f, 0f);
        enemies.Update(player, attacks, 0f);
        Assert.True(orc.FacingLeft); // almost straight above/below: no flip

        orc.Position = new Vector2(-100f, 0f);
        enemies.Update(player, attacks, 0f);
        Assert.False(orc.FacingLeft);
    }

    [Fact]
    public void DrawList_SortsByY_AndIsStable()
    {
        var list = new ActorDrawList(8);
        list.Add(ActorKind.Enemy, 0, 50f);
        list.Add(ActorKind.Enemy, 1, 10f);
        list.Add(ActorKind.Clone, 0, 30f);
        list.Add(ActorKind.Player, 0, 30f);
        list.Add(ActorKind.Enemy, 2, -5f);

        list.Sort();

        Assert.Equal(new ActorDrawItem(ActorKind.Enemy, 2, -5f), list[0]);
        Assert.Equal(new ActorDrawItem(ActorKind.Enemy, 1, 10f), list[1]);
        Assert.Equal(new ActorDrawItem(ActorKind.Clone, 0, 30f), list[2]); // equal Y keeps the insertion order
        Assert.Equal(new ActorDrawItem(ActorKind.Player, 0, 30f), list[3]);
        Assert.Equal(new ActorDrawItem(ActorKind.Enemy, 0, 50f), list[4]);
    }

    [Fact]
    public void DrawList_RejectsItemsBeyondItsCapacity()
    {
        var list = new ActorDrawList(1);

        Assert.True(list.Add(ActorKind.Player, 0, 0f));
        Assert.False(list.Add(ActorKind.Enemy, 0, 0f));
        Assert.Equal(1, list.Count);
    }

    [Fact]
    public void GroundHash_IsDeterministic()
    {
        int[] weights = GameConfig.Sprites.GroundVariantWeights;
        for (int row = -20; row < 20; row++)
        {
            for (int column = -20; column < 20; column++)
            {
                Assert.Equal(GroundTileHash.PickVariant(column, row, weights), GroundTileHash.PickVariant(column, row, weights));
            }
        }

        Assert.NotEqual(GroundTileHash.Hash(1, 2), GroundTileHash.Hash(2, 1));
    }

    [Fact]
    public void GroundHash_FollowsTheWeights_WithinTolerance()
    {
        int[] weights = GameConfig.Sprites.GroundVariantWeights;
        var counts = new int[weights.Length];
        const int Side = 300;
        for (int row = -Side / 2; row < Side / 2; row++)
        {
            for (int column = -Side / 2; column < Side / 2; column++)
            {
                counts[GroundTileHash.PickVariant(column, row, weights)]++;
            }
        }

        int total = 0;
        foreach (int weight in weights)
        {
            total += weight;
        }

        for (int i = 0; i < weights.Length; i++)
        {
            double expected = (double)weights[i] / total;
            double actual = (double)counts[i] / (Side * Side);
            Assert.InRange(actual, expected - 0.01, expected + 0.01);
        }
    }

    [Fact]
    public void SpriteConfig_TargetHeights_MatchTheRequest()
    {
        Assert.Equal(32, GameConfig.Sprites.Player.Height);
        Assert.Equal(32, GameConfig.Sprites.Orc.Height);
        Assert.Equal(40, GameConfig.Sprites.Demon.Height);
        Assert.Equal(56, GameConfig.Sprites.Dragon.Height);
        Assert.Equal(72, GameConfig.Sprites.Lethora.Height);
        Assert.Equal(GameConfig.Sprites.GroundFiles.Length, GameConfig.Sprites.GroundVariantWeights.Length);
        Assert.Equal(GameConfig.Enemies.RegularTypeCount, GameConfig.Sprites.EnemyFiles.Length);
    }
}
