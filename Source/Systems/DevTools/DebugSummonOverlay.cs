#if DEBUG
using System;
using AIGame.Core;
using AIGame.Entities;
using AIGame.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Systems.DevTools;

/// <summary>
/// Debug-only: the minimum and maximum summon rings around Lethora and a small marker on each summoned member's
/// spawn position for a few seconds. Shown together with the collider overlay.
/// </summary>
public sealed class DebugSummonOverlay
{
    private readonly Texture2D _pixel;
    private readonly BossController _boss;
    private readonly Vector2[] _markers;
    private int _markerCount;
    private float _markerTimeRemaining;

    /// <summary>Creates the overlay and starts recording the positions of every summoned member.</summary>
    public DebugSummonOverlay(Texture2D pixel, BossController boss, int capacity)
    {
        _pixel = pixel;
        _boss = boss;
        _markers = new Vector2[capacity];
        _boss.OnEnemySummoned += RecordMarker;
    }

    public bool IsVisible { get; set; }

    /// <summary>Ages the spawn markers (gameplay deltaTime, so they freeze while paused).</summary>
    public void Update(float deltaTime)
    {
        _markerTimeRemaining = MathF.Max(0f, _markerTimeRemaining - deltaTime);
        if (_markerTimeRemaining <= 0f)
        {
            _markerCount = 0;
        }
    }

    /// <summary>Forgets the markers (new run).</summary>
    public void Reset()
    {
        _markerCount = 0;
        _markerTimeRemaining = 0f;
    }

    /// <summary>Draws the rings and markers if visible. Call inside the camera-transformed world batch.</summary>
    public void Draw(SpriteBatch spriteBatch, Rectangle visibleWorld)
    {
        if (!IsVisible)
        {
            return;
        }

        Enemy? boss = _boss.Boss;
        if (boss is not null)
        {
            int cx = (int)MathF.Round(boss.Position.X);
            int cy = (int)MathF.Round(boss.Position.Y);
            Color color = GameConfig.DebugTools.SummonRingColor;
            PixelCircle.Draw(spriteBatch, _pixel, cx, cy, (int)MathF.Round(SummonPlacement.EffectiveMinRadius), color);
            PixelCircle.Draw(spriteBatch, _pixel, cx, cy, (int)MathF.Round(SummonPlacement.EffectiveMaxRadius), color);
        }

        int size = GameConfig.DebugTools.SummonMarkerSize;
        for (int i = 0; i < _markerCount; i++)
        {
            var marker = new Rectangle(
                (int)MathF.Round(_markers[i].X) - (size / 2), (int)MathF.Round(_markers[i].Y) - (size / 2), size, size);
            if (visibleWorld.Intersects(marker))
            {
                spriteBatch.Draw(_pixel, marker, GameConfig.DebugTools.SummonMarkerColor);
            }
        }
    }

    // A new summon replaces the previous markers; members of the same summon accumulate.
    private void RecordMarker(Vector2 position)
    {
        if (_markerTimeRemaining < GameConfig.DebugTools.SummonMarkerDuration)
        {
            _markerCount = 0;
        }

        _markerTimeRemaining = GameConfig.DebugTools.SummonMarkerDuration;
        if (_markerCount < _markers.Length)
        {
            _markers[_markerCount++] = position;
        }
    }
}
#endif
