using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>
/// Draws pickups: timed power-ups as a colored square with a white border, type-changes as a diamond in the
/// element color with a black centre. Pickups blink near the end of their lifetime and are culled to the view.
/// </summary>
public sealed class PickupRenderer
{
    private readonly Texture2D _pixel;

    /// <summary>Creates the renderer using a 1x1 white texture.</summary>
    public PickupRenderer(Texture2D pixel)
    {
        _pixel = pixel;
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
        Rectangle bounds = CenteredSquare(pickup.Position, GameConfig.Pickups.PowerUpDrawSize);
        if (!visibleWorld.Intersects(bounds))
        {
            return;
        }

        int border = GameConfig.Pickups.PowerUpBorder;
        spriteBatch.Draw(_pixel, bounds, GameConfig.Pickups.PowerUpBorderColor);
        spriteBatch.Draw(
            _pixel,
            new Rectangle(bounds.X + border, bounds.Y + border, bounds.Width - (2 * border), bounds.Height - (2 * border)),
            GameConfig.PowerUps.GetColor(pickup.Content.PowerUp));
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
