using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>One cosmetic particle. A struct so the particle array needs no pooling and no allocations.</summary>
public struct Particle
{
    public Vector2 Position;
    public Vector2 Velocity;
    public Color Color;
    public float Life;
    public float MaxLife;

    /// <summary>Creates a particle.</summary>
    public Particle(Vector2 position, Vector2 velocity, Color color, float life, float maxLife)
    {
        Position = position;
        Velocity = velocity;
        Color = color;
        Life = life;
        MaxLife = maxLife;
    }

    /// <summary>1 when emitted, fading to 0 when it expires.</summary>
    public readonly float Alpha => MaxLife > 0f ? Life / MaxLife : 0f;
}
