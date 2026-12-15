using System;
using AIGame.Core;
using AIGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>
/// Draws the summon rings: a one-pixel purple ring expanding from the member's position and fading out. Drawn on the
/// ground layer, below the characters. Read-only, culled.
/// </summary>
public sealed class SummonEffectRenderer
{
    private readonly Texture2D _pixel;

    /// <summary>Creates the renderer drawing with the shared 1x1 pixel.</summary>
    public SummonEffectRenderer(Texture2D pixel)
    {
        _pixel = pixel;
    }

    /// <summary>Draws every active effect. Call inside the camera-transformed world batch.</summary>
    public void Draw(SpriteBatch spriteBatch, SummonEffectSystem effects, Rectangle visibleWorld)
    {
        int maxRadius = GameConfig.Boss.SummonEffectMaxRadius;
        for (int i = 0; i < effects.Capacity; i++)
        {
            SummonEffect effect = effects.GetSlot(i);
            if (!effect.IsActive)
            {
                continue;
            }

            int cx = (int)MathF.Round(effect.Position.X);
            int cy = (int)MathF.Round(effect.Position.Y);
            if (!visibleWorld.Intersects(new Rectangle(cx - maxRadius, cy - maxRadius, (2 * maxRadius) + 1, (2 * maxRadius) + 1)))
            {
                continue;
            }

            float progress = effect.Progress;
            int radius = (int)MathF.Round(maxRadius * progress);
            float alpha = GameConfig.Boss.SummonEffectStartAlpha * (1f - progress);
            PixelCircle.Draw(spriteBatch, _pixel, cx, cy, radius, GameConfig.Boss.SummonEffectColor * alpha);
        }
    }
}
