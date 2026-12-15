#if DEBUG
using System;
using AIGame.Core;
using AIGame.Rendering;
using AIGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.UI.DevTools;

/// <summary>
/// Debug-only text overlay (top-right): frame time, FPS, GC collections per generation, managed bytes allocated per
/// second, enemies, projectiles, pickups, active groups and the current enemy intensity. The text is written into a
/// reusable buffer, so the overlay itself allocates nothing and the allocation readout stays honest.
/// </summary>
public sealed class DebugOverlay
{
    private const int KilobyteSize = 1024;
    private const float MillisecondsPerSecond = 1000f;

    private readonly BitmapFont _font;
    private readonly PhaseManager _phases;
    private readonly EnemySystem _enemies;
    private readonly ProjectileSystem _projectiles;
    private readonly EnemyProjectileSystem _enemyProjectiles;
    private readonly PickupSystem _pickups;
    private readonly EnemyGroupTracker _groups;
    private readonly TextBuffer _text = new();
    private readonly string[] _missingSpriteLines;

    private float _windowTime;
    private int _windowFrames;
    private long _windowStartBytes;
    private float _averageFrameMs;
    private int _framesPerSecond;
    private int _allocatedKbPerSecond;

    /// <summary>Creates the overlay.</summary>
    public DebugOverlay(
        BitmapFont font,
        PhaseManager phases,
        EnemySystem enemies,
        ProjectileSystem projectiles,
        EnemyProjectileSystem enemyProjectiles,
        PickupSystem pickups,
        EnemyGroupTracker groups,
        SpriteLoadReport spriteReport)
    {
        _font = font;
        _phases = phases;
        _enemies = enemies;
        _projectiles = projectiles;
        _enemyProjectiles = enemyProjectiles;
        _pickups = pickups;
        _groups = groups;
        _windowStartBytes = GC.GetAllocatedBytesForCurrentThread();

        // Built once: the warnings are drawn every frame without allocating.
        _missingSpriteLines = new string[spriteReport.Problems.Count];
        for (int i = 0; i < _missingSpriteLines.Length; i++)
        {
            _missingSpriteLines[i] = (GameConfig.Sprites.MissingSpriteWarning + spriteReport.Problems[i].Name).ToUpperInvariant();
        }
    }

    public bool IsVisible { get; set; }

    /// <summary>Accumulates frame times and, once per measuring window, the frame and allocation averages.</summary>
    public void Update(float deltaTime)
    {
        _windowTime += deltaTime;
        _windowFrames++;
        if (_windowTime < GameConfig.DebugTools.MeasureWindow)
        {
            return;
        }

        long bytes = GC.GetAllocatedBytesForCurrentThread();
        _averageFrameMs = _windowTime / _windowFrames * MillisecondsPerSecond;
        _framesPerSecond = (int)MathF.Round(_windowFrames / _windowTime);
        _allocatedKbPerSecond = (int)((bytes - _windowStartBytes) / _windowTime / KilobyteSize);
        _windowTime = 0f;
        _windowFrames = 0;
        _windowStartBytes = bytes;
    }

    /// <summary>
    /// Draws the overlay if visible, and always the MISSING SPRITE warnings (bottom-right). Call inside a batch without
    /// the camera transform.
    /// </summary>
    public void Draw(SpriteBatch spriteBatch)
    {
        DrawMissingSprites(spriteBatch);
        if (!IsVisible)
        {
            return;
        }

        int y = GameConfig.UI.Margin;
        int line = GameConfig.UI.DebugOverlayLineHeight;

        _text.Clear().Append("FRAME ").AppendTenths(_averageFrameMs).Append(" MS  FPS ").Append(_framesPerSecond);
        DrawLine(spriteBatch, ref y, line);
        _text.Clear().Append("GC ").Append(GC.CollectionCount(0)).Append(" / ").Append(GC.CollectionCount(1))
            .Append(" / ").Append(GC.CollectionCount(2));
        DrawLine(spriteBatch, ref y, line);
        _text.Clear().Append("ALLOC ").Append(_allocatedKbPerSecond).Append(" KB/S");
        DrawLine(spriteBatch, ref y, line);
        _text.Clear().Append("ENEMIES ").Append(_enemies.AliveCount);
        DrawLine(spriteBatch, ref y, line);
        _text.Clear().Append("PROJECTILES ").Append(_projectiles.ActiveCount).Append(" / ").Append(_enemyProjectiles.ActiveCount);
        DrawLine(spriteBatch, ref y, line);
        _text.Clear().Append("PICKUPS ").Append(_pickups.ActiveCount);
        DrawLine(spriteBatch, ref y, line);
        _text.Clear().Append("GROUPS ").Append(_groups.ActiveCount);
        DrawLine(spriteBatch, ref y, line);
        _text.Clear().Append("INTENSITY ").AppendTenths(_phases.CurrentIntensity);
        DrawLine(spriteBatch, ref y, line);
    }

    private void DrawMissingSprites(SpriteBatch spriteBatch)
    {
        int right = GameConfig.Display.VirtualWidth - GameConfig.UI.Margin;
        int line = GameConfig.UI.DebugOverlayLineHeight;
        int y = GameConfig.Display.VirtualHeight - GameConfig.UI.Margin - (line * _missingSpriteLines.Length);
        for (int i = 0; i < _missingSpriteLines.Length; i++)
        {
            _font.DrawStringRight(spriteBatch, _missingSpriteLines[i], right, y, GameConfig.DebugTools.MissingSpriteColor, shadow: true);
            y += line;
        }
    }

    private void DrawLine(SpriteBatch spriteBatch, ref int y, int line)
    {
        int right = GameConfig.Display.VirtualWidth - GameConfig.UI.Margin;
        _font.DrawStringRight(spriteBatch, _text.AsSpan(), right, y, GameConfig.UI.DebugOverlayColor, shadow: true);
        y += line;
    }
}
#endif
