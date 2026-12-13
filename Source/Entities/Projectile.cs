using System;
using AIGame.Core;
using AIGame.Core.Enums;
using Microsoft.Xna.Framework;

namespace AIGame.Entities;

/// <summary>Pooled projectile. Movement is driven by ProjectileSystem; collision by CollisionSystem.</summary>
public sealed class Projectile
{
    private readonly IDamageable?[] _hitTargets;

    /// <summary>Creates a projectile able to remember up to <paramref name="maxHits"/> targets.</summary>
    public Projectile(int maxHits)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxHits);
        _hitTargets = new IDamageable?[maxHits];
    }

    public Vector2 Position { get; private set; }

    /// <summary>Position at the start of the last step; the swept collision uses previous -> current.</summary>
    public Vector2 PreviousPosition { get; private set; }

    /// <summary>Normalized travel direction.</summary>
    public Vector2 Direction { get; private set; }

    public float Speed { get; private set; }

    /// <summary>Damage before the element multiplier.</summary>
    public float Damage { get; private set; }

    public Element Element { get; private set; }

    public float CollisionRadius { get; private set; }

    public float TraveledDistance { get; private set; }

    public float MaxRange { get; private set; }

    /// <summary>How many more targets this projectile can hit.</summary>
    public int RemainingPierce { get; private set; }

    /// <summary>Targets hit so far.</summary>
    public int HitCount { get; private set; }

    /// <summary>True when the projectile reached its range or used all its pierce.</summary>
    public bool IsSpent => RemainingPierce <= 0 || TraveledDistance >= MaxRange;

    /// <summary>Initializes a projectile taken from the pool.</summary>
    public void Launch(
        Vector2 position, Vector2 direction, float speed, float damage, Element element, float maxRange, int maxPierce, float collisionRadius)
    {
        if (maxPierce > _hitTargets.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(maxPierce), maxPierce, "Pierce exceeds the hit buffer size.");
        }

        Position = position;
        PreviousPosition = position;
        Direction = direction;
        Speed = speed;
        Damage = damage;
        Element = element;
        MaxRange = maxRange;
        RemainingPierce = maxPierce;
        CollisionRadius = collisionRadius;
        TraveledDistance = 0f;
    }

    /// <summary>Moves forward by <paramref name="distance"/>, keeping the previous position for the swept test.</summary>
    public void Advance(float distance)
    {
        PreviousPosition = Position;
        Position += Direction * distance;
        TraveledDistance += distance;
    }

    /// <summary>True if <paramref name="target"/> was already hit by this projectile.</summary>
    public bool HasHit(IDamageable target)
    {
        for (int i = 0; i < HitCount; i++)
        {
            if (ReferenceEquals(_hitTargets[i], target))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Remembers a hit and consumes one pierce.</summary>
    public void RegisterHit(IDamageable target)
    {
        if (RemainingPierce <= 0)
        {
            throw new InvalidOperationException("The projectile has no pierce left.");
        }

        _hitTargets[HitCount] = target;
        HitCount++;
        RemainingPierce--;
    }

    /// <summary>Clears all state so the instance can be reused from the pool.</summary>
    public void Reset()
    {
        Array.Clear(_hitTargets, 0, HitCount);
        HitCount = 0;
        RemainingPierce = 0;
        TraveledDistance = 0f;
        Position = Vector2.Zero;
        PreviousPosition = Vector2.Zero;
        Direction = Vector2.Zero;
        Speed = 0f;
        Damage = 0f;
        MaxRange = 0f;
        CollisionRadius = 0f;
    }
}
