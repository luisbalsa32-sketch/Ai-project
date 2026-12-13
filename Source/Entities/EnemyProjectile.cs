using AIGame.Core.Enums;
using Microsoft.Xna.Framework;

namespace AIGame.Entities;

/// <summary>Pooled enemy projectile. Deals flat damage to the player, hits once and never pierces.</summary>
public sealed class EnemyProjectile
{
    public Vector2 Position { get; private set; }

    /// <summary>Position at the start of the last step; the swept collision uses previous -> current.</summary>
    public Vector2 PreviousPosition { get; private set; }

    /// <summary>Normalized travel direction.</summary>
    public Vector2 Direction { get; private set; }

    public float Speed { get; private set; }

    /// <summary>Flat damage dealt to the player (no element modifier).</summary>
    public float Damage { get; private set; }

    /// <summary>Element of the enemy that fired it. Only used for its color.</summary>
    public Element Element { get; private set; }

    public float CollisionRadius { get; private set; }

    public float TraveledDistance { get; private set; }

    public float MaxRange { get; private set; }

    /// <summary>True once the projectile has hit the player.</summary>
    public bool HasHit { get; private set; }

    /// <summary>True when the projectile hit something or reached its range.</summary>
    public bool IsSpent => HasHit || TraveledDistance >= MaxRange;

    /// <summary>Initializes a projectile taken from the pool.</summary>
    public void Launch(
        Vector2 position, Vector2 direction, float speed, float damage, Element element, float maxRange, float collisionRadius)
    {
        Position = position;
        PreviousPosition = position;
        Direction = direction;
        Speed = speed;
        Damage = damage;
        Element = element;
        MaxRange = maxRange;
        CollisionRadius = collisionRadius;
        TraveledDistance = 0f;
        HasHit = false;
    }

    /// <summary>Moves forward by <paramref name="distance"/>, keeping the previous position for the swept test.</summary>
    public void Advance(float distance)
    {
        PreviousPosition = Position;
        Position += Direction * distance;
        TraveledDistance += distance;
    }

    /// <summary>Marks the projectile as used up.</summary>
    public void RegisterHit() => HasHit = true;

    /// <summary>Clears all state so the instance can be reused from the pool.</summary>
    public void Reset()
    {
        Position = Vector2.Zero;
        PreviousPosition = Vector2.Zero;
        Direction = Vector2.Zero;
        Speed = 0f;
        Damage = 0f;
        Element = default;
        MaxRange = 0f;
        CollisionRadius = 0f;
        TraveledDistance = 0f;
        HasHit = false;
    }
}
