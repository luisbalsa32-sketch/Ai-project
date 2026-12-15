using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Rendering.ImageProcessing;
using Microsoft.Xna.Framework;

namespace AIGame.Rendering.Animation;

/// <summary>
/// Builds animation frames from one static sprite at load time, with whole-pixel deformations only (no rotation, no
/// filtering, alpha stays 0 or 255): offsets, squash / stretch by whole rows and columns, and a lean (row shear). All
/// frames of a character share one canvas and one bottom-centre anchor, so switching frames never moves the feet.
/// Plain C# on <see cref="PixelImage"/>, so it is unit tested.
/// </summary>
public static class ProceduralFrameGenerator
{
    /// <summary>
    /// Generates Idle, Move, Attack (and Cast when the profile has one) for <paramref name="sprite"/> (premultiplied,
    /// cropped). <paramref name="offsetY"/> is the sprite's configured Y offset, kept in the origin.
    /// </summary>
    public static FrameImageSet Generate(PixelImage sprite, AnimationProfile profile, int offsetY)
    {
        ArgumentNullException.ThrowIfNull(sprite);
        ArgumentNullException.ThrowIfNull(profile);

        FrameSpec[] idle = IdleSpecs(profile);
        FrameSpec[] move = MoveSpecs(profile);
        FrameSpec[] attack = AttackSpecs(profile);
        FrameSpec[]? cast = profile.CastDuration > 0f ? CastSpecs(profile) : null;

        // The canvas fits every frame around one anchor column (its centre, so flipping keeps the anchor in place).
        int half = 0;
        int height = 0;
        Measure(sprite, idle, ref half, ref height);
        Measure(sprite, move, ref half, ref height);
        Measure(sprite, attack, ref half, ref height);
        if (cast is not null)
        {
            Measure(sprite, cast, ref half, ref height);
        }

        int canvasWidth = (2 * half) + 1;
        int baseOriginFromBottom = (sprite.Height - 1) - ((sprite.Height / 2) + offsetY);
        var origin = new Point(half, height - 1 - baseOriginFromBottom);
        int bodyTopOffset = origin.Y - (height - sprite.Height);

        return new FrameImageSet(
            Render(sprite, idle, canvasWidth, height),
            Render(sprite, move, canvasWidth, height),
            Render(sprite, attack, canvasWidth, height),
            cast is null ? null : Render(sprite, cast, canvasWidth, height),
            origin,
            bodyTopOffset);
    }

    /// <summary>Squash (negative) or stretch (positive) by whole rows; the width changes by half as many columns the other way.</summary>
    public static PixelImage SquashStretch(PixelImage image, int rowDelta)
    {
        if (rowDelta == 0)
        {
            return image;
        }

        PixelImage rows = ResizeRows(image, rowDelta);
        return ResizeColumns(rows, -rowDelta / 2);
    }

    /// <summary>
    /// Adds (positive) or removes (negative) |<paramref name="delta"/>| evenly spread rows by duplicating or dropping
    /// them. The bottom row (the feet) is never touched, so the sprite stays anchored.
    /// </summary>
    public static PixelImage ResizeRows(PixelImage image, int delta)
    {
        int candidates = image.Height - 1;
        int count = Math.Min(Math.Abs(delta), Math.Max(0, candidates - 1));
        if (count == 0)
        {
            return image;
        }

        int[] repeats = EvenRepeats(image.Height, candidates, count, delta > 0);
        int newHeight = image.Height + (delta > 0 ? count : -count);
        var result = new PixelImage(image.Width, newHeight);
        int y = 0;
        for (int row = 0; row < image.Height; row++)
        {
            for (int r = 0; r < repeats[row]; r++)
            {
                Array.Copy(image.Pixels, row * image.Width, result.Pixels, y * image.Width, image.Width);
                y++;
            }
        }

        return result;
    }

    /// <summary>Adds (positive) or removes (negative) |<paramref name="delta"/>| evenly spread columns.</summary>
    public static PixelImage ResizeColumns(PixelImage image, int delta)
    {
        int count = Math.Min(Math.Abs(delta), Math.Max(0, image.Width - 1));
        if (count == 0)
        {
            return image;
        }

        int[] repeats = EvenRepeats(image.Width, image.Width, count, delta > 0);
        int newWidth = image.Width + (delta > 0 ? count : -count);
        var result = new PixelImage(newWidth, image.Height);
        int x = 0;
        for (int column = 0; column < image.Width; column++)
        {
            for (int r = 0; r < repeats[column]; r++)
            {
                for (int y = 0; y < image.Height; y++)
                {
                    result[x, y] = image[column, y];
                }

                x++;
            }
        }

        return result;
    }

