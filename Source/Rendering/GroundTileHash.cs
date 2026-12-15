using System;

namespace AIGame.Rendering;

/// <summary>
/// Picks the ground variant of a tile from its integer tile coordinates: a fixed integer hash, so the same tile
/// always shows the same variant (no RNG, no stored map), weighted by the configured frequencies.
/// </summary>
public static class GroundTileHash
{
    /// <summary>Well-mixed 32-bit hash of a tile coordinate.</summary>
    public static uint Hash(int column, int row)
    {
        unchecked
        {
            uint h = ((uint)column * 0x8DA6B343u) ^ ((uint)row * 0xD8163841u);
            h ^= h >> 15;
            h *= 0x2C1B3C6Du;
            h ^= h >> 12;
            h *= 0x297A2D39u;
            h ^= h >> 15;
            return h;
        }
    }

    /// <summary>Variant index for a tile; each variant's share is its weight over the weights' total.</summary>
    public static int PickVariant(int column, int row, int[] weights)
    {
        ArgumentNullException.ThrowIfNull(weights);
        int total = 0;
        for (int i = 0; i < weights.Length; i++)
        {
            total += weights[i];
        }

        if (total <= 0)
        {
            return 0;
        }

        int roll = (int)(Hash(column, row) % (uint)total);
        for (int i = 0; i < weights.Length; i++)
        {
            roll -= weights[i];
            if (roll < 0)
            {
                return i;
            }
        }

        return weights.Length - 1;
    }
}
