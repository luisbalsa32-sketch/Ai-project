using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>
/// Draws the player, the clones, the enemies and Lethora sorted by Y (lower on screen in front). Each character gets
/// its shadow and sprite (the white silhouette during the hit flash, flipped by its facing), or its placeholder when
/// sprites are off or its file is missing. Enemy HP bars are drawn after every character so they stay on top.
/// Off-screen characters are skipped. Read-only: never changes game state, never allocates.
/// </summary>
public sealed class CharacterRenderer
{
    private readonly SpriteLibrary _sprites;
    private readonly PlayerRenderer _playerPlaceholder;
    private readonly CloneRenderer _clonePlaceholder;
    private readonly EnemyRenderer _enemyPlaceholder;
    private readonly ActorDrawList _drawList;

    /// <summary>Creates the renderer. <paramref name="capacity"/> bounds the characters drawn in one frame.</summary>
    public CharacterRenderer(
        SpriteLibrary sprites,
        PlayerRenderer playerPlaceholder,
        CloneRenderer clonePlaceholder,
        EnemyRenderer enemyPlaceholder,
        int capacity)
    {
        _sprites = sprites;
        _playerPlaceholder = playerPlaceholder;
        _clonePlaceholder = clonePlaceholder;
        _enemyPlaceholder = enemyPlaceholder;
        _drawList = new ActorDrawList(capacity);
    }

    /// <summary>Draws every visible character. Call inside a camera-transformed, PointClamp batch.</summary>
    /// <param name="useSprites">False draws only the placeholders (Debug toggle).</param>
    public void Draw(
        SpriteBatch spriteBatch, Player player, CloneSystem clones, EnemySystem enemies, Rectangle visibleWorld, bool useSprites)
    {
        BuildDrawList(player, clones, enemies, visibleWorld, useSprites);

        for (int i = 0; i < _drawList.Count; i++)
        {
            ActorDrawItem item = _drawList[i];
            switch (item.Kind)
            {
                case ActorKind.Player:
                    DrawPlayer(spriteBatch, player, useSprites);
                    break;
                case ActorKind.Clone:
                    DrawClone(spriteBatch, clones.GetActive(item.Index), player, useSprites);
                    break;
                case ActorKind.Enemy:
                    DrawEnemy(spriteBatch, enemies.GetActive(item.Index), useSprites);
                    break;
            }
        }

        for (int i = 0; i < _drawList.Count; i++)
        {
            ActorDrawItem item = _drawList[i];
            if (item.Kind == ActorKind.Enemy)
            {
                DrawHpBar(spriteBatch, enemies.GetActive(item.Index), useSprites);
            }
        }
    }

    private void BuildDrawList(Player player, CloneSystem clones, EnemySystem enemies, Rectangle visibleWorld, bool useSprites)
    {
        _drawList.Clear();

        for (int i = 0; i < enemies.ActiveCount; i++)
        {
            Enemy enemy = enemies.GetActive(i);
            if (enemy.IsAlive && visibleWorld.Intersects(GetEnemyDrawnArea(enemy, useSprites)))
            {
                _drawList.Add(ActorKind.Enemy, i, enemy.Position.Y);
            }
        }

        Sprite? cloneSprite = useSprites ? _sprites.GetClone(player.Element) : null;
        for (int i = 0; i < clones.ActiveCount; i++)
        {
            Clone clone = clones.GetActive(i);
            Rectangle area = cloneSprite is null
                ? CloneRenderer.GetPlaceholderBounds(clone)
                : GetSpriteBounds(cloneSprite, clone.Position, GameConfig.Sprites.Clone);
            if (visibleWorld.Intersects(area))
            {
                _drawList.Add(ActorKind.Clone, i, clone.Position.Y);
            }
        }

        // The camera follows the player, so the player is always in view.
        _drawList.Add(ActorKind.Player, 0, player.Position.Y);
        _drawList.Sort();
    }

    private void DrawPlayer(SpriteBatch spriteBatch, Player player, bool useSprites)
    {
        Sprite? sprite = useSprites ? _sprites.GetPlayer(player.Element) : null;
        if (sprite is not null)
        {
            DrawShadow(spriteBatch, _sprites.PlayerShadow, player.Position, GameConfig.Sprites.Player);
        }

        if (PlayerRenderer.IsBlinkHidden(player))
        {
            return;
        }

        if (sprite is null)
        {
            _playerPlaceholder.DrawPlaceholder(spriteBatch, player);
            return;
        }

        DrawSprite(spriteBatch, sprite.Texture, sprite, player.Position, player.FacingLeft, Color.White);
    }