    /// <summary>Row shift of a lean: the top row moves by about <paramref name="lean"/>, the bottom row by 0.</summary>
    public static int LeanShift(int lean, int row, int height) =>
        height <= 1 ? 0 : (int)MathF.Round(lean * (height - 1 - row) / (float)(height - 1));

    // How many times each line (row or column) is copied: 1 normally, 2 for duplicated lines, 0 for removed ones.
    // The chosen lines are spread evenly over the first `candidates` lines.
    private static int[] EvenRepeats(int length, int candidates, int count, bool duplicate)
    {
        var repeats = new int[length];
        Array.Fill(repeats, 1);
        for (int i = 0; i < count; i++)
        {
            int line = (int)((i + 0.5f) * candidates / count);
            repeats[Math.Min(line, candidates - 1)] = duplicate ? 2 : 0;
        }

        return repeats;
    }

    private static void Measure(PixelImage sprite, FrameSpec[] specs, ref int half, ref int height)
    {
        foreach (FrameSpec spec in specs)
        {
            PixelImage deformed = SquashStretch(sprite, spec.RowDelta);
            int anchor = deformed.Width / 2;
            int left = anchor + Math.Max(0, -spec.Lean) + Math.Max(0, -spec.OffsetX);
            int right = (deformed.Width - 1 - anchor) + Math.Max(0, spec.Lean) + Math.Max(0, spec.OffsetX);
            half = Math.Max(half, Math.Max(left, right));
            height = Math.Max(height, deformed.Height + Math.Max(0, spec.RaiseY));
        }
    }

    private static PixelImage[] Render(PixelImage sprite, FrameSpec[] specs, int canvasWidth, int canvasHeight)
    {
        var frames = new PixelImage[specs.Length];
        for (int i = 0; i < specs.Length; i++)
        {
            frames[i] = RenderFrame(sprite, specs[i], canvasWidth, canvasHeight);
        }

        return frames;
    }

    private static PixelImage RenderFrame(PixelImage sprite, FrameSpec spec, int canvasWidth, int canvasHeight)
    {
        PixelImage deformed = SquashStretch(sprite, spec.RowDelta);
        var canvas = new PixelImage(canvasWidth, canvasHeight);
        int left = (canvasWidth / 2) - (deformed.Width / 2) + spec.OffsetX;
        int bottom = canvasHeight - 1 - Math.Max(0, spec.RaiseY);
        int top = bottom - (deformed.Height - 1);

        for (int row = 0; row < deformed.Height; row++)
        {
            int shift = LeanShift(spec.Lean, row, deformed.Height);
            int y = top + row;
            for (int column = 0; column < deformed.Width; column++)
            {
                Color pixel = deformed[column, row];
                if (pixel.A != 0)
                {
                    canvas[left + column + shift, y] = pixel;
                }
            }
        }

        return canvas;
    }

    private static FrameSpec[] IdleSpecs(AnimationProfile p) => p.Archetype == AnimationArchetype.Hover
        ? new[] { new FrameSpec(), new FrameSpec(RowDelta: p.IdleAmplitude) }
        : new[] { new FrameSpec(), new FrameSpec(RowDelta: -p.IdleAmplitude) };

    // Walkers: contact squash, passing bob with a lean, and the same on the other foot.
    // Hover: a constant forward lean with a small stretch / squash cycle (the bob is the hover offset).
    private static FrameSpec[] MoveSpecs(AnimationProfile p) => p.Archetype == AnimationArchetype.Hover
        ? new[]
        {
            new FrameSpec(Lean: p.MoveLean),
            new FrameSpec(RowDelta: p.MoveSquashRows, Lean: p.MoveLean),
            new FrameSpec(Lean: p.MoveLean),
            new FrameSpec(RowDelta: -p.MoveSquashRows, Lean: p.MoveLean),
        }
        : new[]
        {
            new FrameSpec(RowDelta: -p.MoveSquashRows),
            new FrameSpec(Lean: p.MoveLean, RaiseY: p.MoveBobHeight),
            new FrameSpec(RowDelta: -p.MoveSquashRows),
            new FrameSpec(Lean: -p.MoveLean, RaiseY: p.MoveBobHeight),
        };

    // Wind-up (squash, lean back), strike (stretch, lean and step forward), recover.
    private static FrameSpec[] AttackSpecs(AnimationProfile p) => new[]
    {
        new FrameSpec(RowDelta: -p.AttackSquashRows, Lean: -p.AttackLean),
        new FrameSpec(RowDelta: p.AttackStretchRows, Lean: p.AttackLean, OffsetX: 1),
        new FrameSpec(),
    };

    private static FrameSpec[] CastSpecs(AnimationProfile p) => new[]
    {
        new FrameSpec(RowDelta: p.CastStretchRows),
        new FrameSpec(),
    };
}
