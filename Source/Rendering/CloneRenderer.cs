using System;
using AIGame.Core;
using AIGame.Entities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>Draws a clone placeholder: a smaller, semi-transparent square in the player's element color.</summary>
public sealed class CloneRenderer
{
    private readonly Texture2D _pixel;

    /// <summary>Creates the renderer using a 1x1 white texture.</summary>
    public CloneRenderer(Texture2D pixel)
    {
        _pixel = pixel;
    }

    /// <summary>Area covered by a clone placeholder, for culling.</summary>
    public static Rectangle GetPlaceholderBounds(Clone clone)
    {
        int size = GameConfig.PowerUps.CloneDrawSize;
        return new Rectangle(
            (int)MathF.Round(clone.Position.X) - (size / 2), (int)MathF.Round(clone.Position.Y) - (size / 2), size, size);
    }

    /// <summary>Draws one clone placeholder. Call inside a camera-transformed batch.</summary>
    public void DrawPlaceholder(SpriteBatch spriteBatch, Clone clone, Player player)
    {
        Color color = PlaceholderTextures.GetElementColor(player.Element) * GameConfig.PowerUps.CloneAlpha;
        spriteBatch.Draw(_pixel, GetPlaceholderBounds(clone), color);
    }
}
