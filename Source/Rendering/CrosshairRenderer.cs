using AIGame.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>Draws a small cross at the mouse world position, to check that aiming is correct.</summary>
public sealed class CrosshairRenderer
{
    private readonly Texture2D _pixel;

    /// <summary>Creates the renderer using a 1x1 white texture.</summary>
    public CrosshairRenderer(Texture2D pixel)
    {
        _pixel = pixel;
    }

    /// <summary>Draws the cross centred on <paramref name="worldPosition"/>. Call inside a camera-transformed batch.</summary>
    public void Draw(SpriteBatch spriteBatch, Vector2 worldPosition)
    {
        int size = GameConfig.UI.CrosshairSize;
        int thickness = GameConfig.UI.CrosshairThickness;
        int half = size / 2;
        int x = (int)System.MathF.Floor(worldPosition.X);
        int y = (int)System.MathF.Floor(worldPosition.Y);

        spriteBatch.Draw(_pixel, new Rectangle(x - half, y - (thickness / 2), size, thickness), GameConfig.UI.CrosshairColor);
        spriteBatch.Draw(_pixel, new Rectangle(x - (thickness / 2), y - half, thickness, size), GameConfig.UI.CrosshairColor);
    }
}
