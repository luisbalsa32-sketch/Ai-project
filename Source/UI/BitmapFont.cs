using System;
using AIGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.UI;

/// <summary>
/// Pixel-art 5x7 font made in code. All glyphs live in one white atlas texture built at startup, so text can be
/// tinted with any color. Lowercase letters are drawn as uppercase (except 'x', which has its own small glyph for
/// stack counts) and unknown characters as a box. Drawing takes spans, so it never allocates.
/// </summary>
public sealed class BitmapFont : IDisposable
{
    private const char Filled = '#';
    private const int AsciiCount = 128;

    // Each glyph: its character and 7 rows of 5 columns, '#' = filled. The first entry is the unknown-character box.
    private static readonly (char Character, string[] Rows)[] Glyphs =
    {
        ('\0', new[] { "#####", "#...#", "#...#", "#...#", "#...#", "#...#", "#####" }),
        (' ', new[] { ".....", ".....", ".....", ".....", ".....", ".....", "....." }),
        ('A', new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" }),
        ('B', new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." }),
        ('C', new[] { ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###." }),
        ('D', new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." }),
        ('E', new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" }),
        ('F', new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." }),
        ('G', new[] { ".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".####" }),
        ('H', new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" }),
        ('I', new[] { ".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###." }),
        ('J', new[] { "..###", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##.." }),
        ('K', new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" }),
        ('L', new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" }),
        ('M', new[] { "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#" }),
        ('N', new[] { "#...#", "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#" }),
        ('O', new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." }),
        ('P', new[] { "####.", "#...#", "#...#", "####.", "#....", "#....", "#...." }),
        ('Q', new[] { ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#" }),
        ('R', new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" }),
        ('S', new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." }),
        ('T', new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." }),
        ('U', new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." }),
        ('V', new[] { "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.." }),
        ('W', new[] { "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "#.#.#", ".#.#." }),
        ('X', new[] { "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#" }),
        ('Y', new[] { "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.." }),
        ('Z', new[] { "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####" }),
        ('0', new[] { ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###." }),
        ('1', new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." }),
        ('2', new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####" }),
        ('3', new[] { "#####", "...#.", "..#..", "...#.", "....#", "#...#", ".###." }),
        ('4', new[] { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." }),
        ('5', new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." }),
        ('6', new[] { "..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###." }),
        ('7', new[] { "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..." }),
        ('8', new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." }),
        ('9', new[] { ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.." }),
        ('.', new[] { ".....", ".....", ".....", ".....", ".....", ".##..", ".##.." }),
        (',', new[] { ".....", ".....", ".....", ".....", ".##..", "..#..", ".#..." }),
        (':', new[] { ".....", ".##..", ".##..", ".....", ".##..", ".##..", "....." }),
        (';', new[] { ".....", ".##..", ".##..", ".....", ".##..", "..#..", ".#..." }),
        ('!', new[] { "..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#.." }),
        ('?', new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.." }),
        ('-', new[] { ".....", ".....", ".....", "#####", ".....", ".....", "....." }),
        ('+', new[] { ".....", "..#..", "..#..", "#####", "..#..", "..#..", "....." }),
        ('x', new[] { ".....", ".....", "#...#", ".#.#.", "..#..", ".#.#.", "#...#" }),
        ('%', new[] { "##..#", "##..#", "...#.", "..#..", ".#...", "#..##", "#..##" }),
        ('/', new[] { "....#", "....#", "...#.", "..#..", ".#...", "#....", "#...." }),
        ('(', new[] { "...#.", "..#..", ".#...", ".#...", ".#...", "..#..", "...#." }),
        (')', new[] { ".#...", "..#..", "...#.", "...#.", "...#.", "..#..", ".#..." }),
        ('[', new[] { ".###.", ".#...", ".#...", ".#...", ".#...", ".#...", ".###." }),
        (']', new[] { ".###.", "...#.", "...#.", "...#.", "...#.", "...#.", ".###." }),
        ('<', new[] { "...#.", "..#..", ".#...", "#....", ".#...", "..#..", "...#." }),
        ('>', new[] { ".#...", "..#..", "...#.", "....#", "...#.", "..#..", ".#..." }),
        ('=', new[] { ".....", ".....", "#####", ".....", "#####", ".....", "....." }),
        ('\'', new[] { "..#..", "..#..", ".#...", ".....", ".....", ".....", "....." }),
        ('"', new[] { ".#.#.", ".#.#.", ".#.#.", ".....", ".....", ".....", "....." }),
        ('*', new[] { ".....", "..#..", "#.#.#", ".###.", "#.#.#", "..#..", "....." }),
    };

    private const int UnknownGlyph = 0;

    private readonly Texture2D _atlas;
    private readonly int[] _glyphByChar = new int[AsciiCount];

    /// <summary>Builds the atlas texture on <paramref name="graphicsDevice"/>. Call once at startup.</summary>
    public BitmapFont(GraphicsDevice graphicsDevice)
    {
        ArgumentNullException.ThrowIfNull(graphicsDevice);

        int width = GameConfig.UI.GlyphWidth;
        int height = GameConfig.UI.GlyphHeight;
        int atlasWidth = Glyphs.Length * width;
        var pixels = new Color[atlasWidth * height];

        Array.Fill(_glyphByChar, UnknownGlyph);
        for (int g = 0; g < Glyphs.Length; g++)
        {
            (char character, string[] rows) = Glyphs[g];
            if (g != UnknownGlyph)
            {
                _glyphByChar[character] = g;
            }

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (rows[y][x] == Filled)
                    {
                        pixels[(y * atlasWidth) + (g * width) + x] = Color.White;
                    }
                }
            }
        }

        // Lowercase letters share the uppercase glyphs, except 'x' which keeps its own.
        for (char c = 'a'; c <= 'z'; c++)
        {
            if (c != 'x')
            {
                _glyphByChar[c] = _glyphByChar[char.ToUpperInvariant(c)];
            }
        }

        _atlas = new Texture2D(graphicsDevice, atlasWidth, height);
        _atlas.SetData(pixels);
    }

    /// <summary>Height of one line of text at <paramref name="scale"/>.</summary>
    public static int LineHeight(int scale) => GameConfig.UI.GlyphHeight * scale;

    /// <summary>Size in virtual pixels of <paramref name="text"/> drawn at <paramref name="scale"/>.</summary>
    public static Point MeasureString(ReadOnlySpan<char> text, int scale = 1)
    {
        if (text.IsEmpty)
        {
            return new Point(0, LineHeight(scale));
        }

        int advance = (GameConfig.UI.GlyphWidth + GameConfig.UI.GlyphSpacing) * scale;
        return new Point((text.Length * advance) - (GameConfig.UI.GlyphSpacing * scale), LineHeight(scale));
    }

    /// <summary>Draws <paramref name="text"/> with its top-left corner at <paramref name="position"/>.</summary>
    public void DrawString(
        SpriteBatch spriteBatch, ReadOnlySpan<char> text, Vector2 position, Color color, int scale = 1, bool shadow = false)
    {
        int x = (int)MathF.Round(position.X);
        int y = (int)MathF.Round(position.Y);

        if (shadow)
        {
            int offset = GameConfig.UI.ShadowOffset;
            Color shadowColor = GameConfig.UI.ShadowColor * (color.A / 255f);
            DrawGlyphs(spriteBatch, text, x + offset, y + offset, shadowColor, scale);
        }

        DrawGlyphs(spriteBatch, text, x, y, color, scale);
    }

    /// <summary>Draws <paramref name="text"/> centred horizontally on <paramref name="centerX"/>, top at <paramref name="y"/>.</summary>
    public void DrawStringCentered(
        SpriteBatch spriteBatch, ReadOnlySpan<char> text, int centerX, int y, Color color, int scale = 1, bool shadow = false)
    {
        int width = MeasureString(text, scale).X;
        DrawString(spriteBatch, text, new Vector2(centerX - (width / 2), y), color, scale, shadow);
    }

    /// <summary>Draws <paramref name="text"/> so it ends at <paramref name="rightX"/>, top at <paramref name="y"/>.</summary>
    public void DrawStringRight(
        SpriteBatch spriteBatch, ReadOnlySpan<char> text, int rightX, int y, Color color, int scale = 1, bool shadow = false)
    {
        int width = MeasureString(text, scale).X;
        DrawString(spriteBatch, text, new Vector2(rightX - width, y), color, scale, shadow);
    }

    public void Dispose() => _atlas.Dispose();

    private void DrawGlyphs(SpriteBatch spriteBatch, ReadOnlySpan<char> text, int x, int y, Color color, int scale)
    {
        int width = GameConfig.UI.GlyphWidth;
        int height = GameConfig.UI.GlyphHeight;
        int advance = (width + GameConfig.UI.GlyphSpacing) * scale;

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c != ' ')
            {
                int glyph = c < AsciiCount ? _glyphByChar[c] : UnknownGlyph;
                var source = new Rectangle(glyph * width, 0, width, height);
                var destination = new Rectangle(x, y, width * scale, height * scale);
                spriteBatch.Draw(_atlas, destination, source, color);
            }

            x += advance;
        }
    }
}
