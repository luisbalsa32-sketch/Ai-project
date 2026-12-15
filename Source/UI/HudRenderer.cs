using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Rendering;
using AIGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.UI;

/// <summary>
/// The in-game HUD, drawn in screen space (virtual resolution): player HP and element (top-left), phase and timer
/// (top-centre), Lethora's bar and wave status (below it), active power-ups (bottom-left), pickup labels and big
/// announcements. It only reads game data; numbers go through one reusable text buffer, so drawing never allocates.
/// </summary>
public sealed class HudRenderer
{
    private const int CenterX = GameConfig.Display.VirtualWidth / 2;

    private readonly Texture2D _pixel;
    private readonly BitmapFont _font;
    private readonly PowerUpIcons _icons;
    private readonly Player _player;
    private readonly PhaseManager _phases;
    private readonly EnemySystem _enemies;
    private readonly BossController _boss;
    private readonly PowerUpSystem _powerUps;
    private readonly AnnouncementQueue _announcements;
    private readonly TextBuffer _text = new();

    // Drives blinking texts. Advanced only by Update, so it freezes while paused.
    private float _blinkClock;

    /// <summary>Creates the HUD for the given run objects.</summary>
    public HudRenderer(
        Texture2D pixel,
        BitmapFont font,
        PowerUpIcons icons,
        Player player,
        PhaseManager phases,
        EnemySystem enemies,
        BossController boss,
        PowerUpSystem powerUps,
        AnnouncementQueue announcements)
    {
        _pixel = pixel;
        _font = font;
        _icons = icons;
        _player = player;
        _phases = phases;
        _enemies = enemies;
        _boss = boss;
        _powerUps = powerUps;
        _announcements = announcements;
    }

    /// <summary>Advances the HUD's own blink clock (no game state).</summary>
    public void Update(float deltaTime) => _blinkClock += deltaTime;

    /// <summary>Restarts the blink clock (new run).</summary>
    public void Reset() => _blinkClock = 0f;

    /// <summary>Draws the HUD. Call inside a batch without the camera transform.</summary>
    public void Draw(SpriteBatch spriteBatch)
    {
        DrawPlayer(spriteBatch);
        DrawPhase(spriteBatch);
        DrawBoss(spriteBatch);
        DrawPowerUps(spriteBatch);
        DrawPickupLabels(spriteBatch);
        DrawAnnouncement(spriteBatch);
    }

    private void DrawPlayer(SpriteBatch spriteBatch)
    {
        const int margin = GameConfig.UI.Margin;
        var bar = new Rectangle(margin, margin, GameConfig.UI.HpBarWidth, GameConfig.UI.HpBarHeight);
        float ratio = _player.MaxHp > 0f ? Math.Clamp(_player.Hp / _player.MaxHp, 0f, 1f) : 0f;
        DrawBar(spriteBatch, bar, ratio, GetHpColor(ratio));

        _text.Clear().Append((int)MathF.Ceiling(_player.Hp)).Append(GameConfig.UI.HpSeparatorText).Append((int)_player.MaxHp);
        _font.DrawStringCentered(spriteBatch, _text.AsSpan(), bar.Center.X, CenteredTextY(bar), GameConfig.UI.TextColor, shadow: true);

        int rowY = bar.Bottom + GameConfig.UI.ElementRowGap;
        _icons.DrawElement(spriteBatch, _player.Element, new Point(margin, rowY), GameConfig.UI.TextScale);
        _font.DrawString(
            spriteBatch,
            GameConfig.UI.ElementNames[(int)_player.Element],
            new Vector2(margin + PowerUpIcons.IconSize(GameConfig.UI.TextScale) + GameConfig.UI.ElementIconGap, rowY),
            PlaceholderTextures.GetElementColor(_player.Element),
            shadow: true);
    }

    // Green to yellow to red as HP drops; alternates with white while the post-hit invulnerability lasts.
    private Color GetHpColor(float ratio)
    {
        float invulnerable = _player.InvulnerabilityTimeRemaining;
        if (invulnerable > 0f && (int)(invulnerable / GameConfig.UI.HpFlashInterval) % 2 == 0)
        {
            return GameConfig.UI.HpFlashColor;
        }

        const float mid = GameConfig.UI.HpColorMidpoint;
        return ratio >= mid
            ? Color.Lerp(GameConfig.UI.HpMidColor, GameConfig.UI.HpHighColor, (ratio - mid) / (1f - mid))
            : Color.Lerp(GameConfig.UI.HpLowColor, GameConfig.UI.HpMidColor, ratio / mid);
    }

