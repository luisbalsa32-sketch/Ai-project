using AIGame.Core;
using AIGame.Entities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>Draws the placeholder player: a square in its element color.</summary>
public sealed class PlayerRenderer
{
    private readonly Texture2D _pixel;

    /// <summary>Creates the renderer using a 1x1 white texture.</summary>
    public PlayerRenderer(Texture2D pixel)
    {
        _pixel = pixel;
    }

    /// <summary>Draws the player. Call inside a camera-transformed batch.</summary>
    public void Draw(SpriteBatch spriteBatch, Player player)
    {
        int size = GameConfig.Player.DrawSize;
        int x = (int)System.MathF.Round(player.Position.X) - (size / 2);
        int y = (int)System.MathF.Round(player.Position.Y) - (size / 2);
        spriteBatch.Draw(_pixel, new Rectangle(x, y, size, size), PlaceholderTextures.GetElementColor(player.Element));
    }
}
