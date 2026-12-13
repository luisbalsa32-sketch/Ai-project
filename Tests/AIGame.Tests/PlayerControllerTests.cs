using AIGame.Core;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class PlayerControllerTests
{
    private const float DeltaTime = 0.5f;

    [Theory]
    [InlineData(1f, 0f)]
    [InlineData(-1f, 0f)]
    [InlineData(0f, 1f)]
    [InlineData(0f, -1f)]
    [InlineData(1f, 1f)]
    [InlineData(-1f, 1f)]
    [InlineData(1f, -1f)]
    [InlineData(-1f, -1f)]
    public void Move_SameSpeedInAllEightDirections(float x, float y)
    {
        var player = new Player();
        var controller = new PlayerController();

        controller.Move(player, new Vector2(x, y), DeltaTime);

        Assert.Equal(GameConfig.Player.MoveSpeed * DeltaTime, player.Position.Length(), 0.001f);
    }

    [Fact]
    public void Move_NoInput_DoesNotMove()
    {
        var player = new Player();
        var controller = new PlayerController();

        controller.Move(player, Vector2.Zero, DeltaTime);

        Assert.Equal(GameConfig.Player.SpawnPosition, player.Position);
    }

    [Fact]
    public void UpdateAim_PointsAtTargetNormalized()
    {
        var player = new Player { Position = new Vector2(10f, 10f) };
        var controller = new PlayerController();

        controller.UpdateAim(player, new Vector2(10f, -90f));

        Assert.Equal(0f, player.AimDirection.X, 0.0001f);
        Assert.Equal(-1f, player.AimDirection.Y, 0.0001f);
    }

    [Fact]
    public void UpdateAim_TargetOnPlayer_KeepsPreviousDirection()
    {
        var player = new Player { Position = new Vector2(5f, 5f) };
        var controller = new PlayerController();
        controller.UpdateAim(player, new Vector2(5f, 50f));

        controller.UpdateAim(player, new Vector2(5f, 5f));

        Assert.Equal(new Vector2(0f, 1f), player.AimDirection);
        Assert.False(float.IsNaN(player.AimDirection.X));
    }
}
