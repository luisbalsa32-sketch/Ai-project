using System;
using AIGame.Core;
using AIGame.Entities;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>
/// Keeps one clone per Clone stack beside the player. Clone 1 sits at aim + 90°, clone 2 at aim - 90°, clone 3 at
/// aim + 90° at twice the distance, and so on. Clones glide toward their slots with frame-rate independent smoothing.
/// </summary>
public sealed class CloneSystem
{
    private readonly Clone[] _clones;

    /// <summary>Creates all clones up front (<paramref name="capacity"/> = the Clone stack safety cap).</summary>
    public CloneSystem(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        _clones = new Clone[capacity];
        for (int i = 0; i < capacity; i++)
        {
            _clones[i] = new Clone();
        }
    }

    /// <summary>Clones currently beside the player.</summary>
    public int ActiveCount { get; private set; }

    /// <summary>Active clone at <paramref name="index"/> (0..ActiveCount-1).</summary>
    public Clone GetActive(int index) => _clones[index];

    /// <summary>Target position of clone <paramref name="index"/> for the given player position and aim.</summary>
    public static Vector2 GetSlotPosition(int index, Vector2 playerPosition, Vector2 aimDirection)
    {
        float side = MathHelper.ToRadians(GameConfig.PowerUps.CloneSideAngleDegrees);
        float angle = index % 2 == 0 ? side : -side;
        int ring = (index / 2) + 1;
        Vector2 direction = CollisionMath.Rotate(aimDirection, angle);
        return playerPosition + (direction * (GameConfig.PowerUps.CloneOffsetDistance * ring));
    }

    /// <summary>Matches the clone count to the player's modifiers and moves each clone toward its slot.</summary>
    public void Update(Player player, float deltaTime)
    {
        int count = Math.Clamp(player.Modifiers.CloneCount, 0, _clones.Length);
        for (int i = count; i < ActiveCount; i++)
        {
            _clones[i].IsPlaced = false;
        }

        ActiveCount = count;
        float t = 1f - MathF.Exp(-GameConfig.PowerUps.CloneFollowSharpness * deltaTime);

        for (int i = 0; i < ActiveCount; i++)
        {
            Clone clone = _clones[i];
            Vector2 target = GetSlotPosition(i, player.Position, player.AimDirection);
            if (!clone.IsPlaced)
            {
                clone.Position = player.Position;
                clone.IsPlaced = true;
            }

            clone.Position = Vector2.Lerp(clone.Position, target, t);
        }
    }

    /// <summary>Removes every clone (new run).</summary>
    public void Reset()
    {
        for (int i = 0; i < _clones.Length; i++)
        {
            _clones[i].IsPlaced = false;
            _clones[i].Position = Vector2.Zero;
        }

        ActiveCount = 0;
    }
}
