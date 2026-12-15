#if DEBUG
using AIGame.Core;
using AIGame.Entities;
using AIGame.Rendering.Animation;
using AIGame.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Systems.DevTools;

/// <summary>
/// Debug-only: a text label above each visible enemy with its animator state and frame index. Builds strings, so it
/// allocates, but only while it is switched on.
/// </summary>
public sealed class DebugAnimatorLabels
{
    private readonly BitmapFont _font;
    private readonly EnemySystem _enemies;

    /// <summary>Creates the labels over the run's enemies.</summary>
    public DebugAnimatorLabels(BitmapFont font, EnemySystem enemies)
    {
        _font = font;
        _enemies = enemies;
    }

    public bool IsVisible { get; set; }

    /// <summary>Draws the labels if visible. Call inside the camera-transformed world batch.</summary>
    public void Draw(SpriteBatch spriteBatch, Rectangle visibleWorld)
    {
        if (!IsVisible)
        {
            return;
        }

        for (int i = 0; i < _enemies.ActiveCount; i++)
        {
            Enemy enemy = _enemies.GetActive(i);
            if (!enemy.IsAlive)
            {
                continue;
            }

            int x = (int)System.MathF.Round(enemy.Position.X);
            int y = (int)System.MathF.Round(enemy.Position.Y)
                - (GameConfig.Sprites.GetEnemy(enemy.Type).Height / 2) - GameConfig.DebugTools.AnimatorLabelGap;
            if (!visibleWorld.Contains(x, y))
            {
                continue;
            }

            ref SpriteAnimator animator = ref enemy.Animator;
            string label = (animator.State + " " + animator.FrameIndex).ToUpperInvariant();
            _font.DrawStringCentered(spriteBatch, label, x, y, GameConfig.DebugTools.AnimatorLabelColor);
        }
    }
}
#endif
