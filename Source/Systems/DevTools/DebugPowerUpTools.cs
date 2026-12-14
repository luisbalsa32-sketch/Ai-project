#if DEBUG
using System;
using System.Diagnostics;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace AIGame.Systems.DevTools;

/// <summary>
/// Debug-only power-up tools: F1-F5 add a stack of each timed power-up, F6-F8 spawn a type-change pickup at the
/// mouse, F9 spawns a guaranteed drop at the mouse and F10 toggles a 100% drop chance.
/// </summary>
public sealed class DebugPowerUpTools
{
    private static readonly Keys[] AddStackKeys =
    {
        GameConfig.Controls.DebugAddFireRate,
        GameConfig.Controls.DebugAddDamage,
        GameConfig.Controls.DebugAddExtraProjectile,
        GameConfig.Controls.DebugAddClone,
        GameConfig.Controls.DebugAddRegeneration,
    };

    private static readonly Keys[] ElementPickupKeys =
    {
        GameConfig.Controls.DebugSpawnArcanePickup,
        GameConfig.Controls.DebugSpawnFirePickup,
        GameConfig.Controls.DebugSpawnLightningPickup,
    };

    private readonly PowerUpSystem _powerUps;
    private readonly PickupSystem _pickups;
    private readonly DropSystem _drops;

    /// <summary>Creates the tools.</summary>
    public DebugPowerUpTools(PowerUpSystem powerUps, PickupSystem pickups, DropSystem drops)
    {
        ArgumentNullException.ThrowIfNull(powerUps);
        ArgumentNullException.ThrowIfNull(pickups);
        ArgumentNullException.ThrowIfNull(drops);
        _powerUps = powerUps;
        _pickups = pickups;
        _drops = drops;
    }

    /// <summary>Handles the debug keys for this frame.</summary>
    public void Update(InputManager input, Vector2 mouseWorld)
    {
        for (int i = 0; i < AddStackKeys.Length; i++)
        {
            if (input.IsKeyPressed(AddStackKeys[i]))
            {
                _powerUps.AddStack((PowerUpType)i);
            }
        }

        for (int i = 0; i < ElementPickupKeys.Length; i++)
        {
            if (input.IsKeyPressed(ElementPickupKeys[i]))
            {
                _pickups.Spawn(PickupContent.ForElement((Element)i), mouseWorld);
            }
        }

        if (input.IsKeyPressed(GameConfig.Controls.DebugSpawnGuaranteedDrop))
        {
            _drops.SpawnGuaranteedDrop(mouseWorld);
        }

        if (input.IsKeyPressed(GameConfig.Controls.DebugToggleAlwaysDrop))
        {
            _drops.AlwaysDrop = !_drops.AlwaysDrop;
            Debug.WriteLine($"[Debug] 100% drop chance {(_drops.AlwaysDrop ? "ON" : "OFF")}");
        }
    }
}
#endif
