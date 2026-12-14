using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;

namespace AIGame.Tests;

public class PowerUpSystemTests
{
    // A power of two, so the 60 s timers add up exactly.
    private const float Step = 0.25f;

    private static (Player Player, PhaseManager Phases, PowerUpSystem PowerUps) Create()
    {
        var player = new Player();
        var phases = new PhaseManager(player);
        return (player, phases, new PowerUpSystem(player, phases));
    }

    private static void Run(PowerUpSystem powerUps, float seconds)
    {
        int steps = (int)MathF.Round(seconds / Step);
        for (int i = 0; i < steps; i++)
        {
            powerUps.Update(Step);
        }
    }

    [Fact]
    public void Stacks_AddUpAdditively_IntoThePlayerModifiers()
    {
        var (player, _, powerUps) = Create();

        powerUps.AddStack(PowerUpType.FireRate);
        powerUps.AddStack(PowerUpType.FireRate);
        powerUps.AddStack(PowerUpType.Damage);
        powerUps.AddStack(PowerUpType.ExtraProjectile);
        powerUps.AddStack(PowerUpType.Clone);
        powerUps.AddStack(PowerUpType.Clone);

        Assert.Equal(0.5f, player.Modifiers.FireRateBonus);
        Assert.Equal(0.25f, player.Modifiers.DamageBonus);
        Assert.Equal(1, player.Modifiers.ExtraProjectiles);
        Assert.Equal(2, player.Modifiers.CloneCount);
    }

    [Fact]
    public void EachStack_ExpiresOnItsOwn_AndAddingDoesNotRefreshOlderStacks()
    {
        var (player, _, powerUps) = Create();

        powerUps.AddStack(PowerUpType.Damage);
        Run(powerUps, 30f);
        powerUps.AddStack(PowerUpType.Damage);
        Assert.Equal(30f, powerUps.GetOldestRemaining(PowerUpType.Damage));
        Assert.Equal(60f, powerUps.GetStackRemaining(PowerUpType.Damage, 1));

        Run(powerUps, 30f);
        Assert.Equal(1, powerUps.GetStackCount(PowerUpType.Damage));
        Assert.Equal(30f, powerUps.GetOldestRemaining(PowerUpType.Damage));
        Assert.Equal(0.25f, player.Modifiers.DamageBonus);

        Run(powerUps, 30f);
        Assert.Equal(0, powerUps.GetStackCount(PowerUpType.Damage));
        Assert.Equal(0f, player.Modifiers.DamageBonus);
    }

    [Fact]
    public void DifferentTypes_ExpireIndependently()
    {
        var (player, _, powerUps) = Create();

        powerUps.AddStack(PowerUpType.FireRate);
        Run(powerUps, 20f);
        powerUps.AddStack(PowerUpType.ExtraProjectile);
        Run(powerUps, 40f);

        Assert.Equal(0, powerUps.GetStackCount(PowerUpType.FireRate));
        Assert.Equal(1, powerUps.GetStackCount(PowerUpType.ExtraProjectile));
        Assert.Equal(0f, player.Modifiers.FireRateBonus);
        Assert.Equal(1, player.Modifiers.ExtraProjectiles);
    }

    [Fact]
    public void SafetyCap_KeepsTheCount_AndReplacesTheOldestStack()
    {
        var (_, _, powerUps) = Create();

        powerUps.AddStack(PowerUpType.Clone);
        Run(powerUps, 10f);
        for (int i = 0; i < GameConfig.PowerUps.MaxStacksPerType + 5; i++)
        {
            powerUps.AddStack(PowerUpType.Clone);
        }

        Assert.Equal(GameConfig.PowerUps.MaxStacksPerType, powerUps.GetStackCount(PowerUpType.Clone));
        Assert.Equal(GameConfig.PowerUps.Duration, powerUps.GetOldestRemaining(PowerUpType.Clone));
    }

    [Fact]
    public void Regeneration_HealsTenPerSecondPerStack_NeverAboveMaxHp()
    {
        var (player, _, powerUps) = Create();
        player.TakeDamage(100f);

        powerUps.AddStack(PowerUpType.Regeneration);
        Run(powerUps, 1f);
        Assert.Equal(player.MaxHp - 90f, player.Hp, 0.01f);

        powerUps.AddStack(PowerUpType.Regeneration);
        Run(powerUps, 1f);
        Assert.Equal(player.MaxHp - 70f, player.Hp, 0.01f);

        Run(powerUps, 10f);
        Assert.Equal(player.MaxHp, player.Hp);
    }

    [Fact]
    public void PhaseChange_RemovesAllStacks_AndKeepsTheElement()
    {
        var (player, phases, powerUps) = Create();
        powerUps.ApplyPickup(PickupContent.ForElement(Element.Lightning));
        powerUps.AddStack(PowerUpType.Damage);
        powerUps.AddStack(PowerUpType.Clone);

        phases.SkipToWaitingForClear();
        phases.Update(Step, enemiesAlive: 0);

        Assert.Equal(PhaseId.Phase2, phases.CurrentPhase);
        Assert.Equal(0, powerUps.GetStackCount(PowerUpType.Damage));
        Assert.Equal(0, powerUps.GetStackCount(PowerUpType.Clone));
        Assert.Equal(0f, player.Modifiers.DamageBonus);
        Assert.Equal(0, player.Modifiers.CloneCount);
        Assert.Equal(Element.Lightning, player.Element);
    }

    [Fact]
    public void TypeChangePickup_SetsTheElementImmediately_EvenIfAlreadyThatElement()
    {
        var (player, _, powerUps) = Create();

        powerUps.ApplyPickup(PickupContent.ForElement(Element.Fire));
        Assert.Equal(Element.Fire, player.Element);

        powerUps.ApplyPickup(PickupContent.ForElement(Element.Fire));
        Assert.Equal(Element.Fire, player.Element);

        Run(powerUps, 120f);
        Assert.Equal(Element.Fire, player.Element);
    }

    [Fact]
    public void Reset_RemovesEverything()
    {
        var (player, _, powerUps) = Create();
        powerUps.AddStack(PowerUpType.FireRate);
        powerUps.AddStack(PowerUpType.ExtraProjectile);

        powerUps.Reset();

        for (int t = 0; t < GameConfig.PowerUps.TypeCount; t++)
        {
            Assert.Equal(0, powerUps.GetStackCount((PowerUpType)t));
        }

        Assert.Equal(0f, player.Modifiers.FireRateBonus);
        Assert.Equal(0, player.Modifiers.ExtraProjectiles);
    }
}
