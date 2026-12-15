using System;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>One summon ring on the ground at a summoned member's position. Pooled by <see cref="SummonEffectSystem"/>.</summary>
public sealed class SummonEffect
{
    public bool IsActive { get; private set; }

    public Vector2 Position { get; private set; }

    public float Time { get; private set; }

    public float Duration { get; private set; }

    /// <summary>Start order, used to recycle the oldest effect when the pool is full.</summary>
    public long Order { get; private set; }

    /// <summary>0 at the start, 1 at the end.</summary>
    public float Progress => Duration > 0f ? Math.Clamp(Time / Duration, 0f, 1f) : 1f;

    /// <summary>Starts (or restarts) the effect.</summary>
    public void Start(Vector2 position, float duration, long order)
    {
        Position = position;
        Duration = duration;
        Order = order;
        Time = 0f;
        IsActive = duration > 0f;
    }

    /// <summary>Advances the effect; it ends after its duration.</summary>
    public void Update(float deltaTime)
    {
        Time += deltaTime;
        if (Time >= Duration)
        {
            Deactivate();
        }
    }

    public void Deactivate()
    {
        IsActive = false;
        Time = 0f;
    }
}
