using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>
/// Draws living enemies as element-colored squares sized per type, with a type marker (Orc plain, Demon centre dot,
/// Dragon inner frame), a white hit flash and a small HP bar. Enemies outside the view are skipped.
/// </summary>
public sealed class EnemyRenderer
{
    private readonly Texture2D _pixel;

    /// <summary>Creates the renderer using a 1x1 white texture.</summary>
    public EnemyRenderer(Texture2D pixel)
    {
        _pixel = pixel;
    }

    /// <summary>Draws the enemies. Call inside a camera-transformed batch.</summary>
    public void Draw(SpriteBatch spriteBatch, EnemySystem enemies, Rectangle visibleWorld)
    {
        for (int i = 0; i < enemies.ActiveCount; i++)
        {
            Enemy enemy = enemies.GetActive(i);
            if (enemy.IsAlive)
            {
                DrawEnemy(spriteBatch, enemy, visibleWorld);
            }
        }
    }

    private void DrawEnemy(SpriteBatch spriteBatch, Enemy enemy, Rectangle visibleWorld)
    {
        int size = GameConfig.Enemies.GetDrawSize(enemy.Type);
        int x = (int)MathF.Round(enemy.Position.X) - (size / 2);
        int y = (int)MathF.Round(enemy.Position.Y) - (size / 2);
        var body = new Rectangle(x, y, size, size);
        int barTop = y - GameConfig.Enemies.HpBarGap - GameConfig.Enemies.HpBarHeight;
        var drawnArea = new Rectangle(x, barTop, size, body.Bottom - barTop);
        if (!visibleWorld.Intersects(drawnArea))
        {
            return;
        }

        bool flashing = enemy.HitFlashTimeRemaining > 0f;
        Color bodyColor = flashing ? GameConfig.Enemies.HitFlashColor : PlaceholderTextures.GetElementColor(enemy.Element);
        spriteBatch.Draw(_pixel, body, bodyColor);

        if (!flashing)
        {
            DrawTypeMarker(spriteBatch, enemy.Type, body);
        }

        DrawHpBar(spriteBatch, enemy, x, barTop, size);
    }

    private void DrawTypeMarker(SpriteBatch spriteBatch, EnemyType type, Rectangle body)
    {
        Color color = GameConfig.Enemies.MarkerColor;
        switch (type)
        {
            case EnemyType.Demon:
                int dot = GameConfig.Enemies.DemonMarkerSize;
                spriteBatch.Draw(_pixel, new Rectangle(body.Center.X - (dot / 2), body.Center.Y - (dot / 2), dot, dot), color);
                break;

            case EnemyType.Dragon:
                int t = GameConfig.Enemies.DragonMarkerThickness;
                var inner = new Rectangle(body.X + t, body.Y + t, body.Width - (2 * t), body.Height - (2 * t));
                spriteBatch.Draw(_pixel, new Rectangle(inner.X, inner.Y, inner.Width, t), color);
                spriteBatch.Draw(_pixel, new Rectangle(inner.X, inner.Bottom - t, inner.Width, t), color);
                spriteBatch.Draw(_pixel, new Rectangle(inner.X, inner.Y, t, inner.Height), color);
                spriteBatch.Draw(_pixel, new Rectangle(inner.Right - t, inner.Y, t, inner.Height), color);
                break;
        }
    }

    private void DrawHpBar(SpriteBatch spriteBatch, Enemy enemy, int x, int y, int width)
    {
        int height = GameConfig.Enemies.HpBarHeight;
        float ratio = enemy.MaxHp > 0f ? Math.Clamp(enemy.Hp / enemy.MaxHp, 0f, 1f) : 0f;
        int fillWidth = (int)MathF.Ceiling(width * ratio);

        spriteBatch.Draw(_pixel, new Rectangle(x, y, width, height), GameConfig.Enemies.HpBarBackColor);
        spriteBatch.Draw(_pixel, new Rectangle(x, y, fillWidth, height), GameConfig.Enemies.HpBarFillColor);
    }
}
