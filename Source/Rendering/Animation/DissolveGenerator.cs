using System;
using AIGame.Rendering.ImageProcessing;
using Microsoft.Xna.Framework;

namespace AIGame.Rendering.Animation;

/// <summary>
/// Pre-generates the death dissolve of a sprite: stage k removes the first k/N of its opaque pixels in a fixed order (a
/// deterministic hash of the pixel coordinates, biased so the top crumbles first). Stage 0 is the full sprite. No
/// Random: the same sprite always dissolves the same way.
/// </summary>
public static class DissolveGenerator
{
    /// <summary>Builds <paramref name="stageCount"/> images of the same size as <paramref name="image"/>.</summary>
    /// <param name="topBias">0 = pure noise order, 1 = strictly top row first.</param>
    public static PixelImage[] Generate(PixelImage image, int stageCount, float topBias)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stageCount);

        int opaque = 0;
        foreach (Color c in image.Pixels)
        {
            if (c.A != 0)
            {
                opaque++;
            }
        }

        var order = new int[opaque];
        var keys = new float[opaque];
        int n = 0;
        for (int i = 0; i < image.Pixels.Length; i++)
        {
            if (image.Pixels[i].A == 0)
            {
                continue;
            }

            int x = i % image.Width;
            int y = i / image.Width;
            float noise = Hash(x, y) / (float)uint.MaxValue;
            float height = image.Height <= 1 ? 0f : y / (float)(image.Height - 1);
            keys[n] = ((1f - topBias) * noise) + (topBias * height);
            order[n] = i;
            n++;
        }

        Array.Sort(keys, order);

        var stages = new PixelImage[stageCount];
        for (int stage = 0; stage < stageCount; stage++)
        {
            var copy = new PixelImage(image.Width, image.Height, (Color[])image.Pixels.Clone());
            int removed = (int)((long)opaque * stage / stageCount);
            for (int k = 0; k < removed; k++)
            {
                copy.Pixels[order[k]] = Color.Transparent;
            }

            stages[stage] = copy;
        }

        return stages;
    }

    private static uint Hash(int x, int y)
    {
        unchecked
        {
            uint h = ((uint)x * 0x9E3779B1u) ^ ((uint)y * 0x85EBCA77u);
            h ^= h >> 16;
            h *= 0x7FEB352Du;
            h ^= h >> 15;
            h *= 0x846CA68Bu;
            h ^= h >> 16;
            return h;
        }
    }
}
