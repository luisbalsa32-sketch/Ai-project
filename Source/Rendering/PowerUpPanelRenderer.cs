using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>
/// Temporary power-up panel (bottom-left, screen space) until the real HUD exists: one row per type with stacks,
/// showing a colored icon, one pip per stack and a bar with the oldest stack's remaining time.
/// </summary>
public sealed class PowerUpPanelRenderer
{
    private readonly Texture2D _pixel;

    /// <summary>Creates the renderer using a 1x1 white texture.</summary>
    public PowerUpPanelRenderer(Texture2D pixel)
    {
        _pixel = pixel;
    }

    /// <summary>Draws the panel. Call inside a batch without the camera transform.</summary>
    public void Draw(SpriteBatch spriteBatch, PowerUpSystem powerUps)
    {
        int row = 0;
        for (int t = 0; t < GameConfig.PowerUps.TypeCount; t++)
        {
            var type = (PowerUpType)t;
            int stacks = powerUps.GetStackCount(type);
            if (stacks == 0)
            {
                continue;
            }

            int y = GameConfig.Display.VirtualHeight - GameConfig.PowerUps.PanelBottomMargin - ((row + 1) * GameConfig.PowerUps.PanelRowHeight);
            DrawRow(spriteBatch, type, stacks, powerUps.GetOldestRemaining(type), y);
            row++;
        }
    }

    private void DrawRow(SpriteBatch spriteBatch, PowerUpType type, int stacks, float oldestRemaining, int y)
    {
        int icon = GameConfig.PowerUps.PanelIconSize;
        int x = GameConfig.PowerUps.PanelX;
        Color color = GameConfig.PowerUps.GetColor(type);
        spriteBatch.Draw(_pixel, new Rectangle(x, y, icon, icon), color);
        x += icon + GameConfig.PowerUps.PanelGap;

        int pip = GameConfig.PowerUps.PanelPipSize;
        int pipY = y + ((icon - pip) / 2);
        for (int i = 0; i < stacks; i++)
        {
            spriteBatch.Draw(_pixel, new Rectangle(x, pipY, pip, pip), color);
            x += pip + GameConfig.PowerUps.PanelPipGap;
        }

        x += GameConfig.PowerUps.PanelGap;
        int barWidth = GameConfig.PowerUps.PanelTimerBarWidth;
        int barHeight = GameConfig.PowerUps.PanelTimerBarHeight;
        int barY = y + ((icon - barHeight) / 2);
        float ratio = Math.Clamp(oldestRemaining / GameConfig.PowerUps.Duration, 0f, 1f);

        spriteBatch.Draw(_pixel, new Rectangle(x, barY, barWidth, barHeight), GameConfig.PowerUps.PanelTimerBackColor);
        spriteBatch.Draw(_pixel, new Rectangle(x, barY, (int)MathF.Ceiling(barWidth * ratio), barHeight), GameConfig.PowerUps.PanelTimerFillColor);
    }
}
