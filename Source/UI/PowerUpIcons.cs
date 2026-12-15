using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.UI;

/// <summary>
/// Shared 7x7 icons drawn from rectangles, used by both the HUD and the pickups on the ground so they always match.
/// Power-up icons are drawn in their pickup color inside a white-bordered dark frame; the element icon is a diamond.
/// Patterns are turned into horizontal runs once, so drawing is a few rectangles per icon.
/// </summary>
public sealed class PowerUpIcons
{
    private const char Filled = '#';

    // Indexed by PowerUpType: FireRate (double chevron), Damage (sword), ExtraProjectile (fan of three shots),
    // Clone (two overlapping squares), Regeneration (plus).
    private static readonly string[][] PowerUpPatterns =
    {
        new[] { "#..#...", ".#..#..", "..#..#.", "...#..#", "..#..#.", ".#..#..", "#..#..." },
        new[] { ".....##", "....###", "...###.", "#.###..", ".###...", ".##....", "#..#..." },
        new[] { "#..#..#", ".#.#.#.", "..###..", "...#...", "..###..", "..###..", "......." },
        new[] { "####...", "#..#...", "#..####", "####..#", "...#..#", "...#..#", "...####" },
        new[] { "..###..", "..###..", "#######", "#######", "#######", "..###..", "..###.." },
    };

    private static readonly string[] ElementPattern =
        { "...#...", "..###..", ".#####.", "#######", ".#####.", "..###..", "...#..." };

    private readonly Texture2D _pixel;
    private readonly Rectangle[][] _powerUpRuns;
    private readonly Rectangle[] _elementRuns;

    /// <summary>Creates the icon set using a 1x1 white texture.</summary>
    public PowerUpIcons(Texture2D pixel)
    {
        ArgumentNullException.ThrowIfNull(pixel);
        _pixel = pixel;

        _powerUpRuns = new Rectangle[PowerUpPatterns.Length][];
        for (int i = 0; i < PowerUpPatterns.Length; i++)
        {
            _powerUpRuns[i] = BuildRuns(PowerUpPatterns[i]);
        }

        _elementRuns = BuildRuns(ElementPattern);
    }

    /// <summary>Side of a framed power-up icon at <paramref name="scale"/>.</summary>
    public static int FramedSize(int scale) =>
        (GameConfig.UI.IconPatternSize + (2 * (GameConfig.UI.IconFrameBorder + GameConfig.UI.IconFramePadding))) * scale;

    /// <summary>Side of a bare icon at <paramref name="scale"/>.</summary>
    public static int IconSize(int scale) => GameConfig.UI.IconPatternSize * scale;

    /// <summary>Draws the framed icon of <paramref name="type"/> with its top-left corner at <paramref name="topLeft"/>.</summary>
    public void DrawPowerUp(SpriteBatch spriteBatch, PowerUpType type, Point topLeft, int scale, float alpha = 1f)
    {
        int size = FramedSize(scale);
        int border = GameConfig.UI.IconFrameBorder * scale;
        var frame = new Rectangle(topLeft.X, topLeft.Y, size, size);

        spriteBatch.Draw(_pixel, frame, GameConfig.UI.IconFrameBorderColor * alpha);
        spriteBatch.Draw(
            _pixel,
            new Rectangle(frame.X + border, frame.Y + border, size - (2 * border), size - (2 * border)),
            GameConfig.UI.IconFrameBackColor * alpha);

        int inset = (GameConfig.UI.IconFrameBorder + GameConfig.UI.IconFramePadding) * scale;
        DrawRuns(spriteBatch, _powerUpRuns[(int)type], new Point(topLeft.X + inset, topLeft.Y + inset), scale,
            GameConfig.PowerUps.GetColor(type) * alpha);
    }

    /// <summary>Draws the element diamond in the element's color with its top-left corner at <paramref name="topLeft"/>.</summary>
    public void DrawElement(SpriteBatch spriteBatch, Element element, Point topLeft, int scale, float alpha = 1f) =>
        DrawRuns(spriteBatch, _elementRuns, topLeft, scale, PlaceholderTextures.GetElementColor(element) * alpha);

    private void DrawRuns(SpriteBatch spriteBatch, Rectangle[] runs, Point origin, int scale, Color color)
    {
        for (int i = 0; i < runs.Length; i++)
        {
            Rectangle run = runs[i];
            spriteBatch.Draw(
                _pixel,
                new Rectangle(origin.X + (run.X * scale), origin.Y + (run.Y * scale), run.Width * scale, run.Height * scale),
                color);
        }
    }

    // One rectangle per horizontal run of filled cells, in pattern units.
    private static Rectangle[] BuildRuns(string[] rows)
    {
        int count = 0;
        var buffer = new Rectangle[GameConfig.UI.IconPatternSize * GameConfig.UI.IconPatternSize];
        for (int y = 0; y < rows.Length; y++)
        {
            string row = rows[y];
            int x = 0;
            while (x < row.Length)
            {
                if (row[x] != Filled)
                {
                    x++;
                    continue;
                }

                int start = x;
                while (x < row.Length && row[x] == Filled)
                {
                    x++;
                }

                buffer[count] = new Rectangle(start, y, x - start, 1);
                count++;
            }
        }

        return buffer.AsSpan(0, count).ToArray();
    }
}
