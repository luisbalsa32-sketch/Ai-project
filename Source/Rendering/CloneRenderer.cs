using System;
using AIGame.Core;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>Draws clones as smaller, semi-transparent copies of the player placeholder in the current element color.</summary>
public sealed class CloneRenderer
{
    private readonly Texture2D _pixel;

    /// <summary>Creates the renderer using a 1x1 white texture.</summary>
    public CloneRenderer(Texture2D pixel)
    {
        _pixel = pixel;
    }

    /// <summary>Draws the clones. Call inside a camera-transformed batch.</summary>
    public void Draw(SpriteBatch spriteBatch, CloneSystem clones, Player player, Rectangle visibleWorld)
    {
        int size = GameConfig.PowerUps.CloneDrawSize;
        Color color = PlaceholderTextures.GetElementColor(player.Element) * GameConfig.PowerUps.CloneAlpha;

        for (int i = 0; i < clones.ActiveCount; i++)
        {
            Clone clone = clones.GetActive(i);
            var bounds = new Rectangle(
                (int)MathF.Round(clone.Position.X) - (size / 2), (int)MathF.Round(clone.Position.Y) - (size / 2), size, size);
            if (visibleWorld.Intersects(bounds))
            {
                spriteBatch.Draw(_pixel, bounds, color);
            }
        }
    }
}