    private void DrawPhase(SpriteBatch spriteBatch)
    {
        int scale = GameConfig.UI.LargeTextScale;
        int y = GameConfig.UI.Margin;
        _font.DrawStringCentered(
            spriteBatch, GameConfig.UI.PhaseNames[(int)_phases.CurrentPhase], CenterX, y, GameConfig.UI.TextColor, scale, shadow: true);

        int rowY = y + BitmapFont.LineHeight(scale) + GameConfig.UI.PhaseRowGap;
        switch (_phases.State)
        {
            case PhaseState.Running:
                DrawPhaseTimer(spriteBatch, rowY);
                break;

            case PhaseState.WaitingForClear:
                if (IsBlinkOn(GameConfig.UI.WaitingBlinkInterval))
                {
                    _font.DrawStringCentered(
                        spriteBatch, GameConfig.UI.DefeatAllText, CenterX, rowY, GameConfig.UI.WarningColor, shadow: true);
                }

                _text.Clear().Append(GameConfig.UI.EnemiesLeftText).Append(_enemies.AliveCount);
                _font.DrawStringCentered(
                    spriteBatch, _text.AsSpan(), CenterX, rowY + BitmapFont.LineHeight(1) + GameConfig.UI.PhaseRowGap,
                    GameConfig.UI.DimTextColor, shadow: true);
                break;
        }
    }

    private void DrawPhaseTimer(SpriteBatch spriteBatch, int y)
    {
        int width = GameConfig.UI.PhaseBarWidth;
        var bar = new Rectangle(CenterX - (width / 2), y, width, GameConfig.UI.PhaseBarHeight);
        float ratio = _phases.PhaseDuration > 0f ? Math.Clamp(_phases.TimeRemaining / _phases.PhaseDuration, 0f, 1f) : 0f;
        DrawBar(spriteBatch, bar, ratio, GameConfig.UI.PhaseBarColor);

        _text.Clear().AppendTime(_phases.TimeRemaining);
        _font.DrawString(
            spriteBatch, _text.AsSpan(), new Vector2(bar.Right + GameConfig.UI.PhaseTimeGap, CenteredTextY(bar)),
            GameConfig.UI.TextColor, shadow: true);
    }

    private void DrawBoss(SpriteBatch spriteBatch)
    {
        if (!_boss.IsBossAlive)
        {
            return;
        }

        int y = GameConfig.UI.BossAreaTop;
        Color arcane = GameConfig.Elements.ArcaneColor;
        _font.DrawStringCentered(spriteBatch, GameConfig.UI.BossName, CenterX, y, arcane, shadow: true);

        int width = GameConfig.UI.BossBarWidth;
        var bar = new Rectangle(CenterX - (width / 2), y + BitmapFont.LineHeight(1) + GameConfig.UI.BossRowGap, width, GameConfig.UI.BossBarHeight);
        float ratio = _boss.BossMaxHp > 0f ? Math.Clamp(_boss.BossHp / _boss.BossMaxHp, 0f, 1f) : 0f;
        DrawBar(spriteBatch, bar, ratio, arcane);

        _text.Clear().Append((int)MathF.Ceiling(ratio * 100f)).Append('%');
        _font.DrawStringCentered(spriteBatch, _text.AsSpan(), bar.Center.X, CenteredTextY(bar), GameConfig.UI.TextColor, shadow: true);

        _text.Clear();
        if (_boss.SummonTimeRemaining is float remaining)
        {
            _text.Append(GameConfig.UI.NextWaveText).AppendTenths(remaining);
        }
        else if (_boss.CurrentGroupAlive > 0)
        {
            _text.Append(GameConfig.UI.WaveText).Append(_boss.CurrentGroupAlive).Append('/').Append(_boss.CurrentGroupOriginalSize);
        }

        _font.DrawStringCentered(spriteBatch, _text.AsSpan(), CenterX, bar.Bottom + GameConfig.UI.BossRowGap, GameConfig.UI.TextColor, shadow: true);
    }

    private void DrawPowerUps(SpriteBatch spriteBatch)
    {
        int rows = 0;
        for (int t = 0; t < GameConfig.PowerUps.TypeCount; t++)
        {
            if (_powerUps.GetStackCount((PowerUpType)t) > 0)
            {
                rows++;
            }
        }

        if (rows == 0)
        {
            return;
        }

        const int padding = GameConfig.UI.PanelPadding;
        int iconSize = PowerUpIcons.FramedSize(GameConfig.UI.TextScale);
        int height = ((rows - 1) * GameConfig.UI.PowerUpRowHeight) + iconSize + (2 * padding);
        var panel = new Rectangle(
            GameConfig.UI.Margin,
            GameConfig.Display.VirtualHeight - GameConfig.UI.Margin - height,
            GameConfig.UI.PowerUpBarColumn + GameConfig.UI.PowerUpBarWidth + (2 * padding),
            height);
        spriteBatch.Draw(_pixel, panel, GameConfig.UI.PanelColor);

        // Fixed enum order, so rows never jump around.
        int rowY = panel.Y + padding;
        for (int t = 0; t < GameConfig.PowerUps.TypeCount; t++)
        {
            var type = (PowerUpType)t;
            int stacks = _powerUps.GetStackCount(type);
            if (stacks == 0)
            {
                continue;
            }

            DrawPowerUpRow(spriteBatch, type, stacks, panel.X + padding, rowY, iconSize);
            rowY += GameConfig.UI.PowerUpRowHeight;
        }
    }

