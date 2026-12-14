using System;
using AIGame.Core;
using AIGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>Temporary boss HP bar at the top centre (screen space, below the debug phase bar), only while Lethora is alive.</summary>
public sealed class BossHealthBarRenderer
{
    private readonly Texture2D _pixel;

    /// <summary>Creates the renderer using a 1x1 white texture.</summary>
    public BossHealthBarRenderer(Texture2D pixel)
    {
        _pixel = pixel;
    }

    /// <summary>Draws the bar. Call inside a batch without the camera transform.</summary>
    public void Draw(SpriteBatch spriteBatch, BossController boss)
    {
        if (!boss.IsBossAlive)
        {
            return;
        }

        int border = GameConfig.UI.BossHpBarBorder;
        int width = GameConfig.UI.BossHpBarWidth;
        var outer = new Rectangle(
            (GameConfig.Display.VirtualWidth - width) / 2,
            GameConfig.UI.BossHpBarY,
            width,
            GameConfig.UI.BossHpBarHeight);
        var inner = new Rectangle(outer.X + border, outer.Y + border, outer.Width - (2 * border), outer.Height - (2 * border));

        float ratio = boss.BossMaxHp > 0f ? Math.Clamp(boss.BossHp / boss.BossMaxHp, 0f, 1f) : 0f;
        int fillWidth = (int)MathF.Ceiling(inner.Width * ratio);

        spriteBatch.Draw(_pixel, outer, GameConfig.UI.BossHpBarBorderColor);
        spriteBatch.Draw(_pixel, inner, GameConfig.UI.BossHpBarBackColor);
        spriteBatch.Draw(_pixel, new Rectangle(inner.X, inner.Y, fillWidth, inner.Height), GameConfig.UI.BossHpBarFillColor);
    }
}
