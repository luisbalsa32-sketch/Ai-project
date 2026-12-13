using AIGame.Core;
using AIGame.Core.Enums;
using Microsoft.Xna.Framework;

namespace AIGame.Entities;

/// <summary>State of the mage controlled by the player. Input and movement live in PlayerController.</summary>
public sealed class Player
{
    /// <summary>Creates a player ready for a new run at the configured spawn position.</summary>
    public Player()
    {
        Reset(GameConfig.Player.SpawnPosition);
    }

    /// <summary>Logical world position (sub-pixel).</summary>
    public Vector2 Position { get; set; }

    /// <summary>Normalized direction from the player toward the mouse in world space.</summary>
    public Vector2 AimDirection { get; set; }

    public float Hp { get; private set; }

    public float MaxHp { get; private set; }

    /// <summary>Current element. Only type-change pickups change it; it never resets during a run.</summary>
    public Element Element { get; set; }

    public float ColliderRadius => GameConfig.Player.ColliderRadius;

    public PhaseId Phase { get; private set; }

    /// <summary>Max HP, base damage and attack rate of the current phase.</summary>
    public PlayerPhaseStats Stats { get; private set; }

    /// <summary>Power-up bonuses applied on top of <see cref="Stats"/>.</summary>
    public PlayerModifiers Modifiers { get; } = new();

    /// <summary>Applies the phase stats and fully restores HP to the new max. The element is kept.</summary>
    public void SetPhase(PhaseId phase)
    {
        Phase = phase;
        Stats = GameConfig.Player.GetStats(phase);
        MaxHp = Stats.MaxHp;
        Hp = MaxHp;
    }

    /// <summary>Puts the player back in the start-of-run state: Phase 1, starting element, full HP.</summary>
    public void Reset(Vector2 spawnPosition)
    {
        Position = spawnPosition;
        AimDirection = GameConfig.Player.InitialAimDirection;
        Element = GameConfig.Player.StartingElement;
        Modifiers.Reset();
        SetPhase(PhaseId.Phase1);
    }
}
