#if DEBUG
using System;
using System.Diagnostics;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Input;
using Microsoft.Xna.Framework;

namespace AIGame.Systems.DevTools;

/// <summary>
/// Debug-only enemy tools: Z / X / C spawn an Orc / Demon / Dragon at the mouse, V spawns a ring of Orcs around the
/// player, B toggles player god mode. Also logs enemy deaths.
/// </summary>
public sealed class DebugEnemySpawner
{
    private readonly EnemySystem _enemies;
    private readonly Random _random;

    /// <summary>Creates the spawner and subscribes the death log.</summary>
    public DebugEnemySpawner(EnemySystem enemies, Random random)
    {
        ArgumentNullException.ThrowIfNull(enemies);
        ArgumentNullException.ThrowIfNull(random);

        _enemies = enemies;
        _random = random;
        _enemies.OnEnemyDied += LogEnemyDied;
    }

    /// <summary>Handles the debug keys for this frame.</summary>
    public void Update(InputManager input, Player player, Vector2 mouseWorld)
    {
        if (input.IsKeyPressed(GameConfig.Controls.DebugSpawnOrc))
        {
            SpawnRandomElement(EnemyType.Orc, mouseWorld);
        }

        if (input.IsKeyPressed(GameConfig.Controls.DebugSpawnDemon))
        {
            SpawnRandomElement(EnemyType.Demon, mouseWorld);
        }

        if (input.IsKeyPressed(GameConfig.Controls.DebugSpawnDragon))
        {
            SpawnRandomElement(EnemyType.Dragon, mouseWorld);
        }

        if (input.IsKeyPressed(GameConfig.Controls.DebugSpawnOrcRing))
        {
            SpawnOrcRing(player.Position);
        }

        if (input.IsKeyPressed(GameConfig.Controls.DebugToggleGodMode))
        {
            player.IgnoresDamage = !player.IgnoresDamage;
            Debug.WriteLine($"[Debug] God mode {(player.IgnoresDamage ? "ON" : "OFF")}");
        }
    }

    private void SpawnOrcRing(Vector2 center)
    {
        int count = GameConfig.DebugSpawning.OrcRingCount;
        float step = MathHelper.TwoPi / count;
        for (int i = 0; i < count; i++)
        {
            float angle = i * step;
            var offset = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * GameConfig.DebugSpawning.OrcRingRadius;
            SpawnRandomElement(EnemyType.Orc, center + offset);
        }
    }

    private void SpawnRandomElement(EnemyType type, Vector2 position)
    {
        Element element = ElementRules.RollRandom(_random);
        if (_enemies.Spawn(type, element, position) is null)
        {
            Debug.WriteLine($"[Debug] Enemy cap reached ({_enemies.Capacity}); {element} {type} not spawned.");
        }
    }

    private static void LogEnemyDied(EnemyDiedArgs args)
    {
        if (DebugLog.VerboseEnabled)
        {
            DebugLog.Write(
                $"[Died] {args.Element} {args.Type} at ({args.Position.X:0}, {args.Position.Y:0}), group {args.GroupId}");
        }
    }
}
#endif
