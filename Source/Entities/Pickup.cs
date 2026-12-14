using AIGame.Core;
using Microsoft.Xna.Framework;

namespace AIGame.Entities;

/// <summary>Pooled item on the ground. Moved, expired and collected by PickupSystem.</summary>
public sealed class Pickup
{
    public PickupContent Content { get; private set; }

    public Vector2 Position { get; set; }

    /// <summary>Seconds until the pickup disappears.</summary>
    public float LifetimeRemaining { get; private set; }

    public float CollisionRadius { get; private set; }

    /// <summary>Increasing number given at spawn; the lowest one is the oldest pickup.</summary>
    public long SpawnOrder { get; private set; }

    public bool IsExpired => LifetimeRemaining <= 0f;

    /// <summary>Initializes a pickup taken from the pool.</summary>
    public void Spawn(PickupContent content, Vector2 position, float lifetime, float collisionRadius, long spawnOrder)
    {
        Content = content;
        Position = position;
        LifetimeRemaining = lifetime;
        CollisionRadius = collisionRadius;
        SpawnOrder = spawnOrder;
    }

    /// <summary>Counts the lifetime down.</summary>
    public void Age(float deltaTime) => LifetimeRemaining -= deltaTime;

    /// <summary>Clears all state so the instance can be reused from the pool.</summary>
    public void Reset()
    {
        Content = default;
        Position = Vector2.Zero;
        LifetimeRemaining = 0f;
        CollisionRadius = 0f;
        SpawnOrder = 0;
    }
}
