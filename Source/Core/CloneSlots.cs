using System;
using Microsoft.Xna.Framework;

namespace AIGame.Core;

/// <summary>
/// Fire direction and distance of each clone slot. Angles are in degrees relative to the player's aim, seen from the
/// character: 0 = front, 90 = left, 180 = behind, 270 = right. Clone 1 (index 0) is behind, then left, right,
/// left-back, right-back, left-front, right-front; every further clone takes the midpoint of the largest free gap.
/// </summary>
public static class CloneSlots
{
    private const float FullTurn = 360f;
    private const float Behind = 180f;
    private const float TieTolerance = 0.0001f;
    private const int MaxComputedSlots = 1024;

    private static readonly float[] AnglesByIndex = CreateTable(GameConfig.PowerUps.MaxStacksPerType);

    /// <summary>Number of precomputed slots (the Clone stack safety cap).</summary>
    public static int Count => AnglesByIndex.Length;

    /// <summary>Slot angle in degrees of the clone at <paramref name="index"/> (0 = clone 1).</summary>
    public static float GetAngleDegrees(int index) => AnglesByIndex[index];

    /// <summary>
    /// Unit fire direction of the clone at <paramref name="index"/> for the player's <paramref name="aimDirection"/>.
    /// Left of the aim is a counter-clockwise turn on screen (Y points down), so the angle is applied negatively.
    /// </summary>
    public static Vector2 GetDirection(Vector2 aimDirection, int index) =>
        GetDirectionForAngle(aimDirection, AnglesByIndex[index]);

    /// <summary>Unit direction at <paramref name="angleDegrees"/> (0 = aim, 90 = the character's left) from the aim.</summary>
    public static Vector2 GetDirectionForAngle(Vector2 aimDirection, float angleDegrees)
    {
        Vector2 direction = CollisionMath.Rotate(aimDirection, -MathHelper.ToRadians(angleDegrees));
        float length = direction.Length();
        return length > 0f ? direction / length : Vector2.UnitX;
    }

    /// <summary>Distance from the player of the clone at <paramref name="index"/>: one ring per CloneRingSize clones.</summary>
    public static float GetDistance(int index)
    {
        int ring = index / GameConfig.PowerUps.CloneRingSize;
        return GameConfig.PowerUps.CloneOffsetDistance + (ring * GameConfig.PowerUps.CloneRingDistanceStep);
    }

    /// <summary>
    /// Fills <paramref name="destination"/> with the slot angles in clone order. Each new slot is the midpoint of the
    /// largest gap between the occupied directions (the aim, 0, is always occupied); ties go to the gap closest to
    /// behind (180), then to the left side (the smaller angle). Allocation-free.
    /// </summary>
    public static void ComputeSlotAngles(Span<float> destination)
    {
        if (destination.Length > MaxComputedSlots)
        {
            throw new ArgumentOutOfRangeException(nameof(destination), "Too many slots to compute.");
        }

        Span<float> occupied = stackalloc float[destination.Length + 1];
        occupied[0] = 0f;
        int occupiedCount = 1;

        for (int slot = 0; slot < destination.Length; slot++)
        {
            float midpoint = FindBestMidpoint(occupied[..occupiedCount], out int insertAt);
            for (int i = occupiedCount; i > insertAt; i--)
            {
                occupied[i] = occupied[i - 1];
            }

            occupied[insertAt] = midpoint;
            occupiedCount++;
            destination[slot] = midpoint;
        }
    }

    // Occupied angles are sorted ascending and start at 0; the last gap wraps around to 360.
    private static float FindBestMidpoint(ReadOnlySpan<float> occupied, out int insertAt)
    {
        float bestGap = -1f;
        float bestMidpoint = 0f;
        insertAt = occupied.Length;

        for (int i = 0; i < occupied.Length; i++)
        {
            float start = occupied[i];
            float end = i + 1 < occupied.Length ? occupied[i + 1] : FullTurn;
            float gap = end - start;
            float midpoint = start + (gap * 0.5f);

            if (IsBetter(gap, midpoint, bestGap, bestMidpoint))
            {
                bestGap = gap;
                bestMidpoint = midpoint;
                insertAt = i + 1;
            }
        }

        return bestMidpoint;
    }

    private static bool IsBetter(float gap, float midpoint, float bestGap, float bestMidpoint)
    {
        if (gap > bestGap + TieTolerance)
        {
            return true;
        }

        if (gap < bestGap - TieTolerance)
        {
            return false;
        }

        float distance = MathF.Abs(midpoint - Behind);
        float bestDistance = MathF.Abs(bestMidpoint - Behind);
        if (distance < bestDistance - TieTolerance)
        {
            return true;
        }

        return distance <= bestDistance + TieTolerance && midpoint < bestMidpoint;
    }

    private static float[] CreateTable(int count)
    {
        var table = new float[count];
        ComputeSlotAngles(table);
        return table;
    }
}
