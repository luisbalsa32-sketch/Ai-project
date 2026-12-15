using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>
/// Draws an enemy placeholder (an element-colored square sized per type, with a type marker: Orc plain, Demon centre
/// dot, Dragon inner frame, Lethora a darker inner square and a crown, plus the white hit flash and pop) and the small
/// enemy HP bar, which is also used above the sprites.
/// </summary>
public sealed class EnemyRenderer
{
    private readonly Texture2D _pixel;

    /// <summary>Creates the renderer using a 1x1 white texture.</summary>
    public EnemyRenderer(Texture2D pixel)
    {
        _pixel = pixel;
    }

    /// <summary>Top-left and size of an enemy's placeholder square (before the pop).</summary>
    public static Rectangle GetPlaceholderBounds(Enemy enemy)
    {
        int size = GameConfig.Enemies.GetDrawSize(enemy.Type);
        return new Rectangle(
            (int)MathF.Round(enemy.Position.X) - (size / 2), (int)MathF.Round(enemy.Position.Y) - (size / 2), size, size);
    }

    /// <summary>
    /// Area the placeholder covers, including the HP bar (or Lethora's crown) above it, for culling.
    /// </summary>
    public static Rectangle GetPlaceholderDrawnArea(Enemy enemy)
    {
        Rectangle body = GetPlaceholderBounds(enemy);
        int above = enemy.Type == EnemyType.Lethora
            ? GameConfig.Boss.CrownBaseHeight + GameConfig.Boss.CrownSpikeHeight
            : GameConfig.Enemies.HpBarGap + GameConfig.Enemies.HpBarHeight;
        int grow = (int)MathF.Ceiling(body.Width * GameConfig.Effects.EnemyPopScale / 2f);
        return new Rectangle(body.X - grow, body.Y - above - grow, body.Width + (2 * grow), body.Height + above + (2 * grow));
    }

    /// <summary>Draws the placeholder body, its marker and (for Lethora) the crown. Call inside a camera-transformed batch.</summary>
    public void DrawPlaceholder(SpriteBatch spriteBatch, Enemy enemy)
    {
        Rectangle body = PopBody(enemy, GetPlaceholderBounds(enemy));
        bool flashing = enemy.HitFlashTimeRemaining > 0f;
        Color bodyColor = flashing ? GameConfig.Enemies.HitFlashColor : PlaceholderTextures.GetElementColor(enemy.Element);
        spriteBatch.Draw(_pixel, body, bodyColor * enemy.EmergeAlpha);

        if (!flashing)
        {
            DrawTypeMarker(spriteBatch, enemy.Type, body);
        }

        if (enemy.Type == EnemyType.Lethora)
        {
            DrawCrown(spriteBatch, body);
        }
    }

    /// <summary>
    /// Draws the small HP bar (not used for Lethora, whose HP is on the boss bar), its width the placeholder size,
    /// centred on the enemy, with its bottom <see cref="GameConfig.Enemies.HpBarGap"/> above <paramref name="topOfBody"/>.
    /// </summary>
    public void DrawHpBar(SpriteBatch spriteBatch, Enemy enemy, int topOfBody)
    {
        int width = GameConfig.Enemies.GetDrawSize(enemy.Type);
        int height = GameConfig.Enemies.HpBarHeight;
        int x = (int)MathF.Round(enemy.Position.X) - (width / 2);
        int y = topOfBody - GameConfig.Enemies.HpBarGap - height;
        float ratio = enemy.MaxHp > 0f ? Math.Clamp(enemy.Hp / enemy.MaxHp, 0f, 1f) : 0f;
        int fillWidth = (int)MathF.Ceiling(width * ratio);

        float opacity = enemy.EmergeAlpha;
        spriteBatch.Draw(_pixel, new Rectangle(x, y, width, height), GameConfig.Enemies.HpBarBackColor * opacity);
        spriteBatch.Draw(_pixel, new Rectangle(x, y, fillWidth, height), GameConfig.Enemies.HpBarFillColor * opacity);
    }

    // The body grows a little at the start of the hit flash and shrinks back as the flash ends (draw only, no knockback).
    private static Rectangle PopBody(Enemy enemy, Rectangle body)
    {
        float flash = enemy.HitFlashTimeRemaining / GameConfig.Enemies.HitFlashDuration;
        if (!GameConfig.Effects.EnemyPopEnabled || flash <= 0f)
        {
            return body;
        }

        int grow = (int)MathF.Round(body.Width * GameConfig.Effects.EnemyPopScale * flash / 2f);
        return new Rectangle(body.X - grow, body.Y - grow, body.Width + (2 * grow), body.Height + (2 * grow));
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
}
