using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;

namespace AIGame.Tests;

public class PlayerTests
{
    [Fact]
    public void NewPlayer_StartsInPhase1AsArcaneWithFullHp()
    {
        var player = new Player();

        Assert.Equal(PhaseId.Phase1, player.Phase);
        Assert.Equal(Element.Arcane, player.Element);
        Assert.Equal(500f, player.MaxHp);
        Assert.Equal(player.MaxHp, player.Hp);
        Assert.Equal(100f, player.Stats.BaseDamage);
        Assert.Equal(1f, player.Stats.AttacksPerSecond);
        Assert.Equal(GameConfig.Player.ColliderRadius, player.ColliderRadius);
    }

    [Fact]
    public void SetPhase_RestoresHpToNewMax_AndKeepsElement()
    {
        var player = new Player { Element = Element.Lightning };

        player.SetPhase(PhaseId.Phase2);

        Assert.Equal(700f, player.MaxHp);
        Assert.Equal(700f, player.Hp);
        Assert.Equal(400f, player.Stats.BaseDamage);
        Assert.Equal(Element.Lightning, player.Element);
    }

    [Fact]
    public void TakeDamage_StartsInvulnerability_ThatBlocksHitsForHalfASecond()
    {
        var player = new Player();

        Assert.True(player.TakeDamage(60f));
        Assert.False(player.TakeDamage(60f));
        Assert.Equal(440f, player.Hp);

        player.UpdateTimers(GameConfig.Player.InvulnerabilityDuration * 0.5f);
        Assert.False(player.TakeDamage(60f));

        player.UpdateTimers(GameConfig.Player.InvulnerabilityDuration * 0.5f);
        Assert.True(player.TakeDamage(60f));
        Assert.Equal(380f, player.Hp);
    }

    [Fact]
    public void TakeDamage_ToZero_KillsThePlayer()
    {
        var player = new Player();

        player.TakeDamage(10000f);

        Assert.False(player.IsAlive);
        Assert.Equal(0f, player.Hp);
    }

    [Fact]
    public void GodMode_IgnoresDamage_AndResetClearsIt()
    {
        var player = new Player { IgnoresDamage = true };

        Assert.False(player.TakeDamage(100f));
        Assert.Equal(player.MaxHp, player.Hp);

        player.Reset(GameConfig.Player.SpawnPosition);
        Assert.False(player.IgnoresDamage);
    }

    [Fact]
    public void Reset_RestoresStartOfRunState()
    {
        var player = new Player { Element = Element.Fire, Position = new Microsoft.Xna.Framework.Vector2(99f, 99f) };
        player.SetPhase(PhaseId.Phase3);

        player.Reset(GameConfig.Player.SpawnPosition);

        Assert.Equal(PhaseId.Phase1, player.Phase);
        Assert.Equal(Element.Arcane, player.Element);
        Assert.Equal(GameConfig.Player.SpawnPosition, player.Position);
        Assert.Equal(GameConfig.Player.InitialAimDirection, player.AimDirection);
        Assert.Equal(0f, player.InvulnerabilityTimeRemaining);
    }
}
