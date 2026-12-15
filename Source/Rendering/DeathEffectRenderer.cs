using System;
using AIGame.Core;
using AIGame.Rendering.Animation;
using AIGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>
/// Draws the dissolve of dying characters: the pre-generated stage for the effect's progress, drifting up by whole pixels.
/// A character without art (placeholder) has no dissolve; its death particles still play. Read-only, culled.
/// </summary>
public sealed class DeathEffectRenderer
{
    private readonly SpriteLibrary _sprites;

    /// <summary>Creates the renderer over the library's dissolve stages.</summary>
    public DeathEffectRenderer(SpriteLibrary sprites)
    {
        _sprites = sprites;
    }

    /// <summary>Draws every active effect. Call inside the camera-transformed world batch.</summary>
    public void Draw(SpriteBatch spriteBatch, DeathEffectSystem effects, Rectangle visibleWorld, bool useSprites)
    {
        if (!useSprites)
        {
            return;
        }

        for (int i = 0; i < effects.Capacity; i++)
        {
            DeathEffect effect = effects.GetSlot(i);
            if (!effect.IsActive)
            {
                continue;
            }

            CharacterFrames? frames = _sprites.GetEnemy(effect.Type, effect.Element);
            if (frames is null)
            {
                continue;
            }

            int stage = Math.Min(effect.Stage, frames.DissolveStageCount - 1);
            Sprite sprite = frames.GetDissolveStage(stage);
            int drift = stage / Math.Max(1, GameConfig.Animation.DissolveStagesPerDriftPixel);
            Vector2 topLeft = sprite.TopLeftAt(effect.Position) - new Vector2(0f, drift);
            var bounds = new Rectangle((int)topLeft.X, (int)topLeft.Y, sprite.Width, sprite.Height);
            if (!visibleWorld.Intersects(bounds))
            {
                continue;
            }

            SpriteEffects flip = effect.FacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            spriteBatch.Draw(sprite.Texture, topLeft, sprite.SourceRectangle, Color.White, 0f, Vector2.Zero, 1f, flip, 0f);
        }
    }
}
