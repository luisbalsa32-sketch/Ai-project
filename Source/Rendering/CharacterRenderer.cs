using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Rendering.Animation;
using AIGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>
/// Draws the player, the clones, the enemies and Lethora sorted by Y (lower on screen in front). Each character gets
/// its shadow (smaller and fainter while hovering) and its current animation frame from its animator (the white
/// silhouette of that frame during the hit flash, flipped by its facing, moved by whole-pixel hover and hurt offsets),
/// or its placeholder when sprites are off or its file is missing. Lethora also gets her pulsing aura. Enemy HP bars
/// are drawn after every character so they stay on top. Off-screen characters are skipped. Read-only: never changes
/// game state, never allocates.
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
    /// <param name="animate">False draws frame 0 with no offsets (animations off).</param>
    /// <param name="bossAuraBoost">Extra aura pulse after a summon (0..1, from BossController.AuraBoost).</param>
    public void Draw(
        SpriteBatch spriteBatch,
        Player player,
        CloneSystem clones,
        EnemySystem enemies,
        Rectangle visibleWorld,
        bool useSprites,
        bool animate,
        float bossAuraBoost = 0f)
    {
        BuildDrawList(player, clones, enemies, visibleWorld, useSprites);

        for (int i = 0; i < _drawList.Count; i++)
        {
            ActorDrawItem item = _drawList[i];
            switch (item.Kind)
            {
                case ActorKind.Player:
                    DrawPlayer(spriteBatch, player, useSprites, animate);
                    break;
                case ActorKind.Clone:
                    DrawClone(spriteBatch, clones.GetActive(item.Index), player, useSprites, animate);
                    break;
                case ActorKind.Enemy:
                    DrawEnemy(spriteBatch, enemies.GetActive(item.Index), useSprites, animate, bossAuraBoost);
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

    /// <summary>The frame an animator shows (frame 0 when animations are off).</summary>
    public static Sprite GetFrame(CharacterFrames frames, in SpriteAnimator animator, bool animate) =>
        animate ? frames.GetFrame(animator.FrameState, animator.FrameIndex) : frames.Frame0;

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

        CharacterFrames? cloneFrames = useSprites ? _sprites.GetClone(player.Element) : null;
        for (int i = 0; i < clones.ActiveCount; i++)
        {
            Clone clone = clones.GetActive(i);
            Rectangle area = cloneFrames is null
                ? CloneRenderer.GetPlaceholderBounds(clone)
                : GetCharacterBounds(cloneFrames, clone.Position, GameConfig.Sprites.Clone, GameConfig.Animation.Mage);
            if (visibleWorld.Intersects(area))
            {
                _drawList.Add(ActorKind.Clone, i, clone.Position.Y);
            }
        }

        // The camera follows the player, so the player is always in view.
        _drawList.Add(ActorKind.Player, 0, player.Position.Y);
        _drawList.Sort();
    }

    private void DrawPlayer(SpriteBatch spriteBatch, Player player, bool useSprites, bool animate)
    {
        CharacterFrames? frames = useSprites ? _sprites.GetPlayer(player.Element) : null;
        if (frames is not null)
        {
            DrawShadow(spriteBatch, _sprites.PlayerShadow, player.Position, GameConfig.Sprites.Player, hoverHeight: 0);
        }

        if (PlayerRenderer.IsBlinkHidden(player))
        {
            return;
        }

        if (frames is null)
        {
            _playerPlaceholder.DrawPlaceholder(spriteBatch, player);
            return;
        }

        ref SpriteAnimator animator = ref player.Animator;
        Sprite frame = GetFrame(frames, animator, animate);
        Point offset = animate ? animator.GetDrawOffset(GameConfig.Animation.Mage) : Point.Zero;
        DrawSprite(spriteBatch, frame.Texture, frame, player.Position, offset, player.FacingLeft, Color.White);
    }

    // Clones copy the player's animation; each faces along its own fire direction.
    private void DrawClone(SpriteBatch spriteBatch, Clone clone, Player player, bool useSprites, bool animate)
    {
        CharacterFrames? frames = useSprites ? _sprites.GetClone(player.Element) : null;
        if (frames is null)
        {
            _clonePlaceholder.DrawPlaceholder(spriteBatch, clone, player);
            return;
        }

        ref SpriteAnimator animator = ref player.Animator;
        Sprite frame = GetFrame(frames, animator, animate);
        Point offset = animate ? animator.GetDrawOffset(GameConfig.Animation.Mage) : Point.Zero;
        DrawShadow(spriteBatch, _sprites.CloneShadow, clone.Position, GameConfig.Sprites.Clone, hoverHeight: 0);
        DrawSprite(
            spriteBatch, frame.Texture, frame, clone.Position, offset, clone.FacingLeft, Color.White * GameConfig.PowerUps.CloneAlpha);
    }

    // Summoned enemies fade in (EmergeAlpha); the white hit flash uses the same opacity.
    private void DrawEnemy(SpriteBatch spriteBatch, Enemy enemy, bool useSprites, bool animate, float bossAuraBoost)
    {
        CharacterFrames? frames = useSprites ? _sprites.GetEnemy(enemy.Type, enemy.Element) : null;
        if (frames is null)
        {
            _enemyPlaceholder.DrawPlaceholder(spriteBatch, enemy);
            return;
        }

        AnimationProfile profile = GameConfig.Animation.GetEnemy(enemy.Type);
        ref SpriteAnimator animator = ref enemy.Animator;
        int hoverHeight = animate ? animator.GetHoverHeight(profile) : 0;
        Point offset = animate ? animator.GetDrawOffset(profile) : Point.Zero;

        float emerge = enemy.EmergeAlpha;
        DrawShadow(
            spriteBatch,
            _sprites.GetEnemyShadow(enemy.Type, hoverHeight),
            enemy.Position,
            GameConfig.Sprites.GetEnemy(enemy.Type),
            hoverHeight,
            emerge);
        if (enemy.Type == EnemyType.Lethora)
        {
            DrawAura(spriteBatch, enemy.Position, offset, animate ? animator.Clock : 0f, bossAuraBoost);
        }

        Sprite frame = GetFrame(frames, animator, animate);
        Texture2D texture = enemy.HitFlashTimeRemaining > 0f ? frame.WhiteSilhouette ?? frame.Texture : frame.Texture;
        DrawSprite(spriteBatch, texture, frame, enemy.Position, offset, enemy.FacingLeft, Color.White * emerge);
    }

    private void DrawHpBar(SpriteBatch spriteBatch, Enemy enemy, bool useSprites)
    {
        if (enemy.Type == EnemyType.Lethora)
        {
            return;
        }

        CharacterFrames? frames = useSprites ? _sprites.GetEnemy(enemy.Type, enemy.Element) : null;
        int top = frames is null
            ? EnemyRenderer.GetPlaceholderBounds(enemy).Top
            : (int)MathF.Round(enemy.Position.Y) - frames.BodyTopOffset;
        _enemyPlaceholder.DrawHpBar(spriteBatch, enemy, top);
    }

    private Rectangle GetEnemyDrawnArea(Enemy enemy, bool useSprites)
    {
        CharacterFrames? frames = useSprites ? _sprites.GetEnemy(enemy.Type, enemy.Element) : null;
        if (frames is null)
        {
            return EnemyRenderer.GetPlaceholderDrawnArea(enemy);
        }

        Rectangle bounds = GetCharacterBounds(
            frames, enemy.Position, GameConfig.Sprites.GetEnemy(enemy.Type), GameConfig.Animation.GetEnemy(enemy.Type));
        if (enemy.Type == EnemyType.Lethora)
        {
            bounds = Rectangle.Union(bounds, GetAuraBounds(enemy.Position, Point.Zero));
            bounds.Inflate(0, GameConfig.Animation.Lethora.HoverAmplitude);
        }

        int bar = GameConfig.Enemies.HpBarGap + GameConfig.Enemies.HpBarHeight;
        return new Rectangle(bounds.X, bounds.Y - bar, bounds.Width, bounds.Height + bar);
    }

    // Canvas rectangle (room for the hover bob above and the hurt shake on the sides) joined with the shadow's.
    private static Rectangle GetCharacterBounds(CharacterFrames frames, Vector2 position, SpriteSettings settings, AnimationProfile profile)
    {
        Sprite frame = frames.Frame0;
        Vector2 topLeft = frame.TopLeftAt(position);
        int hover = Math.Max(0, profile.HoverAmplitude);
        int shake = Math.Max(0, profile.HurtAmplitude);
        var body = new Rectangle(
            (int)topLeft.X - shake, (int)topLeft.Y - hover, frame.Width + (2 * shake), frame.Height + hover);
        return Rectangle.Union(body, GetShadowBounds(position, settings, settings.ShadowWidth));
    }

    private static Rectangle GetShadowBounds(Vector2 position, SpriteSettings settings, int width) => new(
        (int)MathF.Round(position.X) - (width / 2),
        (int)MathF.Round(position.Y) + settings.ShadowOffsetY - (settings.ShadowHeight / 2),
        width,
        settings.ShadowHeight);

    private Rectangle GetAuraBounds(Vector2 position, Point offset)
    {
        int size = _sprites.Aura.Width;
        return new Rectangle(
            (int)MathF.Round(position.X) + offset.X - (size / 2),
            (int)MathF.Round(position.Y) + offset.Y - GameConfig.Animation.AuraOffsetY - (size / 2),
            size,
            size);
    }

    // Shadows stay on the ground; a hovering character's is the narrower texture for its height, and fainter.
    private static void DrawShadow(
        SpriteBatch spriteBatch, Texture2D shadow, Vector2 position, SpriteSettings settings, int hoverHeight, float opacity = 1f)
    {
        if (!GameConfig.Sprites.ShadowsEnabled)
        {
            return;
        }

        float alpha = settings.ShadowAlpha * MathF.Max(0f, 1f - (hoverHeight * GameConfig.Animation.ShadowFadePerHeightPixel)) * opacity;
        spriteBatch.Draw(shadow, GetShadowBounds(position, settings, shadow.Width), Color.White * alpha);
    }

    // Behind Lethora, its opacity pulsing with her animation clock (never scaled, so it stays crisp).
    // A summon adds a brief stronger pulse on top (bossAuraBoost fades from 1 to 0).
    private void DrawAura(SpriteBatch spriteBatch, Vector2 position, Point offset, float clock, float bossAuraBoost)
    {
        float pulse = 0.5f + (0.5f * MathF.Sin(clock * GameConfig.Animation.AuraPulseSpeed));
        float alpha = MathHelper.Lerp(GameConfig.Animation.AuraMinAlpha, GameConfig.Animation.AuraMaxAlpha, pulse)
            + (bossAuraBoost * GameConfig.Boss.SummonAuraBoostStrength);
        alpha = MathF.Min(1f, alpha);
        Rectangle bounds = GetAuraBounds(position, offset);
        spriteBatch.Draw(_sprites.Aura, new Vector2(bounds.X, bounds.Y), Color.White * alpha);
    }

    // Integer position, scale 1, no rotation: the art stays pixel-perfect. Facing left mirrors the frame around the
    // canvas centre, which is the anchor column, so flipping never moves the character.
    private static void DrawSprite(
        SpriteBatch spriteBatch, Texture2D texture, Sprite sprite, Vector2 position, Point offset, bool facingLeft, Color color)
    {
        SpriteEffects effects = facingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Vector2 topLeft = sprite.TopLeftAt(position) + new Vector2(offset.X, offset.Y);
        spriteBatch.Draw(texture, topLeft, sprite.SourceRectangle, color, 0f, Vector2.Zero, 1f, effects, 0f);
    }
}
