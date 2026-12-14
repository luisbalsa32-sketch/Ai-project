using AIGame.Core;
using AIGame.Entities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>Square in the player's current element color, drawn to the right of the temporary HP bar.</summary>
public sealed class ElementIndicatorRenderer
{
    private readonly Texture2D _pixel;

    /// <summary>Creates the renderer using a 1x1 white texture.</summary>
    public ElementIndicatorRenderer(Texture2D pixel)
    {
        _pixel = pixel;
    }

    /// <summary>Draws the indicator. Call inside a batch without the camera transform.</summary>
    public void Draw(SpriteBatch spriteBatch, Player player)
    {
        int size = GameConfig.UI.ElementIndicatorSize;
        int x = GameConfig.UI.PlayerHpBarX + GameConfig.UI.PlayerHpBarWidth + GameConfig.UI.ElementIndicatorGap;
        int y = GameConfig.UI.PlayerHpBarY + ((GameConfig.UI.PlayerHpBarHeight - size) / 2);
        spriteBatch.Draw(_pixel, new Rectangle(x, y, size, size), PlaceholderTextures.GetElementColor(player.Element));
    }
}
