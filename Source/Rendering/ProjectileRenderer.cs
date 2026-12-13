using AIGame.Core;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>Draws active projectiles as small element-colored squares, skipping those outside the view.</summary>
public sealed class ProjectileRenderer
{
    private readonly Texture2D _pixel;

    /// <summary>Creates the renderer using a 1x1 white texture.</summary>
    public ProjectileRenderer(Texture2D pixel)
    {
        _pixel = pixel;
    }

    /// <summary>Draws the projectiles. Call inside a camera-transformed batch.</summary>
    public void Draw(SpriteBatch spriteBatch, ProjectileSystem projectiles, Rectangle visibleWorld)
    {
        int size = GameConfig.Projectiles.DrawSize;
        int half = size / 2;

        for (int i = 0; i < projectiles.ActiveCount; i++)
        {
            Projectile projectile = projectiles.GetActive(i);
            int x = (int)System.MathF.Round(projectile.Position.X) - half;
            int y = (int)System.MathF.Round(projectile.Position.Y) - half;
            var bounds = new Rectangle(x, y, size, size);
            if (!visibleWorld.Intersects(bounds))
            {
                continue;
            }

            spriteBatch.Draw(_pixel, bounds, PlaceholderTextures.GetElementColor(projectile.Element));
        }
    }
}