    private void DrawPowerUpRow(SpriteBatch spriteBatch, PowerUpType type, int stacks, int x, int y, int iconSize)
    {
        float remaining = _powerUps.GetOldestRemaining(type);
        bool warning = remaining < GameConfig.UI.PowerUpWarningTime;
        bool dimmed = warning && !IsBlinkOn(GameConfig.UI.PowerUpBlinkInterval);
        float alpha = dimmed ? GameConfig.UI.DimmedAlpha : 1f;
        int textY = y + ((iconSize - BitmapFont.LineHeight(1)) / 2);

        _icons.DrawPowerUp(spriteBatch, type, new Point(x, y), GameConfig.UI.TextScale, alpha);
        _font.DrawString(
            spriteBatch, GameConfig.UI.PowerUpNames[(int)type], new Vector2(x + GameConfig.UI.PowerUpNameColumn, textY),
            GameConfig.PowerUps.GetColor(type) * alpha, shadow: true);

        _text.Clear().Append(GameConfig.UI.StackPrefixText).Append(stacks);
        _font.DrawString(
            spriteBatch, _text.AsSpan(), new Vector2(x + GameConfig.UI.PowerUpStackColumn, textY), GameConfig.UI.TextColor * alpha, shadow: true);

        _text.Clear().AppendTime(remaining);
        Color timeColor = warning ? GameConfig.UI.WarningColor : GameConfig.UI.TextColor;
        _font.DrawString(
            spriteBatch, _text.AsSpan(), new Vector2(x + GameConfig.UI.PowerUpTimeColumn, textY), timeColor * alpha, shadow: true);

        int barY = y + ((iconSize - GameConfig.UI.PowerUpBarHeight) / 2);
        int barWidth = GameConfig.UI.PowerUpBarWidth;
        int fill = (int)MathF.Ceiling(barWidth * Math.Clamp(remaining / GameConfig.PowerUps.Duration, 0f, 1f));
        spriteBatch.Draw(
            _pixel, new Rectangle(x + GameConfig.UI.PowerUpBarColumn, barY, barWidth, GameConfig.UI.PowerUpBarHeight),
            GameConfig.UI.BarBackColor * alpha);
        spriteBatch.Draw(
            _pixel, new Rectangle(x + GameConfig.UI.PowerUpBarColumn, barY, fill, GameConfig.UI.PowerUpBarHeight),
            timeColor * alpha);
    }

    private void DrawPickupLabels(SpriteBatch spriteBatch)
    {
        for (int i = 0; i < _announcements.LabelCount; i++)
        {
            var position = new Vector2(GameConfig.UI.Margin, GameConfig.UI.PickupLabelTop + (i * GameConfig.UI.PickupLabelRowHeight));
            _font.DrawString(
                spriteBatch, _announcements.GetLabel(i), position, GameConfig.UI.TextColor * _announcements.GetLabelAlpha(i), shadow: true);
        }
    }

    private void DrawAnnouncement(SpriteBatch spriteBatch)
    {
        string? current = _announcements.Current;
        if (current is null)
        {
            return;
        }

        _font.DrawStringCentered(
            spriteBatch, current, CenterX, GameConfig.UI.AnnouncementY,
            GameConfig.UI.AnnouncementColor * _announcements.CurrentAlpha, GameConfig.UI.AnnouncementScale, shadow: true);
    }

    // Bordered bar with a dark back and a fill proportional to ratio.
    private void DrawBar(SpriteBatch spriteBatch, Rectangle bar, float ratio, Color fillColor)
    {
        int border = GameConfig.UI.BarBorder;
        var inner = new Rectangle(bar.X + border, bar.Y + border, bar.Width - (2 * border), bar.Height - (2 * border));
        spriteBatch.Draw(_pixel, bar, GameConfig.UI.BarBorderColor);
        spriteBatch.Draw(_pixel, inner, GameConfig.UI.BarBackColor);
        spriteBatch.Draw(_pixel, new Rectangle(inner.X, inner.Y, (int)MathF.Ceiling(inner.Width * ratio), inner.Height), fillColor);
    }

    private static int CenteredTextY(Rectangle bar) => bar.Y + ((bar.Height - BitmapFont.LineHeight(1)) / 2);

    private bool IsBlinkOn(float interval) => (int)(_blinkClock / interval) % 2 == 0;
}
