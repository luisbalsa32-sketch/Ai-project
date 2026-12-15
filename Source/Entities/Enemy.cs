using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Rendering.Animation;
using Microsoft.Xna.Framework;

namespace AIGame.Entities;

/// <summary>
/// Pooled enemy, regular or the boss Lethora (<see cref="EnemyType.Lethora"/>). Elemental variants share the same class and stats; only <see cref="Element"/> differs.
/// AI lives in the behavior classes and the update loop in EnemySystem.
/// </summary>
public sealed class Enemy : IDamageable
{
    private readonly Action<Enemy> _onKilled;
    private SpriteAnimator _animator;

    /// <summary>Creates a pooled enemy.</summary>
    /// <param name="id">Unique, stable id of this instance (used to break ties, e.g. in separation).</param>
    /// <param name="onKilled">Called exactly once when the enemy's HP reaches zero.</param>
    public Enemy(int id, Action<Enemy> onKilled)
    {
        ArgumentNullException.ThrowIfNull(onKilled);
        Id = id;
        _onKilled = onKilled;
    }

    public int Id { get; }

    public EnemyType Type { get; private set; }

    public Element Element { get; private set; }

    public Vector2 Position { get; set; }

    public float Hp { get; private set; }

    public float MaxHp => Stats.MaxHp;

    public EnemyStats Stats { get; private set; }

    public float CollisionRadius => Stats.ColliderRadius;

    /// <summary>Spawn group this enemy belongs to; -1 when it belongs to none.</summary>
    public int GroupId { get; private set; } = -1;

    public bool IsAlive { get; private set; }

    /// <summary>Seconds until the next attack. Zero or less means an attack is ready.</summary>
    public float AttackTimer { get; set; }

    /// <summary>Seconds until the long-range attack (Demon) can be used again.</summary>
    public float RangedCooldownRemaining { get; set; }

    /// <summary>True while a ranged enemy is moving back to its exact keep-distance.</summary>
    public bool IsRepositioning { get; set; }

    /// <summary>Seconds left of the white hit flash.</summary>
    public float HitFlashTimeRemaining { get; private set; }

    /// <summary>Seconds left in the summon grace window (no movement, no attack). 0 for enemies that were not summoned.</summary>
    public float SummonGraceRemaining { get; private set; }

    /// <summary>True while a summoned enemy is still in its grace window.</summary>
    public bool IsInSummonGrace => SummonGraceRemaining > 0f;

    /// <summary>Seconds since the summon fade-in started, and its length (0 = no fade-in).</summary>
    public float EmergeElapsed { get; private set; }

    public float EmergeDuration { get; private set; }

    /// <summary>Draw opacity of the summon fade-in: 0 at the summon, 1 once emerged (always 1 when not summoned).</summary>
    public float EmergeAlpha => EmergeDuration > 0f ? Math.Clamp(EmergeElapsed / EmergeDuration, 0f, 1f) : 1f;

    /// <summary>Visual only: true when the sprite is drawn flipped (the player is to the left). Updated by EnemySystem.</summary>
    public bool FacingLeft
    {
        get => _animator.FacingLeft;
        set => _animator.FacingLeft = value;
    }

    /// <summary>Visual only: animation state (updated by CharacterAnimationSystem, read by the renderers).</summary>
    public ref SpriteAnimator Animator => ref _animator;

    /// <summary>Initializes an enemy taken from the pool. The first attack is ready immediately.</summary>
    public void Spawn(EnemyType type, Element element, Vector2 position, EnemyStats stats, int groupId)
    {
        Type = type;
        Element = element;
        Position = position;
        Stats = stats;
        Hp = stats.MaxHp;
        GroupId = groupId;
        AttackTimer = 0f;
        RangedCooldownRemaining = 0f;
        IsRepositioning = false;
        HitFlashTimeRemaining = 0f;
        ClearSummonState();
        _animator.Reset(position, facingLeft: false);
        IsAlive = true;
    }

    /// <summary>Applies final damage. Reaching 0 HP kills the enemy and notifies the owner exactly once.</summary>
    public void TakeDamage(float amount)
    {
        if (!IsAlive || amount <= 0f)
        {
            return;
        }

        Hp -= amount;
        HitFlashTimeRemaining = GameConfig.Enemies.HitFlashDuration;
        _animator.TriggerHurt(GameConfig.Animation.GetEnemy(Type));

        if (Hp <= 0f)
        {
            Hp = 0f;
            IsAlive = false;
            _onKilled(this);
        }
    }

    /// <summary>Debug tool: sets HP to a fraction of max HP (never 0, so it cannot kill). Does nothing when dead.</summary>
    public void SetHpFraction(float fraction)
    {
        if (!IsAlive)
        {
            return;
        }

        Hp = MathF.Max(1f, MaxHp * Math.Clamp(fraction, 0f, 1f));
    }

    /// <summary>Advances the hit flash and the long-range cooldown. The attack timer is driven by the behavior.</summary>
    public void UpdateTimers(float deltaTime)
    {
        HitFlashTimeRemaining = MathF.Max(0f, HitFlashTimeRemaining - deltaTime);
        RangedCooldownRemaining = MathF.Max(0f, RangedCooldownRemaining - deltaTime);
        SummonGraceRemaining = MathF.Max(0f, SummonGraceRemaining - deltaTime);
        if (EmergeDuration > 0f)
        {
            EmergeElapsed = MathF.Min(EmergeDuration, EmergeElapsed + deltaTime);
        }
    }

    /// <summary>Marks a freshly spawned enemy as summoned: it fades in and waits out the grace window. Call after Spawn.</summary>
    public void StartSummonEmergence(float graceTime, float emergeDuration)
    {
        SummonGraceRemaining = MathF.Max(0f, graceTime);
        EmergeDuration = MathF.Max(0f, emergeDuration);
        EmergeElapsed = 0f;
    }

    /// <summary>Clears all state so the instance can be reused from the pool.</summary>
    public void Reset()
    {
        Type = default;
        Element = default;
        Position = Vector2.Zero;
        Stats = default;
        Hp = 0f;
        GroupId = -1;
        AttackTimer = 0f;
        RangedCooldownRemaining = 0f;
        IsRepositioning = false;
        HitFlashTimeRemaining = 0f;
        ClearSummonState();
        _animator = default;
        IsAlive = false;
    }

    private void ClearSummonState()
    {
        SummonGraceRemaining = 0f;
        EmergeElapsed = 0f;
        EmergeDuration = 0f;
    }
}
