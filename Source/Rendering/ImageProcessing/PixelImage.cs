using System;
using Microsoft.Xna.Framework;

namespace AIGame.Rendering.ImageProcessing;

/// <summary>
/// A plain RGBA image (row-major, non-premultiplied until <see cref="SpriteProcessor.Premultiply"/> is applied).
/// Used only at load time, so the processing steps can be unit tested without a GraphicsDevice.
/// </summary>
public sealed class PixelImage
{
    /// <summary>Creates an image over existing pixels (not copied).</summary>
    public PixelImage(int width, int height, Color[] pixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentNullException.ThrowIfNull(pixels);
        if (pixels.Length != width * height)
        {
            throw new ArgumentException("Pixel count must be width * height.", nameof(pixels));
        }

        Width = width;
        Height = height;
        Pixels = pixels;
    }

    /// <summary>Creates a fully transparent image.</summary>
    public PixelImage(int width, int height)
        : this(width, height, new Color[width * height])
    {
    }

    public int Width { get; }

    public int Height { get; }

    public Color[] Pixels { get; }

    public Color this[int x, int y]
    {
        get => Pixels[(y * Width) + x];
        set => Pixels[(y * Width) + x] = value;
    }
}
