using System;
using System.Diagnostics;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;

namespace AIGame.Systems;

/// <summary>
/// Timed power-ups: every collected pickup adds one stack with its own timer (older stacks are never refreshed).
/// Stacks live in fixed arrays, oldest first. The player's modifiers are recomputed only when the stacks change.
/// Also applies type-change pickups. All stacks are removed on every phase change.
/// </summary>
public sealed class PowerUpSystem
{
    private readonly Player _player;

    // [type, stack], oldest stack first; all stacks have the same duration, so the oldest is also the shortest.
    private readonly float[,] _remaining = new float[GameConfig.PowerUps.TypeCount, GameConfig.PowerUps.MaxStacksPerType];
    private readonly int[] _stackCounts = new int[GameConfig.PowerUps.TypeCount];
    private bool _modifiersDirty;

    /// <summary>Creates the system for <paramref name="player"/> and clears stacks on every phase change.</summary>
    public PowerUpSystem(Player player, PhaseManager phases)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(phases);

        _player = player;
        phases.OnPhaseChanged += HandlePhaseChanged;
    }

    /// <summary>Active stacks of <paramref name="type"/>.</summary>
    public int GetStackCount(PowerUpType type) => _stackCounts[(int)type];

    /// <summary>Seconds left on the oldest (shortest) stack of <paramref name="type"/>, or 0 when there is none.</summary>
    public float GetOldestRemaining(PowerUpType type) => _stackCounts[(int)type] > 0 ? _remaining[(int)type, 0] : 0f;

    /// <summary>Seconds left on stack <paramref name="index"/> (0 = oldest) of <paramref name="type"/>.</summary>
    public float GetStackRemaining(PowerUpType type, int index)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _stackCounts[(int)type]);
        return _remaining[(int)type, index];
    }

    /// <summary>Applies a collected pickup: a new power-up stack, or the new element.</summary>
    public void ApplyPickup(PickupContent content)
    {
        if (content.Kind == PickupKind.TimedPowerUp)
        {
            AddStack(content.PowerUp);
        }
        else
        {
            // Permanent until the next type-change pickup; a pickup of the current element is simply consumed.
            _player.Element = content.Element;
        }

        LogCollected(content);
        OnPickupApplied?.Invoke(content);
    }

    /// <summary>Raised after a collected pickup has been applied (HUD labels).</summary>
    public event Action<PickupContent>? OnPickupApplied;

    /// <summary>Raised after a stack is added, with the type and its new stack count (run stats).</summary>
    public event Action<PowerUpType, int>? OnStackAdded;

    /// <summary>
    /// Adds one stack with a full timer. At the safety cap the oldest stack is replaced, so the count stays capped.
    /// </summary>
    public void AddStack(PowerUpType type)
    {
        int t = (int)type;
        if (_stackCounts[t] == GameConfig.PowerUps.MaxStacksPerType)
        {
            RemoveStackAt(t, 0);
        }

        _remaining[t, _stackCounts[t]] = GameConfig.PowerUps.Duration;
        _stackCounts[t]++;
        _modifiersDirty = true;
        RecomputeModifiersIfDirty();
        OnStackAdded?.Invoke(type, _stackCounts[t]);
    }

    /// <summary>Counts every stack down, removes expired ones, applies regeneration and refreshes the modifiers if needed.</summary>
    public void Update(float deltaTime)
    {
        for (int t = 0; t < GameConfig.PowerUps.TypeCount; t++)
        {
            for (int i = _stackCounts[t] - 1; i >= 0; i--)
            {
                _remaining[t, i] -= deltaTime;
                if (_remaining[t, i] <= 0f)
                {
                    RemoveStackAt(t, i);
                    _modifiersDirty = true;
                    LogStackExpired((PowerUpType)t);
                }
            }
        }

        int regenerationStacks = _stackCounts[(int)PowerUpType.Regeneration];
        if (regenerationStacks > 0)
        {
            _player.Heal(GameConfig.PowerUps.RegenerationPerSecondPerStack * regenerationStacks * deltaTime);
        }

        RecomputeModifiersIfDirty();
    }

    /// <summary>Removes every stack and resets the modifiers (new run).</summary>
    public void Reset()
    {
        Array.Clear(_remaining);
        Array.Clear(_stackCounts);
        _modifiersDirty = false;
        _player.Modifiers.Reset();
    }

    private void HandlePhaseChanged(PhaseId oldPhase, PhaseId newPhase)
    {
        Reset();
        LogPhaseReset(newPhase);
    }

    // Shifts later stacks down so the array stays ordered oldest first (at most MaxStacksPerType moves).
    private void RemoveStackAt(int type, int index)
    {
        int count = _stackCounts[type];
        for (int i = index; i < count - 1; i++)
        {
            _remaining[type, i] = _remaining[type, i + 1];
        }

        _remaining[type, count - 1] = 0f;
        _stackCounts[type] = count - 1;
    }

    private void RecomputeModifiersIfDirty()
    {
        if (!_modifiersDirty)
        {
            return;
        }

        _modifiersDirty = false;
        PlayerModifiers modifiers = _player.Modifiers;
        modifiers.FireRateBonus = GameConfig.PowerUps.FireRateBonusPerStack * GetStackCount(PowerUpType.FireRate);
        modifiers.DamageBonus = GameConfig.PowerUps.DamageBonusPerStack * GetStackCount(PowerUpType.Damage);
        modifiers.ExtraProjectiles = GameConfig.PowerUps.ExtraProjectilesPerStack * GetStackCount(PowerUpType.ExtraProjectile);
        modifiers.CloneCount = GameConfig.PowerUps.ClonesPerStack * GetStackCount(PowerUpType.Clone);
        LogModifiers(modifiers);
    }

    // Pickups, expiries and modifier changes are frequent, so these lines are only formatted in verbose mode.
    [Conditional("DEBUG")]
    private static void LogCollected(PickupContent content)
    {
        if (DebugLog.VerboseEnabled)
        {
            DebugLog.Write(content.Kind == PickupKind.TimedPowerUp
                ? $"[Pickup] collected power-up {content.PowerUp}"
                : $"[Pickup] collected type-change {content.Element}");
        }
    }

    [Conditional("DEBUG")]
    private static void LogStackExpired(PowerUpType type)
    {
        if (DebugLog.VerboseEnabled)
        {
            DebugLog.Write($"[PowerUp] {type} stack expired");
        }
    }

    [Conditional("DEBUG")]
    private static void LogModifiers(PlayerModifiers modifiers)
    {
        if (DebugLog.VerboseEnabled)
        {
            DebugLog.Write(
                $"[PowerUp] modifiers: fire rate +{modifiers.FireRateBonus:P0}, damage +{modifiers.DamageBonus:P0}, " +
                $"extra projectiles {modifiers.ExtraProjectiles}, clones {modifiers.CloneCount}");
        }
    }

    [Conditional("DEBUG")]
    private static void LogPhaseReset(PhaseId newPhase) =>
        Debug.WriteLine($"[PowerUp] all timed power-ups removed (phase change to {newPhase})");
}
