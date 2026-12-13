using AIGame.Core;
using AIGame.Entities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>Draws the placeholder player: a square in its element color plus a line in the aim direction.</summary>
public sealed class PlayerRenderer
{
    // Rotate the 1x1 pixel around the middle of its left edge, so the line starts at the player's centre.
    private static readonly Vector2 AimMarkerOrigin = new(0f, 0.5f);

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
        var center = new Point((int)System.MathF.Round(player.Position.X), (int)System.MathF.Round(player.Position.Y));
        var body = new Rectangle(center.X - (size / 2), center.Y - (size / 2), size, size);
        spriteBatch.Draw(_pixel, body, PlaceholderTextures.GetElementColor(player.Element));

        float rotation = System.MathF.Atan2(player.AimDirection.Y, player.AimDirection.X);
        var scale = new Vector2(GameConfig.UI.AimMarkerLength, GameConfig.UI.AimMarkerThickness);
        spriteBatch.Draw(
            _pixel, center.ToVector2(), null, GameConfig.UI.AimMarkerColor, rotation, AimMarkerOrigin, scale, SpriteEffects.None, 0f);
    }
}
