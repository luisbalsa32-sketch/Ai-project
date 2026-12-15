using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>
/// A processed character sprite (premultiplied alpha) and its white silhouette for the hit flash. Holds a single frame;
/// <see cref="SourceRectangle"/> is frame 0, so animation frames can be added later without changing the callers.
/// </summary>
public sealed class Sprite : IDisposable
{
    /// <summary>Wraps two textures of the same size. <paramref name="offsetY"/> raises the sprite above the entity's position.</summary>
    public Sprite(Texture2D texture, Texture2D whiteSilhouette, int offsetY)
    {
        ArgumentNullException.ThrowIfNull(texture);
        ArgumentNullException.ThrowIfNull(whiteSilhouette);
        Texture = texture;
        WhiteSilhouette = whiteSilhouette;
        Width = texture.Width;
        Height = texture.Height;
        Origin = new Point(Width / 2, (Height / 2) + offsetY);
        SourceRectangle = new Rectangle(0, 0, Width, Height);
    }

    public Texture2D Texture { get; }

    public Texture2D WhiteSilhouette { get; }

    public int Width { get; }

    public int Height { get; }

    /// <summary>Whole-pixel offset from the sprite's top-left to the entity's position (centre plus the Y offset).</summary>
    public Point Origin { get; }

    /// <summary>Frame 0 of the texture (the whole texture until animation exists).</summary>
    public Rectangle SourceRectangle { get; }

    /// <summary>Top-left of the sprite for an entity at <paramref name="position"/>, snapped to whole pixels.</summary>
    public Vector2 TopLeftAt(Vector2 position) =>
        new(MathF.Round(position.X) - Origin.X, MathF.Round(position.Y) - Origin.Y);

    public void Dispose()
    {
        Texture.Dispose();
        WhiteSilhouette.Dispose();
    }
}
