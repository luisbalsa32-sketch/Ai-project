using AIGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>Infinite checkerboard background. Only tiles inside the visible world rectangle are drawn.</summary>
public sealed class WorldGridRenderer
{
    private readonly Texture2D _pixel;

    /// <summary>Creates the renderer using a 1x1 white texture.</summary>
    public WorldGridRenderer(Texture2D pixel)
    {
        _pixel = pixel;
    }

    /// <summary>Draws the tiles overlapping <paramref name="visibleWorld"/>. Call inside a camera-transformed batch.</summary>
    public void Draw(SpriteBatch spriteBatch, Rectangle visibleWorld)
    {
        int tileSize = GameConfig.Camera.BackgroundTileSize;
        int firstColumn = FloorDivide(visibleWorld.Left, tileSize);
        int lastColumn = FloorDivide(visibleWorld.Right - 1, tileSize);
        int firstRow = FloorDivide(visibleWorld.Top, tileSize);
        int lastRow = FloorDivide(visibleWorld.Bottom - 1, tileSize);

        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                Color color = ((column + row) & 1) == 0
                    ? GameConfig.Camera.BackgroundTileColorA
                    : GameConfig.Camera.BackgroundTileColorB;
                spriteBatch.Draw(_pixel, new Rectangle(column * tileSize, row * tileSize, tileSize, tileSize), color);
            }
        }
    }

    /// <summary>Integer division rounded toward negative infinity, so negative world coordinates tile correctly.</summary>
    private static int FloorDivide(int value, int divisor) =>
        value >= 0 ? value / divisor : ((value + 1) / divisor) - 1;
}
