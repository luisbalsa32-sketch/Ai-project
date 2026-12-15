#if DEBUG
using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using Microsoft.Xna.Framework;

namespace AIGame.Systems.DevTools;

/// <summary>
/// Debug-only worst case (P): while on, the player ignores damage, the enemy count is topped up to the cap every
/// frame (killed enemies are replaced) and the power-up stacks are kept at the configured targets (clones, extra
/// projectiles, fire rate, damage), so the heaviest load stays on screen for as long as it is measured.
/// </summary>
public sealed class DebugStressTest
{
    private readonly EnemySystem _enemies;
    private readonly PowerUpSystem _powerUps;
    private readonly Random _random;

    /// <summary>Creates the stress test (off).</summary>
    public DebugStressTest(EnemySystem enemies, PowerUpSystem powerUps, Random random)
    {
        ArgumentNullException.ThrowIfNull(enemies);
        ArgumentNullException.ThrowIfNull(powerUps);
        ArgumentNullException.ThrowIfNull(random);

        _enemies = enemies;
        _powerUps = powerUps;
        _random = random;
    }

    public bool IsActive { get; private set; }

    /// <summary>Switches the stress test on or off. Turning it off gives damage back to the player.</summary>
    public void Toggle(Player player)
    {
        IsActive = !IsActive;
        player.IgnoresDamage = IsActive;
        DebugLog.Write(IsActive ? "[Debug] stress test ON" : "[Debug] stress test OFF");
    }

    /// <summary>Turns the stress test off without touching the player (new run).</summary>
    public void Reset() => IsActive = false;

    /// <summary>Tops up enemies and power-up stacks while active.</summary>
    public void Update(Player player)
    {
        if (!IsActive)
        {
            return;
        }

        player.IgnoresDamage = true;
        TopUpStacks(PowerUpType.Clone, GameConfig.DebugTools.StressCloneStacks);
        TopUpStacks(PowerUpType.ExtraProjectile, GameConfig.DebugTools.StressExtraProjectileStacks);
        TopUpStacks(PowerUpType.FireRate, GameConfig.DebugTools.StressFireRateStacks);
        TopUpStacks(PowerUpType.Damage, GameConfig.DebugTools.StressDamageStacks);
        FillEnemies(player.Position);
    }

    private void TopUpStacks(PowerUpType type, int target)
    {
        for (int count = _powerUps.GetStackCount(type); count < target; count++)
        {
            _powerUps.AddStack(type);
        }
    }

    // Spawns random regular enemies on a ring around the player until no regular slot is left.
    private void FillEnemies(Vector2 center)
    {
        for (int free = _enemies.AvailableSlots; free > 0; free--)
        {
            float angle = (float)(_random.NextDouble() * MathHelper.TwoPi);
            var position = center + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * GameConfig.DebugTools.StressSpawnRadius);
            var type = (EnemyType)_random.Next(GameConfig.Enemies.RegularTypeCount);
            _enemies.Spawn(type, ElementRules.RollRandom(_random), position);
        }
    }
}
#endif
