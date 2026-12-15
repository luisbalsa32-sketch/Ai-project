using System;
using AIGame.Core;
using AIGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Rendering;

/// <summary>Draws particles as small fading squares, skipping those outside the view.</summary>
public sealed class ParticleRenderer
{
    private readonly Texture2D _pixel;

    /// <summary>Creates the renderer using a 1x1 white texture.</summary>
    public ParticleRenderer(Texture2D pixel)
    {
        _pixel = pixel;
    }

    /// <summary>Draws the particles. Call inside a camera-transformed batch.</summary>
    public void Draw(SpriteBatch spriteBatch, ParticleSystem particles, Rectangle visibleWorld)
    {
        int size = GameConfig.Effects.ParticleSize;
        int half = size / 2;

        for (int i = 0; i < particles.ActiveCount; i++)
        {
            ref readonly Particle particle = ref particles.GetActive(i);
            var bounds = new Rectangle(
                (int)MathF.Round(particle.Position.X) - half, (int)MathF.Round(particle.Position.Y) - half, size, size);
            if (visibleWorld.Intersects(bounds))
            {
                spriteBatch.Draw(_pixel, bounds, particle.Color * particle.Alpha);
            }
        }
    }
}
