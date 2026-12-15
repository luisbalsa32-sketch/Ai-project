using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>Draws a one-pixel circle outline with the midpoint algorithm (whole pixels, nothing allocated).</summary>
public static class PixelCircle
{
    /// <summary>Draws the outline of radius <paramref name="radius"/> around (<paramref name="cx"/>, <paramref name="cy"/>).</summary>
    public static void Draw(SpriteBatch spriteBatch, Texture2D pixel, int cx, int cy, int radius, Color color)
    {
        if (radius <= 0)
        {
            spriteBatch.Draw(pixel, new Rectangle(cx, cy, 1, 1), color);
            return;
        }

        int x = radius;
        int y = 0;
        int error = 1 - radius;
        while (x >= y)
        {
            Plot(spriteBatch, pixel, cx + x, cy + y, color);
            Plot(spriteBatch, pixel, cx - x, cy + y, color);
            Plot(spriteBatch, pixel, cx + x, cy - y, color);
            Plot(spriteBatch, pixel, cx - x, cy - y, color);
            Plot(spriteBatch, pixel, cx + y, cy + x, color);
            Plot(spriteBatch, pixel, cx - y, cy + x, color);
            Plot(spriteBatch, pixel, cx + y, cy - x, color);
            Plot(spriteBatch, pixel, cx - y, cy - x, color);
            y++;
            if (error < 0)
            {
                error += (2 * y) + 1;
            }
            else
            {
                x--;
                error += (2 * (y - x)) + 1;
            }
        }
    }

    private static void Plot(SpriteBatch spriteBatch, Texture2D pixel, int x, int y, Color color) =>
        spriteBatch.Draw(pixel, new Rectangle(x, y, 1, 1), color);
}
