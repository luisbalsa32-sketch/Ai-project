#if DEBUG
using AIGame.Core;
using AIGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.UI.DevTools;

/// <summary>
/// Debug-only text overlay (top-right): FPS, enemies alive, projectiles, pickups, active groups and the current
/// enemy intensity. It builds strings, so it only does so while it is visible.
/// </summary>
public sealed class DebugOverlay
{
    private readonly BitmapFont _font;
    private readonly PhaseManager _phases;
    private readonly EnemySystem _enemies;
    private readonly ProjectileSystem _projectiles;
    private readonly EnemyProjectileSystem _enemyProjectiles;
    private readonly PickupSystem _pickups;
    private readonly EnemyGroupTracker _groups;
    private float _framesPerSecond;

    /// <summary>Creates the overlay.</summary>
    public DebugOverlay(
        BitmapFont font,
        PhaseManager phases,
        EnemySystem enemies,
        ProjectileSystem projectiles,
        EnemyProjectileSystem enemyProjectiles,
        PickupSystem pickups,
        EnemyGroupTracker groups)
    {
        _font = font;
        _phases = phases;
        _enemies = enemies;
        _projectiles = projectiles;
        _enemyProjectiles = enemyProjectiles;
        _pickups = pickups;
        _groups = groups;
    }

    public bool IsVisible { get; set; }

    /// <summary>Smooths the frame rate from the frame time.</summary>
    public void Update(float deltaTime)
    {
        if (deltaTime > 0f)
        {
            _framesPerSecond = MathHelper.Lerp(_framesPerSecond, 1f / deltaTime, GameConfig.DebugTools.FrameTimeSmoothing);
        }
    }

    /// <summary>Draws the overlay if visible. Call inside a batch without the camera transform.</summary>
    public void Draw(SpriteBatch spriteBatch)
    {
        if (!IsVisible)
        {
            return;
        }

        int right = GameConfig.Display.VirtualWidth - GameConfig.UI.Margin;
        int y = GameConfig.UI.Margin;
        int line = GameConfig.UI.DebugOverlayLineHeight;
        Color color = GameConfig.UI.DebugOverlayColor;

        _font.DrawStringRight(spriteBatch, $"FPS {_framesPerSecond:0}", right, y, color, shadow: true);
        _font.DrawStringRight(spriteBatch, $"ENEMIES {_enemies.AliveCount}", right, y + line, color, shadow: true);
        _font.DrawStringRight(
            spriteBatch, $"PROJECTILES {_projectiles.ActiveCount} / {_enemyProjectiles.ActiveCount}", right, y + (2 * line), color, shadow: true);
        _font.DrawStringRight(spriteBatch, $"PICKUPS {_pickups.ActiveCount}", right, y + (3 * line), color, shadow: true);
        _font.DrawStringRight(spriteBatch, $"GROUPS {_groups.ActiveCount}", right, y + (4 * line), color, shadow: true);
        _font.DrawStringRight(spriteBatch, $"INTENSITY {_phases.CurrentIntensity:0.0}", right, y + (5 * line), color, shadow: true);
    }
}
#endif
