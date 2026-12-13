using AIGame.Core;
using AIGame.Core.Enums;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

/// <summary>Test double that records every hit it receives.</summary>
internal sealed class FakeTarget : IDamageable
{
    private static int _globalHitSequence;

    public FakeTarget(Vector2 position, Element element = Element.Arcane, float radius = 6f)
    {
        Position = position;
        Element = element;
        CollisionRadius = radius;
    }

    public Vector2 Position { get; }

    public float CollisionRadius { get; }

    public Element Element { get; }

    public bool IsAlive { get; set; } = true;

    public int HitCount { get; private set; }

    public float LastDamage { get; private set; }

    /// <summary>Order in which this target was first hit, across all fake targets (0 = never).</summary>
    public int FirstHitSequence { get; private set; }

    public void TakeDamage(float amount)
    {
        HitCount++;
        LastDamage = amount;
        if (FirstHitSequence == 0)
        {
            FirstHitSequence = Interlocked.Increment(ref _globalHitSequence);
        }
    }
}
