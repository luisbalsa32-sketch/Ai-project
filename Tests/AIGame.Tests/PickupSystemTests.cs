using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class PickupSystemTests
{
    private const float Step = 0.25f;

    private static (Player Player, PowerUpSystem PowerUps, PickupSystem Pickups) Create()
    {
        var player = new Player();
        var powerUps = new PowerUpSystem(player, new PhaseManager(player));
        return (player, powerUps, new PickupSystem(powerUps, GameConfig.Pickups.MaxPickups));
    }

    private static void Run(PickupSystem pickups, Player player, float seconds)
    {
        int steps = (int)MathF.Round(seconds / Step);
        for (int i = 0; i < steps; i++)
        {
            pickups.Update(player, Step);
        }
    }

    [Fact]
    public void FarPickup_StaysStill_AndExpiresAfterItsLifetime()
    {
        var (player, _, pickups) = Create();
        var position = new Vector2(300f, 0f);
        pickups.Spawn(PickupContent.ForPowerUp(PowerUpType.Damage), position);

        Run(pickups, player, GameConfig.Pickups.Lifetime - 0.5f);
        Assert.Equal(1, pickups.ActiveCount);
        Assert.Equal(position, pickups.GetActive(0).Position);

        Run(pickups, player, 0.5f);
        Assert.Equal(0, pickups.ActiveCount);
    }

    [Fact]
    public void PickupInsideMagnetRadius_IsPulledIn_AndCollected()
    {
        var (player, powerUps, pickups) = Create();
        pickups.Spawn(PickupContent.ForPowerUp(PowerUpType.FireRate), new Vector2(GameConfig.Pickups.MagnetRadius - 5f, 0f));

        Run(pickups, player, Step);
        Assert.True(pickups.ActiveCount == 0 || pickups.GetActive(0).Position.X < GameConfig.Pickups.MagnetRadius - 5f);

        Run(pickups, player, 1f);
        Assert.Equal(0, pickups.ActiveCount);
        Assert.Equal(1, powerUps.GetStackCount(PowerUpType.FireRate));
    }

    [Fact]
    public void TypeChangePickup_OnTouch_ChangesTheElement()
    {
        var (player, _, pickups) = Create();
        pickups.Spawn(PickupContent.ForElement(Element.Fire), player.Position);

        Run(pickups, player, Step);

        Assert.Equal(Element.Fire, player.Element);
        Assert.Equal(0, pickups.ActiveCount);
    }

    [Fact]
    public void DeadPlayer_CannotCollect()
    {
        var (player, powerUps, pickups) = Create();
        player.TakeDamage(100000f);
        pickups.Spawn(PickupContent.ForPowerUp(PowerUpType.Clone), player.Position);

        Run(pickups, player, 1f);

        Assert.Equal(1, pickups.ActiveCount);
        Assert.Equal(0, powerUps.GetStackCount(PowerUpType.Clone));
    }

    [Fact]
    public void WhenFull_TheOldestPickupIsRecycled()
    {
        var (_, _, pickups) = Create();
        for (int i = 0; i < GameConfig.Pickups.MaxPickups; i++)
        {
            pickups.Spawn(PickupContent.ForPowerUp(PowerUpType.Damage), new Vector2(1000f + i, 0f));
        }

        pickups.Spawn(PickupContent.ForElement(Element.Lightning), new Vector2(5000f, 0f));

        Assert.Equal(GameConfig.Pickups.MaxPickups, pickups.ActiveCount);
        for (int i = 0; i < pickups.ActiveCount; i++)
        {
            Assert.NotEqual(new Vector2(1000f, 0f), pickups.GetActive(i).Position);
        }
    }

    [Fact]
    public void Clear_RemovesEveryPickup()
    {
        var (_, _, pickups) = Create();
        pickups.Spawn(PickupContent.ForPowerUp(PowerUpType.Damage), Vector2.Zero);
        pickups.Spawn(PickupContent.ForElement(Element.Arcane), Vector2.One);

        pickups.Clear();

        Assert.Equal(0, pickups.ActiveCount);
    }
}
