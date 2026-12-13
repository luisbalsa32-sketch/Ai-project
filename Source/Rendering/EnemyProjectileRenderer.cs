using System;
using AIGame.Core;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>Draws enemy projectiles: an element-colored square with a dark-red outline, skipping those outside the view.</summary>
public sealed class EnemyProjectileRenderer
{
    private readonly Texture2D _pixel;

    /// <summary>Creates the renderer using a 1x1 white texture.</summary>
    public EnemyProjectileRenderer(Texture2D pixel)
    {
        _pixel = pixel;
    }

    /// <summary>Draws the projectiles. Call inside a camera-transformed batch.</summary>
    public void Draw(SpriteBatch spriteBatch, EnemyProjectileSystem projectiles, Rectangle visibleWorld)
    {
        int core = GameConfig.Enemies.ProjectileDrawSize;
        int outline = GameConfig.Enemies.ProjectileOutlineThickness;
        int size = core + (2 * outline);
        int half = size / 2;

        for (int i = 0; i < projectiles.ActiveCount; i++)
        {
            EnemyProjectile projectile = projectiles.GetActive(i);
            int x = (int)MathF.Round(projectile.Position.X) - half;
            int y = (int)MathF.Round(projectile.Position.Y) - half;
            var bounds = new Rectangle(x, y, size, size);
            if (!visibleWorld.Intersects(bounds))
            {
                continue;
            }

            spriteBatch.Draw(_pixel, bounds, GameConfig.Enemies.ProjectileOutlineColor);
            spriteBatch.Draw(
                _pixel, new Rectangle(x + outline, y + outline, core, core), PlaceholderTextures.GetElementColor(projectile.Element));
        }
    }
}
