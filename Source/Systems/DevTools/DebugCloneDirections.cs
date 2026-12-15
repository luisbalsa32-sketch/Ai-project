#if DEBUG
using System;
using AIGame.Core;
using AIGame.Entities;
using AIGame.Rendering;
using AIGame.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Systems.DevTools;

/// <summary>
/// Debug-only: a thin line from each clone along its exact fire direction, in the player's element color, with the
/// clone number at its end. Shown together with the collider overlay.
/// </summary>
public sealed class DebugCloneDirections
{
    private readonly Texture2D _pixel;
    private readonly BitmapFont _font;
    private readonly Player _player;
    private readonly CloneSystem _clones;
    private readonly string[] _numbers;

    /// <summary>Creates the overlay over the run's player and clones.</summary>
    public DebugCloneDirections(Texture2D pixel, BitmapFont font, Player player, CloneSystem clones)
    {
        _pixel = pixel;
        _font = font;
        _player = player;
        _clones = clones;
        _numbers = new string[CloneSlots.Count];
        for (int i = 0; i < _numbers.Length; i++)
        {
            _numbers[i] = (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    public bool IsVisible { get; set; }

    /// <summary>Draws the lines and numbers if visible. Call inside the camera-transformed world batch.</summary>
    public void Draw(SpriteBatch spriteBatch, Rectangle visibleWorld)
    {
        if (!IsVisible)
        {
            return;
        }

        float length = GameConfig.DebugTools.CloneDirectionLineLength;
        Color color = PlaceholderTextures.GetElementColor(_player.Element) * GameConfig.DebugTools.CloneDirectionLineAlpha;

        for (int i = 0; i < _clones.ActiveCount; i++)
        {
            Clone clone = _clones.GetActive(i);
            if (!visibleWorld.Contains((int)MathF.Round(clone.Position.X), (int)MathF.Round(clone.Position.Y)))
            {
                continue;
            }

            Vector2 direction = CloneSlots.GetDirection(_player.AimDirection, i);
            float rotation = MathF.Atan2(direction.Y, direction.X);
            spriteBatch.Draw(_pixel, clone.Position, null, color, rotation, new Vector2(0f, 0.5f), new Vector2(length, 1f), SpriteEffects.None, 0f);

            Vector2 end = clone.Position + (direction * (length + BitmapFont.LineHeight(1)));
            _font.DrawStringCentered(
                spriteBatch, _numbers[i], (int)MathF.Round(end.X), (int)MathF.Round(end.Y) - (BitmapFont.LineHeight(1) / 2), color);
        }
    }
}
#endif
