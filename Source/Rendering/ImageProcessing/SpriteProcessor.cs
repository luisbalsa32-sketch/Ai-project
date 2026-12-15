using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace AIGame.Rendering.ImageProcessing;

/// <summary>
/// Load-time image steps for the sprite art: key-color background removal (border flood fill), edge cleanup, tight
/// crop, area downscale with an alpha threshold, premultiplication and the white hit-flash silhouette. Plain C# over
/// <see cref="PixelImage"/>, so every step is unit tested. Never called per frame.
/// </summary>
public static class SpriteProcessor
{
    private const int Opaque = 255;

    /// <summary>True if any pixel is not fully opaque (the image already has real transparency).</summary>
    public static bool HasTransparency(PixelImage image)
    {
        Color[] pixels = image.Pixels;
        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i].A < Opaque)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>True when every channel is within <paramref name="tolerance"/> of the key color.</summary>
    public static bool IsNearKey(Color color, Color key, int tolerance) =>
        Math.Abs(color.R - key.R) <= tolerance
        && Math.Abs(color.G - key.G) <= tolerance
        && Math.Abs(color.B - key.B) <= tolerance;

    /// <summary>
    /// Makes transparent every pixel near the key color that is connected to the image border (4-connected flood
    /// fill with an explicit stack). Key-colored pixels enclosed by the sprite are kept. Returns the pixels removed.
    /// </summary>
    public static int RemoveKeyBackground(PixelImage image, Color key, int tolerance)
    {
        int width = image.Width;
        int height = image.Height;
        Color[] pixels = image.Pixels;
        var visited = new bool[pixels.Length];
        var stack = new Stack<int>();

        for (int x = 0; x < width; x++)
        {
            PushIfKey(x, 0);
            PushIfKey(x, height - 1);
        }

        for (int y = 0; y < height; y++)
        {
            PushIfKey(0, y);
            PushIfKey(width - 1, y);
        }

        int removed = 0;
        while (stack.Count > 0)
        {
            int index = stack.Pop();
            pixels[index] = Color.Transparent;
            removed++;

            int x = index % width;
            int y = index / width;
            if (x > 0)
            {
                PushIfKey(x - 1, y);
            }

            if (x < width - 1)
            {
                PushIfKey(x + 1, y);
            }

            if (y > 0)
            {
                PushIfKey(x, y - 1);
            }

            if (y < height - 1)
            {
                PushIfKey(x, y + 1);
            }
        }

        return removed;

        void PushIfKey(int px, int py)
        {
            int index = (py * width) + px;
            if (!visited[index] && IsNearKey(pixels[index], key, tolerance))
            {
                visited[index] = true;
                stack.Push(index);
            }
        }
    }

    /// <summary>
    /// Optional step after the border flood fill: removes background holes enclosed by the sprite (e.g. between an arm
    /// and the body), but only connected regions of at least <paramref name="minRegionSize"/> pixels whose every pixel
    /// is within the strict <paramref name="tolerance"/> of the key color. Small or merely purple areas of the art are
    /// kept. Returns the pixels removed. A <paramref name="minRegionSize"/> of 0 disables the step.
    /// </summary>
    public static int RemoveEnclosedKeyRegions(PixelImage image, Color key, int tolerance, int minRegionSize)
    {
        if (minRegionSize <= 0)
        {
            return 0;
        }

        int width = image.Width;
        int height = image.Height;
        Color[] pixels = image.Pixels;
        var visited = new bool[pixels.Length];
        var stack = new Stack<int>();
        var region = new List<int>();
        int removed = 0;

        for (int start = 0; start < pixels.Length; start++)
        {
            if (visited[start] || pixels[start].A == 0 || !IsNearKey(pixels[start], key, tolerance))
            {
                continue;
            }

            region.Clear();
            visited[start] = true;
            stack.Push(start);
            while (stack.Count > 0)
            {
                int index = stack.Pop();
                region.Add(index);
                int x = index % width;
                int y = index / width;
                TryPush(x - 1, y);
                TryPush(x + 1, y);
                TryPush(x, y - 1);
                TryPush(x, y + 1);
            }

            if (region.Count >= minRegionSize)
            {
                foreach (int index in region)
                {
                    pixels[index] = Color.Transparent;
                }

                removed += region.Count;
            }
        }

        return removed;

        void TryPush(int px, int py)
        {
            if (px < 0 || py < 0 || px >= width || py >= height)
            {
                return;
            }

            int index = (py * width) + px;
            if (!visited[index] && pixels[index].A > 0 && IsNearKey(pixels[index], key, tolerance))
            {
                visited[index] = true;
                stack.Push(index);
            }
        }
    }

    /// <summary>
    /// One pass over the opaque pixels that touch a transparent one: those with a strong magenta tint (red and blue
    /// both at least <paramref name="minRedBlue"/> and above green by at least <paramref name="tintThreshold"/>) become
    /// transparent; the others are blended toward the average of their opaque neighbours by
    /// <paramref name="strength"/> (0..1) to remove the pink fringe. Returns the pixels made transparent.
    /// </summary>
    public static int CleanKeyFringe(PixelImage image, int tintThreshold, int minRedBlue, float strength)
    {
        int width = image.Width;
        int height = image.Height;
        Color[] source = (Color[])image.Pixels.Clone();
        Color[] target = image.Pixels;
        int removed = 0;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Color color = source[(y * width) + x];
                if (color.A == 0 || !TouchesTransparent(source, width, height, x, y))
                {
                    continue;
                }

                int redBlue = Math.Min(color.R, color.B);
                if (redBlue >= minRedBlue && redBlue - color.G >= tintThreshold)
                {
                    target[(y * width) + x] = Color.Transparent;
                    removed++;
                    continue;
                }

                if (strength > 0f && TryAverageOpaqueNeighbours(source, width, height, x, y, out Color average))
                {
                    target[(y * width) + x] = Color.Lerp(color, average, strength);
                }
            }
        }

        return removed;
    }

    /// <summary>Tight bounding box of the pixels with alpha above 0, or null if the image is fully transparent.</summary>
    public static Rectangle? FindOpaqueBounds(PixelImage image)
    {
        int minX = int.MaxValue;
        int minY = int.MaxValue;
        int maxX = -1;
        int maxY = -1;
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                if (image[x, y].A == 0)
                {
                    continue;
                }

                minX = Math.Min(minX, x);
                minY = Math.Min(minY, y);
                maxX = Math.Max(maxX, x);
                maxY = Math.Max(maxY, y);
            }
        }

        return maxX < 0 ? null : new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
    }

    /// <summary>Copies the tight bounding box of the opaque pixels (0 margin). A fully transparent image gives 1x1.</summary>
    public static PixelImage CropToContent(PixelImage image)
    {
        Rectangle? found = FindOpaqueBounds(image);
        if (found is not Rectangle bounds)
        {
            return new PixelImage(1, 1);
        }

        var cropped = new PixelImage(bounds.Width, bounds.Height);
        for (int y = 0; y < bounds.Height; y++)
        {
            Array.Copy(image.Pixels, ((bounds.Y + y) * image.Width) + bounds.X, cropped.Pixels, y * bounds.Width, bounds.Width);
        }

        return cropped;
    }

    /// <summary>Output width for <paramref name="targetHeight"/>, keeping the aspect ratio (rounded, at least 1).</summary>
    public static int ScaledWidth(int width, int height, int targetHeight) =>
        Math.Max(1, (int)MathF.Round(width * (float)targetHeight / height));

    /// <summary>
    /// Area (box) downscale to <paramref name="targetWidth"/> x <paramref name="targetHeight"/>: each output pixel is
    /// the coverage-weighted average of the source pixels under it, computed in premultiplied-alpha space so
    /// transparent pixels never darken the edges. With <paramref name="alphaThreshold"/> set, an output pixel whose
    /// average alpha reaches it becomes fully opaque (with the average color of its covered opaque area) and the
    /// others fully transparent, for hard pixel-art edges. Output is non-premultiplied.
    /// </summary>
    public static PixelImage DownscaleArea(PixelImage image, int targetWidth, int targetHeight, float? alphaThreshold)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(targetWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(targetHeight);

        var result = new PixelImage(targetWidth, targetHeight);
        double stepX = image.Width / (double)targetWidth;
        double stepY = image.Height / (double)targetHeight;

        for (int outY = 0; outY < targetHeight; outY++)
        {
            double top = outY * stepY;
            double bottom = (outY + 1) * stepY;
            for (int outX = 0; outX < targetWidth; outX++)
            {
                double left = outX * stepX;
                double right = (outX + 1) * stepX;
                result[outX, outY] = AverageArea(image, left, top, right, bottom, alphaThreshold);
            }
        }

        return result;
    }

    /// <summary>Multiplies RGB by alpha in place, for SpriteBatch's default premultiplied AlphaBlend.</summary>
    public static void Premultiply(PixelImage image)
    {
        Color[] pixels = image.Pixels;
        for (int i = 0; i < pixels.Length; i++)
        {
            Color c = pixels[i];
            if (c.A == Opaque)
            {
                continue;
            }

            pixels[i] = new Color(c.R * c.A / Opaque, c.G * c.A / Opaque, c.B * c.A / Opaque, (int)c.A);
        }
    }

    /// <summary>Premultiplied white silhouette with the same alpha mask, for the hit flash.</summary>
    public static PixelImage BuildSilhouette(PixelImage image)
    {
        var silhouette = new PixelImage(image.Width, image.Height);
        for (int i = 0; i < image.Pixels.Length; i++)
        {
            byte a = image.Pixels[i].A;
            silhouette.Pixels[i] = new Color(a, a, a, a);
        }

        return silhouette;
    }

    /// <summary>
    /// Premultiplied soft ellipse (black, alpha 1 at the centre fading to 0 at the rim) for character shadows.
    /// </summary>
    public static PixelImage BuildEllipse(int width, int height)
    {
        var ellipse = new PixelImage(width, height);
        float radiusX = width / 2f;
        float radiusY = height / 2f;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float dx = (x + 0.5f - radiusX) / radiusX;
                float dy = (y + 0.5f - radiusY) / radiusY;
                float falloff = 1f - ((dx * dx) + (dy * dy));
                if (falloff > 0f)
                {
                    ellipse[x, y] = new Color(0, 0, 0, (int)MathF.Round(MathF.Min(1f, falloff * 2f) * Opaque));
                }
            }
        }

        return ellipse;
    }

    /// <summary>Premultiplied radial gradient: <paramref name="color"/> fading quadratically from the centre to the rim.</summary>
    public static PixelImage BuildRadialGradient(int diameter, Color color)
    {
        var gradient = new PixelImage(diameter, diameter);
        float radius = diameter / 2f;
        for (int y = 0; y < diameter; y++)
        {
            for (int x = 0; x < diameter; x++)
            {
                float dx = (x + 0.5f - radius) / radius;
                float dy = (y + 0.5f - radius) / radius;
                float falloff = 1f - MathF.Sqrt((dx * dx) + (dy * dy));
                if (falloff <= 0f)
                {
                    continue;
                }

                float alpha = falloff * falloff;
                gradient[x, y] = new Color(
                    (int)MathF.Round(color.R * alpha), (int)MathF.Round(color.G * alpha), (int)MathF.Round(color.B * alpha),
                    (int)MathF.Round(Opaque * alpha));
            }
        }

        return gradient;
    }

    private static Color AverageArea(PixelImage image, double left, double top, double right, double bottom, float? alphaThreshold)
    {
        double sumR = 0;
        double sumG = 0;
        double sumB = 0;
        double sumA = 0;
        double area = 0;

        int lastY = Math.Min(image.Height - 1, (int)Math.Ceiling(bottom) - 1);
        int lastX = Math.Min(image.Width - 1, (int)Math.Ceiling(right) - 1);
        for (int y = (int)top; y <= lastY; y++)
        {
            double coverY = Math.Min(bottom, y + 1) - Math.Max(top, y);
            if (coverY <= 0)
            {
                continue;
            }

            for (int x = (int)left; x <= lastX; x++)
            {
                double coverX = Math.Min(right, x + 1) - Math.Max(left, x);
                if (coverX <= 0)
                {
                    continue;
                }

                double weight = coverX * coverY;
                Color c = image[x, y];
                double alpha = c.A / 255.0 * weight;
                sumR += c.R * alpha;
                sumG += c.G * alpha;
                sumB += c.B * alpha;
                sumA += alpha;
                area += weight;
            }
        }

        if (area <= 0 || sumA <= 0)
        {
            return Color.Transparent;
        }

        double averageAlpha = sumA / area;
        if (alphaThreshold is float threshold && averageAlpha < threshold)
        {
            return Color.Transparent;
        }

        // Un-premultiply: the color is the average over the covered opaque area only.
        int alphaByte = alphaThreshold.HasValue ? Opaque : (int)Math.Round(averageAlpha * Opaque);
        return new Color(
            (int)Math.Round(sumR / sumA), (int)Math.Round(sumG / sumA), (int)Math.Round(sumB / sumA), alphaByte);
    }

    private static bool TouchesTransparent(Color[] pixels, int width, int height, int x, int y) =>
        (x > 0 && pixels[(y * width) + x - 1].A == 0)
        || (x < width - 1 && pixels[(y * width) + x + 1].A == 0)
        || (y > 0 && pixels[((y - 1) * width) + x].A == 0)
        || (y < height - 1 && pixels[((y + 1) * width) + x].A == 0);

    private static bool TryAverageOpaqueNeighbours(Color[] pixels, int width, int height, int x, int y, out Color average)
    {
        int r = 0;
        int g = 0;
        int b = 0;
        int count = 0;
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                int nx = x + dx;
                int ny = y + dy;
                if ((dx == 0 && dy == 0) || nx < 0 || ny < 0 || nx >= width || ny >= height)
                {
                    continue;
                }

                Color n = pixels[(ny * width) + nx];
                if (n.A == 0)
                {
                    continue;
                }

                r += n.R;
                g += n.G;
                b += n.B;
                count++;
            }
        }

        average = count > 0 ? new Color(r / count, g / count, b / count, Opaque) : default;
        return count > 0;
    }
}
