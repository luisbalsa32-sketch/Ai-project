using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>
/// Tiny 3x5 block font drawn with rectangles, used until a real font exists. Supports the uppercase
/// letters needed by the placeholder screens and space; unknown characters draw as blanks.
/// </summary>
public static class BlockText
{
    private const int GlyphColumns = 3;
    private const int GlyphRows = 5;
    private const int Advance = GlyphColumns + 1;
    private const int TopLeftBit = (GlyphColumns * GlyphRows) - 1;

    /// <summary>Width in virtual pixels of <paramref name="text"/> at the given cell size.</summary>
    public static int MeasureWidth(string text, int cellSize) =>
        text.Length == 0 ? 0 : ((text.Length * Advance) - 1) * cellSize;

    /// <summary>Height in virtual pixels of one line at the given cell size.</summary>
    public static int MeasureHeight(int cellSize) => GlyphRows * cellSize;

    /// <summary>Draws <paramref name="text"/> with its top-left corner at <paramref name="position"/>.</summary>
    public static void Draw(SpriteBatch spriteBatch, Texture2D pixel, string text, Point position, int cellSize, Color color)
    {
        for (int i = 0; i < text.Length; i++)
        {
            DrawGlyph(spriteBatch, pixel, GetGlyph(text[i]), position.X + (i * Advance * cellSize), position.Y, cellSize, color);
        }
    }

    /// <summary>Draws <paramref name="text"/> horizontally centred on the virtual width.</summary>
    public static void DrawCentered(SpriteBatch spriteBatch, Texture2D pixel, string text, int virtualWidth, int y, int cellSize, Color color)
    {
        int x = (virtualWidth - MeasureWidth(text, cellSize)) / 2;
        Draw(spriteBatch, pixel, text, new Point(x, y), cellSize, color);
    }

    /// <summary>Draws <paramref name="text"/> centred, cycling through <paramref name="palette"/> for each letter.</summary>
    public static void DrawCenteredMulticolor(
        SpriteBatch spriteBatch, Texture2D pixel, string text, int virtualWidth, int y, int cellSize, Color[] palette)
    {
        int x = (virtualWidth - MeasureWidth(text, cellSize)) / 2;
        for (int i = 0; i < text.Length; i++)
        {
            Color color = palette[i % palette.Length];
            DrawGlyph(spriteBatch, pixel, GetGlyph(text[i]), x + (i * Advance * cellSize), y, cellSize, color);
        }
    }

    private static void DrawGlyph(SpriteBatch spriteBatch, Texture2D pixel, int glyph, int x, int y, int cellSize, Color color)
    {
        for (int row = 0; row < GlyphRows; row++)
        {
            for (int column = 0; column < GlyphColumns; column++)
            {
                int bit = TopLeftBit - ((row * GlyphColumns) + column);
                if ((glyph & (1 << bit)) != 0)
                {
                    var cell = new Rectangle(x + (column * cellSize), y + (row * cellSize), cellSize, cellSize);
                    spriteBatch.Draw(pixel, cell, color);
                }
            }
        }
    }

    // Each glyph is 5 rows of 3 bits, top row first, left column as the highest bit of the row.
    private static int GetGlyph(char c) => c switch
    {
        'A' => 0b010_101_111_101_101,
        'C' => 0b111_100_100_100_111,
        'D' => 0b110_101_101_101_110,
        'E' => 0b111_100_110_100_111,
        'G' => 0b111_100_101_101_111,
        'H' => 0b101_101_111_101_101,
        'I' => 0b111_010_010_010_111,
        'L' => 0b100_100_100_100_111,
        'M' => 0b101_111_101_101_101,
        'N' => 0b110_101_101_101_101,
        'O' => 0b111_101_101_101_111,
        'P' => 0b110_101_110_100_100,
        'R' => 0b110_101_110_101_101,
        'S' => 0b011_100_010_001_110,
        'T' => 0b111_010_010_010_010,
        'U' => 0b101_101_101_101_111,
        'V' => 0b101_101_101_101_010,
        'Y' => 0b101_101_010_010_010,
        _ => 0,
    };
}
