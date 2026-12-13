#if DEBUG
using AIGame.Core;
using AIGame.Entities.DevTools;
using AIGame.Systems.DevTools;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering.DevTools;

/// <summary>Draws debug dummies: element-colored square (white while flashing) and an HP bar above it.</summary>
public sealed class TargetDummyRenderer
{
    private readonly Texture2D _pixel;

    /// <summary>Creates the renderer using a 1x1 white texture.</summary>
    public TargetDummyRenderer(Texture2D pixel)
    {
        _pixel = pixel;
    }

    /// <summary>Draws the living dummies inside the view. Call inside a camera-transformed batch.</summary>
    public void Draw(SpriteBatch spriteBatch, DebugTargetSystem targets, Rectangle visibleWorld)
    {
        for (int i = 0; i < targets.Count; i++)
        {
            TargetDummy dummy = targets.Get(i);
            if (dummy.IsAlive)
            {
                DrawDummy(spriteBatch, dummy, visibleWorld);
            }
        }
    }

    private void DrawDummy(SpriteBatch spriteBatch, TargetDummy dummy, Rectangle visibleWorld)
    {
        int size = GameConfig.DebugTargets.DrawSize;
        int x = (int)System.MathF.Round(dummy.Position.X) - (size / 2);
        int y = (int)System.MathF.Round(dummy.Position.Y) - (size / 2);
        var body = new Rectangle(x, y, size, size);
        if (!visibleWorld.Intersects(body))
        {
            return;
        }

        Color bodyColor = dummy.FlashTimeRemaining > 0f
            ? GameConfig.DebugTargets.FlashColor
            : PlaceholderTextures.GetElementColor(dummy.Element);
        spriteBatch.Draw(_pixel, body, bodyColor);

        int barWidth = GameConfig.DebugTargets.HpBarWidth;
        int barHeight = GameConfig.DebugTargets.HpBarHeight;
        int barX = x + ((size - barWidth) / 2);
        int barY = y - GameConfig.DebugTargets.HpBarGap - barHeight;
        int fillWidth = (int)System.MathF.Ceiling(barWidth * (dummy.Hp / dummy.MaxHp));

        spriteBatch.Draw(_pixel, new Rectangle(barX, barY, barWidth, barHeight), GameConfig.DebugTargets.HpBarBackColor);
        spriteBatch.Draw(_pixel, new Rectangle(barX, barY, fillWidth, barHeight), GameConfig.DebugTargets.HpBarFillColor);
    }
}
#endif
