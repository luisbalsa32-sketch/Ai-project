using System;
using AIGame.Core;
using AIGame.Entities;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>
/// Keeps one clone per Clone stack around the player. Clone k always uses slot k (see CloneSlots): it stands in the
/// direction it fires, so the whole formation rotates with the aim. The place around the player eases along the
/// shortest arc and the position follows it, both with frame-rate independent smoothing, so a quick aim flip swings
/// the clones around the player instead of through it. The fire direction is never smoothed.
/// </summary>
public sealed class CloneSystem
{
    private readonly Clone[] _clones;

    /// <summary>Creates all clones up front (<paramref name="capacity"/> = the Clone stack safety cap).</summary>
    public CloneSystem(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        if (capacity > CloneSlots.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity), "More clones than precomputed slots.");
        }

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

    /// <summary>Target position of clone <paramref name="index"/>: its slot direction from the player, at its ring distance.</summary>
    public static Vector2 GetSlotPosition(int index, Vector2 playerPosition, Vector2 aimDirection) =>
        playerPosition + (CloneSlots.GetDirection(aimDirection, index) * CloneSlots.GetDistance(index));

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
            UpdateClone(_clones[i], i, player, t);
        }
    }

    private static void UpdateClone(Clone clone, int index, Player player, float t)
    {
        Vector2 fireDirection = CloneSlots.GetDirection(player.AimDirection, index);
        float targetAngle = MathF.Atan2(fireDirection.Y, fireDirection.X);

        if (!clone.IsPlaced)
        {
            clone.Position = player.Position;
            clone.PlacementAngle = targetAngle;
            clone.IsPlaced = true;
        }
        else
        {
            clone.PlacementAngle = MathHelper.WrapAngle(
                clone.PlacementAngle + (MathHelper.WrapAngle(targetAngle - clone.PlacementAngle) * t));
        }

        var placement = new Vector2(MathF.Cos(clone.PlacementAngle), MathF.Sin(clone.PlacementAngle));
        Vector2 target = player.Position + (placement * CloneSlots.GetDistance(index));
        clone.Position = Vector2.Lerp(clone.Position, target, t);
        clone.FacingLeft = FacingRules.ResolveFacingLeft(
            clone.FacingLeft, fireDirection.X, GameConfig.Sprites.PlayerFacingDeadZone);
    }

    /// <summary>Removes every clone (new run).</summary>
    public void Reset()
    {
        for (int i = 0; i < _clones.Length; i++)
        {
            _clones[i].IsPlaced = false;
            _clones[i].Position = Vector2.Zero;
            _clones[i].PlacementAngle = 0f;
            _clones[i].FacingLeft = false;
        }

        ActiveCount = 0;
    }
}
