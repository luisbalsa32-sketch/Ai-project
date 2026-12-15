using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;
using AIGame.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>
/// Draws pickups: timed power-ups as the framed icon shared with the HUD (same icon and color), type-changes as a diamond in the
/// element color with a black centre. Pickups blink near the end of their lifetime and are culled to the view.
/// </summary>
public sealed class PickupRenderer
{
    private readonly Texture2D _pixel;
    private readonly PowerUpIcons _icons;

    /// <summary>Creates the renderer using a 1x1 white texture and the icons shared with the HUD.</summary>
    public PickupRenderer(Texture2D pixel, PowerUpIcons icons)
    {
        _pixel = pixel;
        _icons = icons;
    }

    /// <summary>Draws the pickups. Call inside a camera-transformed batch.</summary>
    public void Draw(SpriteBatch spriteBatch, PickupSystem pickups, Rectangle visibleWorld)
    {
        for (int i = 0; i < pickups.ActiveCount; i++)
        {
            Pickup pickup = pickups.GetActive(i);
            if (IsBlinkHidden(pickup))
            {
                continue;
            }

            if (pickup.Content.Kind == PickupKind.TimedPowerUp)
            {
                DrawPowerUp(spriteBatch, pickup, visibleWorld);
            }
            else
            {
                DrawElementChange(spriteBatch, pickup, visibleWorld);
            }
        }
    }

    private static bool IsBlinkHidden(Pickup pickup)
    {
        float remaining = pickup.LifetimeRemaining;
        if (remaining > GameConfig.Pickups.BlinkWarningTime)
        {
            return false;
        }

        return (int)(remaining / GameConfig.Pickups.BlinkInterval) % 2 == 0;
    }

    private void DrawPowerUp(SpriteBatch spriteBatch, Pickup pickup, Rectangle visibleWorld)
    {
        int scale = GameConfig.Pickups.PowerUpIconScale;
        Rectangle bounds = CenteredSquare(pickup.Position, PowerUpIcons.FramedSize(scale));
        if (!visibleWorld.Intersects(bounds))
        {
            return;
        }

        _icons.DrawPowerUp(spriteBatch, pickup.Content.PowerUp, bounds.Location, scale);
    }

    // A diamond made of one horizontal strip per row, widest in the middle.
    private void DrawElementChange(SpriteBatch spriteBatch, Pickup pickup, Rectangle visibleWorld)
    {
        int size = GameConfig.Pickups.ElementDrawSize;
        Rectangle bounds = CenteredSquare(pickup.Position, size);
        if (!visibleWorld.Intersects(bounds))
        {
            return;
        }

        Color color = PlaceholderTextures.GetElementColor(pickup.Content.Element);
        int half = size / 2;
        for (int row = 0; row < size; row++)
        {
            int width = size - (2 * Math.Abs(row - half));
            spriteBatch.Draw(_pixel, new Rectangle(bounds.X + ((size - width) / 2), bounds.Y + row, width, 1), color);
        }

        spriteBatch.Draw(_pixel, CenteredSquare(pickup.Position, GameConfig.Pickups.ElementCenterSize), GameConfig.Pickups.ElementCenterColor);
    }

    private static Rectangle CenteredSquare(Vector2 center, int size) =>
        new((int)MathF.Round(center.X) - (size / 2), (int)MathF.Round(center.Y) - (size / 2), size, size);
}
