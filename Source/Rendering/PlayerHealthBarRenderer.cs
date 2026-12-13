using System;
using AIGame.Core;
using AIGame.Entities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>Temporary player HP bar in the top-left corner (screen space) until the real HUD exists.</summary>
public sealed class PlayerHealthBarRenderer
{
    private readonly Texture2D _pixel;

    /// <summary>Creates the renderer using a 1x1 white texture.</summary>
    public PlayerHealthBarRenderer(Texture2D pixel)
    {
        _pixel = pixel;
    }

    /// <summary>Draws the bar. Call inside a batch without the camera transform.</summary>
    public void Draw(SpriteBatch spriteBatch, Player player)
    {
        int border = GameConfig.UI.PlayerHpBarBorder;
        var outer = new Rectangle(
            GameConfig.UI.PlayerHpBarX,
            GameConfig.UI.PlayerHpBarY,
            GameConfig.UI.PlayerHpBarWidth,
            GameConfig.UI.PlayerHpBarHeight);
        var inner = new Rectangle(outer.X + border, outer.Y + border, outer.Width - (2 * border), outer.Height - (2 * border));

        float ratio = player.MaxHp > 0f ? Math.Clamp(player.Hp / player.MaxHp, 0f, 1f) : 0f;
        int fillWidth = (int)MathF.Ceiling(inner.Width * ratio);

        spriteBatch.Draw(_pixel, outer, GameConfig.UI.PlayerHpBarBorderColor);
        spriteBatch.Draw(_pixel, inner, GameConfig.UI.PlayerHpBarBackColor);
        spriteBatch.Draw(_pixel, new Rectangle(inner.X, inner.Y, fillWidth, inner.Height), GameConfig.UI.PlayerHpBarFillColor);
    }
}
