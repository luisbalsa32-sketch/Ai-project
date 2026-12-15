using AIGame.Rendering.ImageProcessing;
using Microsoft.Xna.Framework;

namespace AIGame.Rendering.Animation;

/// <summary>
/// The generated frames of one character, all on the same canvas with the same bottom-centre anchor, plus the origin that
/// keeps the character where the static sprite used to be. Pixels are premultiplied with alpha 0 or 255.
/// </summary>
public sealed class FrameImageSet
{
    /// <summary>Creates a set. Every image must have the canvas size.</summary>
    public FrameImageSet(PixelImage[] idle, PixelImage[] move, PixelImage[] attack, PixelImage[]? cast, Point origin, int bodyTopOffset)
    {
        Idle = idle;
        Move = move;
        Attack = attack;
        Cast = cast;
        Origin = origin;
        BodyTopOffset = bodyTopOffset;
    }

    public PixelImage[] Idle { get; }

    public PixelImage[] Move { get; }

    public PixelImage[] Attack { get; }

    /// <summary>The Cast pulse, or null when the profile has no Cast clip.</summary>
    public PixelImage[]? Cast { get; }

    /// <summary>Point of the canvas drawn at the entity's position.</summary>
    public Point Origin { get; }

    /// <summary>Rows from the base sprite's top row down to <see cref="Origin"/> (for the HP bar).</summary>
    public int BodyTopOffset { get; }

    public int CanvasWidth => Idle[0].Width;

    public int CanvasHeight => Idle[0].Height;
}
