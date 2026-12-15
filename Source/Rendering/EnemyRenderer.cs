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
/// Dragon inner frame, Lethora large with a darker inner square and a crown), a white hit flash and a small HP bar
/// (not for Lethora, whose HP is on the boss bar). Enemies outside the view are skipped.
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
        var body = PopBody(enemy, x, y, size);
        bool isBoss = enemy.Type == EnemyType.Lethora;

        // Lethora wears a crown instead of the small HP bar; her HP is on the screen-space boss bar.
        int top = isBoss
            ? y - GameConfig.Boss.CrownBaseHeight - GameConfig.Boss.CrownSpikeHeight
            : y - GameConfig.Enemies.HpBarGap - GameConfig.Enemies.HpBarHeight;
        var drawnArea = Rectangle.Union(new Rectangle(x, top, size, body.Bottom - top), body);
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

        if (isBoss)
        {
            DrawCrown(spriteBatch, body);
        }
        else
        {
            DrawHpBar(spriteBatch, enemy, x, top, size);
        }
    }

    // The body grows a little at the start of the hit flash and shrinks back as the flash ends (draw only, no knockback).
    private static Rectangle PopBody(Enemy enemy, int x, int y, int size)
    {
        float flash = enemy.HitFlashTimeRemaining / GameConfig.Enemies.HitFlashDuration;
        if (!GameConfig.Effects.EnemyPopEnabled || flash <= 0f)
        {
            return new Rectangle(x, y, size, size);
        }

        int grow = (int)MathF.Round(size * GameConfig.Effects.EnemyPopScale * flash / 2f);
        return new Rectangle(x - grow, y - grow, size + (2 * grow), size + (2 * grow));
    }

    // A base band on top of the body with three spikes: left, centre and right.
    private void DrawCrown(SpriteBatch spriteBatch, Rectangle body)
    {
        int baseHeight = GameConfig.Boss.CrownBaseHeight;
        int spikeWidth = GameConfig.Boss.CrownSpikeWidth;
        int spikeHeight = GameConfig.Boss.CrownSpikeHeight;
        Color color = GameConfig.Boss.CrownColor;
        int baseY = body.Y - baseHeight;
        int spikeY = baseY - spikeHeight;

        spriteBatch.Draw(_pixel, new Rectangle(body.X, baseY, body.Width, baseHeight), color);
        spriteBatch.Draw(_pixel, new Rectangle(body.X, spikeY, spikeWidth, spikeHeight), color);
        spriteBatch.Draw(_pixel, new Rectangle(body.Center.X - (spikeWidth / 2), spikeY, spikeWidth, spikeHeight), color);
        spriteBatch.Draw(_pixel, new Rectangle(body.Right - spikeWidth, spikeY, spikeWidth, spikeHeight), color);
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

            case EnemyType.Lethora:
                int square = GameConfig.Boss.InnerSquareSize;
                spriteBatch.Draw(
                    _pixel,
                    new Rectangle(body.Center.X - (square / 2), body.Center.Y - (square / 2), square, square),
                    GameConfig.Boss.InnerSquareColor);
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
