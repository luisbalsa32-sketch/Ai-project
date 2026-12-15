using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Rendering.Animation;
using Microsoft.Xna.Framework;

namespace AIGame.Entities;

/// <summary>State of the mage controlled by the player. Input and movement live in PlayerController.</summary>
public sealed class Player
{
    private SpriteAnimator _animator;

    /// <summary>Creates a player ready for a new run at the configured spawn position.</summary>
    public Player()
    {
        Reset(GameConfig.Player.SpawnPosition);
    }

    /// <summary>Logical world position (sub-pixel).</summary>
    public Vector2 Position { get; set; }

    /// <summary>Normalized direction from the player toward the mouse in world space.</summary>
    public Vector2 AimDirection { get; set; }

    /// <summary>Visual only: true when the sprite is drawn flipped (aiming left, with a dead zone). Set with the aim.</summary>
    public bool FacingLeft
    {
        get => _animator.FacingLeft;
        set => _animator.FacingLeft = value;
    }

    /// <summary>Visual only: the mage's animation state (updated by CharacterAnimationSystem, read by the renderers).</summary>
    public ref SpriteAnimator Animator => ref _animator;

    public float Hp { get; private set; }

    public float MaxHp { get; private set; }

    public bool IsAlive => Hp > 0f;

    /// <summary>Seconds left of the invulnerability that follows a hit.</summary>
    public float InvulnerabilityTimeRemaining { get; private set; }

    /// <summary>Debug god mode: when true no damage is taken. Cleared on reset.</summary>
    public bool IgnoresDamage { get; set; }

    /// <summary>Raised when a hit lands (not while invulnerable), with the damage applied.</summary>
    public event Action<float>? OnDamaged;

    /// <summary>True while damage is ignored (after a hit, or in god mode).</summary>
    public bool IsInvulnerable => IgnoresDamage || InvulnerabilityTimeRemaining > 0f;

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

    /// <summary>
    /// Applies flat damage (enemy attacks have no element modifier). Ignored while invulnerable or dead.
    /// A hit that lands starts the invulnerability window. Returns true if the damage was applied.
    /// </summary>
    public bool TakeDamage(float amount)
    {
        if (amount <= 0f || !IsAlive || IsInvulnerable)
        {
            return false;
        }

        Hp = MathF.Max(0f, Hp - amount);
        InvulnerabilityTimeRemaining = GameConfig.Player.InvulnerabilityDuration;
        _animator.TriggerHurt(GameConfig.Animation.Mage);
        OnDamaged?.Invoke(amount);
        return true;
    }

    /// <summary>Restores HP, never above max HP. Does nothing when dead.</summary>
    public void Heal(float amount)
    {
        if (amount <= 0f || !IsAlive)
        {
            return;
        }

        Hp = MathF.Min(MaxHp, Hp + amount);
    }

    /// <summary>Advances the invulnerability window.</summary>
    public void UpdateTimers(float deltaTime)
    {
        if (InvulnerabilityTimeRemaining > 0f)
        {
            InvulnerabilityTimeRemaining = MathF.Max(0f, InvulnerabilityTimeRemaining - deltaTime);
        }
    }

    /// <summary>Puts the player back in the start-of-run state: Phase 1, starting element, full HP.</summary>
    public void Reset(Vector2 spawnPosition)
    {
        Position = spawnPosition;
        AimDirection = GameConfig.Player.InitialAimDirection;
        _animator.Reset(spawnPosition, AimDirection.X < 0f);
        Element = GameConfig.Player.StartingElement;
        InvulnerabilityTimeRemaining = 0f;
        IgnoresDamage = false;
        Modifiers.Reset();
        SetPhase(PhaseId.Phase1);
    }
}
