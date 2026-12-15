using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>
/// One processed frame (premultiplied alpha) and, for frames that can be hit, its white silhouette for the hit flash.
/// <see cref="SourceRectangle"/> covers the whole texture today; a spritesheet frame would point into a larger texture.
/// </summary>
public sealed class Sprite : IDisposable
{
    /// <summary>Wraps a texture (and optional silhouette of the same size) drawn with <paramref name="origin"/> at the entity's position.</summary>
    public Sprite(Texture2D texture, Texture2D? whiteSilhouette, Point origin)
    {
        ArgumentNullException.ThrowIfNull(texture);
        Texture = texture;
        WhiteSilhouette = whiteSilhouette;
        Width = texture.Width;
        Height = texture.Height;
        Origin = origin;
        SourceRectangle = new Rectangle(0, 0, Width, Height);
    }

    public Texture2D Texture { get; }

    /// <summary>White silhouette with the same alpha mask, or null for frames that are never flashed (dissolve stages).</summary>
    public Texture2D? WhiteSilhouette { get; }

    public int Width { get; }

    public int Height { get; }

    /// <summary>Whole-pixel offset from the sprite's top-left to the entity's position (same for every frame of a character).</summary>
    public Point Origin { get; }

    /// <summary>The frame's area in <see cref="Texture"/>.</summary>
    public Rectangle SourceRectangle { get; }

    /// <summary>Top-left of the sprite for an entity at <paramref name="position"/>, snapped to whole pixels.</summary>
    public Vector2 TopLeftAt(Vector2 position) =>
        new(MathF.Round(position.X) - Origin.X, MathF.Round(position.Y) - Origin.Y);

    public void Dispose()
    {
        Texture.Dispose();
        WhiteSilhouette?.Dispose();
    }
}
