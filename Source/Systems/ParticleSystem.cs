using System;
using AIGame.Core;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>
/// Cosmetic particles (small colored squares that fly out and fade). Stored in a fixed struct array, so emitting and
/// updating never allocate. When the cap is reached, new particles are skipped.
/// </summary>
public sealed class ParticleSystem
{
    private readonly Particle[] _particles;
    private readonly Random _random;

    /// <summary>Creates the system with room for <paramref name="capacity"/> particles.</summary>
    public ParticleSystem(int capacity, Random random)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        ArgumentNullException.ThrowIfNull(random);

        _particles = new Particle[capacity];
        _random = random;
    }

    /// <summary>Live particles.</summary>
    public int ActiveCount { get; private set; }

    public int Capacity => _particles.Length;

    /// <summary>Live particle at <paramref name="index"/> (0..ActiveCount-1).</summary>
    public ref readonly Particle GetActive(int index) => ref _particles[index];

    /// <summary>Emits up to <paramref name="count"/> particles flying out of <paramref name="position"/> in random directions.</summary>
    public void Emit(Vector2 position, Color color, int count)
    {
        if (!GameConfig.Effects.ParticlesEnabled)
        {
            return;
        }

        for (int i = 0; i < count && ActiveCount < _particles.Length; i++)
        {
            float angle = NextRange(0f, MathHelper.TwoPi);
            float speed = NextRange(GameConfig.Effects.ParticleMinSpeed, GameConfig.Effects.ParticleMaxSpeed);
            float lifetime = NextRange(GameConfig.Effects.ParticleMinLifetime, GameConfig.Effects.ParticleMaxLifetime);

            _particles[ActiveCount] = new Particle(
                position, new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed, color, lifetime, lifetime);
            ActiveCount++;
        }
    }

    /// <summary>Moves, slows and ages the particles; expired ones are removed.</summary>
    public void Update(float deltaTime)
    {
        float drag = MathF.Exp(-GameConfig.Effects.ParticleDrag * deltaTime);
        for (int i = ActiveCount - 1; i >= 0; i--)
        {
            ref Particle particle = ref _particles[i];
            particle.Life -= deltaTime;
            if (particle.Life <= 0f)
            {
                ActiveCount--;
                _particles[i] = _particles[ActiveCount];
                continue;
            }

            particle.Position += particle.Velocity * deltaTime;
            particle.Velocity *= drag;
        }
    }

    /// <summary>Removes every particle.</summary>
    public void Clear() => ActiveCount = 0;

    private float NextRange(float min, float max) => min + ((float)_random.NextDouble() * (max - min));
}
