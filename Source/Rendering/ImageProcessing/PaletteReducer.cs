using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace AIGame.Rendering.ImageProcessing;

/// <summary>
/// Optional load-time color quantization (median cut) for a stronger pixel-art look. Only opaque pixels are
/// considered and changed; alpha is kept. Deterministic.
/// </summary>
public static class PaletteReducer
{
    /// <summary>Reduces the opaque pixels of <paramref name="image"/> to at most <paramref name="colorCount"/> colors, in place.</summary>
    public static void Reduce(PixelImage image, int colorCount)
    {
        if (colorCount <= 0)
        {
            return;
        }

        var opaque = new List<Color>();
        foreach (Color c in image.Pixels)
        {
            if (c.A > 0)
            {
                opaque.Add(c);
            }
        }

        if (opaque.Count == 0)
        {
            return;
        }

        List<Color> palette = BuildPalette(opaque, colorCount);
        Color[] pixels = image.Pixels;
        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i].A > 0)
            {
                Color nearest = Nearest(palette, pixels[i]);
                pixels[i] = new Color(nearest.R, nearest.G, nearest.B, pixels[i].A);
            }
        }
    }

    private static List<Color> BuildPalette(List<Color> colors, int colorCount)
    {
        var boxes = new List<List<Color>> { colors };
        while (boxes.Count < colorCount)
        {
            int widest = -1;
            int widestRange = 0;
            int widestChannel = 0;
            for (int i = 0; i < boxes.Count; i++)
            {
                (int channel, int range) = WidestChannel(boxes[i]);
                if (boxes[i].Count > 1 && range > widestRange)
                {
                    widest = i;
                    widestRange = range;
                    widestChannel = channel;
                }
            }

            if (widest < 0)
            {
                break;
            }

            List<Color> box = boxes[widest];
            box.Sort((a, b) => Channel(a, widestChannel).CompareTo(Channel(b, widestChannel)));
            int half = box.Count / 2;
            boxes[widest] = box.GetRange(0, half);
            boxes.Add(box.GetRange(half, box.Count - half));
        }

        var palette = new List<Color>(boxes.Count);
        foreach (List<Color> box in boxes)
        {
            long r = 0;
            long g = 0;
            long b = 0;
            foreach (Color c in box)
            {
                r += c.R;
                g += c.G;
                b += c.B;
            }

            palette.Add(new Color((int)(r / box.Count), (int)(g / box.Count), (int)(b / box.Count)));
        }

        return palette;
    }

    private static (int Channel, int Range) WidestChannel(List<Color> box)
    {
        int bestChannel = 0;
        int bestRange = -1;
        for (int channel = 0; channel < 3; channel++)
        {
            int min = 255;
            int max = 0;
            foreach (Color c in box)
            {
                int value = Channel(c, channel);
                min = Math.Min(min, value);
                max = Math.Max(max, value);
            }

            if (max - min > bestRange)
            {
                bestRange = max - min;
                bestChannel = channel;
            }
        }

        return (bestChannel, bestRange);
    }

    private static int Channel(Color c, int channel) => channel switch
    {
        0 => c.R,
        1 => c.G,
        _ => c.B,
    };

    private static Color Nearest(List<Color> palette, Color color)
    {
        Color best = palette[0];
        int bestDistance = int.MaxValue;
        foreach (Color candidate in palette)
        {
            int dr = candidate.R - color.R;
            int dg = candidate.G - color.G;
            int db = candidate.B - color.B;
            int distance = (dr * dr) + (dg * dg) + (db * db);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = candidate;
            }
        }

        return best;
    }
}