    // Clones shoot opposite to the player's aim, so they face the other way.
    private void DrawClone(SpriteBatch spriteBatch, Clone clone, Player player, bool useSprites)
    {
        Sprite? sprite = useSprites ? _sprites.GetClone(player.Element) : null;
        if (sprite is null)
        {
            _clonePlaceholder.DrawPlaceholder(spriteBatch, clone, player);
            return;
        }

        DrawShadow(spriteBatch, _sprites.CloneShadow, clone.Position, GameConfig.Sprites.Clone);
        DrawSprite(spriteBatch, sprite.Texture, sprite, clone.Position, !player.FacingLeft, Color.White * GameConfig.PowerUps.CloneAlpha);
    }

    private void DrawEnemy(SpriteBatch spriteBatch, Enemy enemy, bool useSprites)
    {
        Sprite? sprite = useSprites ? _sprites.GetEnemy(enemy.Type, enemy.Element) : null;
        if (sprite is null)
        {
            _enemyPlaceholder.DrawPlaceholder(spriteBatch, enemy);
            return;
        }

        DrawShadow(spriteBatch, _sprites.GetEnemyShadow(enemy.Type), enemy.Position, GameConfig.Sprites.GetEnemy(enemy.Type));
        Texture2D texture = enemy.HitFlashTimeRemaining > 0f ? sprite.WhiteSilhouette : sprite.Texture;
        DrawSprite(spriteBatch, texture, sprite, enemy.Position, enemy.FacingLeft, Color.White);
    }

    private void DrawHpBar(SpriteBatch spriteBatch, Enemy enemy, bool useSprites)
    {
        if (enemy.Type == EnemyType.Lethora)
        {
            return;
        }

        Sprite? sprite = useSprites ? _sprites.GetEnemy(enemy.Type, enemy.Element) : null;
        int top = sprite is null
            ? EnemyRenderer.GetPlaceholderBounds(enemy).Top
            : (int)sprite.TopLeftAt(enemy.Position).Y;
        _enemyPlaceholder.DrawHpBar(spriteBatch, enemy, top);
    }

    private Rectangle GetEnemyDrawnArea(Enemy enemy, bool useSprites)
    {
        Sprite? sprite = useSprites ? _sprites.GetEnemy(enemy.Type, enemy.Element) : null;
        if (sprite is null)
        {
            return EnemyRenderer.GetPlaceholderDrawnArea(enemy);
        }

        Rectangle bounds = GetSpriteBounds(sprite, enemy.Position, GameConfig.Sprites.GetEnemy(enemy.Type));
        int bar = GameConfig.Enemies.HpBarGap + GameConfig.Enemies.HpBarHeight;
        return new Rectangle(bounds.X, bounds.Y - bar, bounds.Width, bounds.Height + bar);
    }

    // Sprite rectangle joined with the shadow's, in whole world pixels.
    private static Rectangle GetSpriteBounds(Sprite sprite, Vector2 position, SpriteSettings settings)
    {
        Vector2 topLeft = sprite.TopLeftAt(position);
        var body = new Rectangle((int)topLeft.X, (int)topLeft.Y, sprite.Width, sprite.Height);
        return Rectangle.Union(body, GetShadowBounds(position, settings));
    }

    private static Rectangle GetShadowBounds(Vector2 position, SpriteSettings settings) => new(
        (int)MathF.Round(position.X) - (settings.ShadowWidth / 2),
        (int)MathF.Round(position.Y) + settings.ShadowOffsetY - (settings.ShadowHeight / 2),
        settings.ShadowWidth,
        settings.ShadowHeight);

    private static void DrawShadow(SpriteBatch spriteBatch, Texture2D shadow, Vector2 position, SpriteSettings settings)
    {
        if (!GameConfig.Sprites.ShadowsEnabled)
        {
            return;
        }

        spriteBatch.Draw(shadow, GetShadowBounds(position, settings), Color.White * settings.ShadowAlpha);
    }

    // Integer position, scale 1, no rotation: the art stays pixel-perfect. Facing left mirrors the frame.
    private static void DrawSprite(SpriteBatch spriteBatch, Texture2D texture, Sprite sprite, Vector2 position, bool facingLeft, Color color)
    {
        SpriteEffects effects = facingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        spriteBatch.Draw(texture, sprite.TopLeftAt(position), sprite.SourceRectangle, color, 0f, Vector2.Zero, 1f, effects, 0f);
    }
}
