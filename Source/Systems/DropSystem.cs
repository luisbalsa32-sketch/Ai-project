using System;
using AIGame.Core;
using AIGame.Core.Enums;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>
/// Rolls drops when enemies die: the current phase's drop chance, then the 70/30 split between timed power-ups
/// (14% per type) and type-changes (10% per element). Successful drops become pickups at the death position.
/// </summary>
public sealed class DropSystem
{
    private readonly PhaseManager _phases;
    private readonly PickupSystem _pickups;
    private readonly Random _random;

    /// <summary>Creates the system and subscribes to <paramref name="enemies"/>' death event.</summary>
    public DropSystem(EnemySystem enemies, PhaseManager phases, PickupSystem pickups, Random random)
    {
        ArgumentNullException.ThrowIfNull(enemies);
        ArgumentNullException.ThrowIfNull(phases);
        ArgumentNullException.ThrowIfNull(pickups);
        ArgumentNullException.ThrowIfNull(random);

        _phases = phases;
        _pickups = pickups;
        _random = random;
        enemies.OnEnemyDied += HandleEnemyDied;
    }

    /// <summary>Debug tool: when true every enemy death drops something. Cleared by <see cref="Reset"/>.</summary>
    public bool AlwaysDrop { get; set; }

    /// <summary>Back to normal drop chances (new run).</summary>
    public void Reset() => AlwaysDrop = false;

    /// <summary>Spawns a drop without rolling the drop chance, using the same 70/30 split (for Lethora).</summary>
    public void SpawnGuaranteedDrop(Vector2 position) => _pickups.Spawn(RollContent(_random), position);

    /// <summary>Rolls the content of a successful drop with a cumulative-weight lookup.</summary>
    public static PickupContent RollContent(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);

        int roll = random.Next(GameConfig.Pickups.DropWeightTotal);
        int cumulative = 0;

        for (int i = 0; i < GameConfig.PowerUps.TypeCount; i++)
        {
            cumulative += GameConfig.Pickups.WeightPerPowerUpType;
            if (roll < cumulative)
            {
                return PickupContent.ForPowerUp((PowerUpType)i);
            }
        }

        for (int i = 0; i < GameConfig.Elements.Count; i++)
        {
            cumulative += GameConfig.Pickups.WeightPerElement;
            if (roll < cumulative)
            {
                return PickupContent.ForElement((Element)i);
            }
        }

        throw new InvalidOperationException("Drop weights do not cover the roll.");
    }

    // Enemies that die while the phase waits for the clear still use that phase's chance. Lethora never rolls here:
    // BossController gives her guaranteed drop, so she cannot drop twice.
    private void HandleEnemyDied(EnemyDiedArgs args)
    {
        if (args.Type == EnemyType.Lethora)
        {
            return;
        }

        float chance = AlwaysDrop ? 1f : _phases.CurrentDefinition.DropChance;
        if (_random.NextSingle() < chance)
        {
            _pickups.Spawn(RollContent(_random), args.Position);
        }
    }
}
