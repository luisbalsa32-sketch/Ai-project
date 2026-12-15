#if DEBUG
using System;
using AIGame.Core;
using AIGame.Entities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Systems.DevTools;

/// <summary>
/// Debug-only: outlines the collider circles of the player and the living enemies (pixel circles from the midpoint
/// algorithm, so nothing is allocated and the outline is exactly one pixel wide).
/// </summary>
public sealed class DebugColliderOverlay
{
    private readonly Texture2D _pixel;
    private readonly Player _player;
    private readonly EnemySystem _enemies;

    /// <summary>Creates the overlay over the run's player and enemies.</summary>
    public DebugColliderOverlay(Texture2D pixel, Player player, EnemySystem enemies)
    {
        _pixel = pixel;
        _player = player;
        _enemies = enemies;
    }

    public bool IsVisible { get; set; }

    /// <summary>Draws the outlines if visible. Call inside the camera-transformed world batch.</summary>
    public void Draw(SpriteBatch spriteBatch, Rectangle visibleWorld)
    {
        if (!IsVisible)
        {
            return;
        }

        for (int i = 0; i < _enemies.ActiveCount; i++)
        {
            Enemy enemy = _enemies.GetActive(i);
            if (enemy.IsAlive)
            {
                DrawCircle(spriteBatch, enemy.Position, enemy.CollisionRadius, GameConfig.DebugTools.EnemyColliderColor, visibleWorld);
            }
        }

        DrawCircle(spriteBatch, _player.Position, _player.ColliderRadius, GameConfig.DebugTools.PlayerColliderColor, visibleWorld);
    }

    private void DrawCircle(SpriteBatch spriteBatch, Vector2 center, float radius, Color color, Rectangle visibleWorld)
    {
        int cx = (int)MathF.Round(center.X);
        int cy = (int)MathF.Round(center.Y);
        int r = (int)MathF.Round(radius);
        if (!visibleWorld.Intersects(new Rectangle(cx - r, cy - r, (2 * r) + 1, (2 * r) + 1)))
        {
            return;
        }

        int x = r;
        int y = 0;
        int error = 1 - r;
        while (x >= y)
        {
            Plot(spriteBatch, cx + x, cy + y, color);
            Plot(spriteBatch, cx - x, cy + y, color);
            Plot(spriteBatch, cx + x, cy - y, color);
            Plot(spriteBatch, cx - x, cy - y, color);
            Plot(spriteBatch, cx + y, cy + x, color);
            Plot(spriteBatch, cx - y, cy + x, color);
            Plot(spriteBatch, cx + y, cy - x, color);
            Plot(spriteBatch, cx - y, cy - x, color);
            y++;
            if (error < 0)
            {
                error += (2 * y) + 1;
            }
            else
            {
                x--;
                error += (2 * (y - x)) + 1;
            }
        }
    }

    private void Plot(SpriteBatch spriteBatch, int x, int y, Color color) =>
        spriteBatch.Draw(_pixel, new Rectangle(x, y, 1, 1), color);
}
#endif
