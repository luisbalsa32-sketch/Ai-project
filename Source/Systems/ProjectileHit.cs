using AIGame.Core;

namespace AIGame.Systems;

/// <summary>A target touched by a projectile this frame, at <paramref name="T"/> (0..1) along the swept segment.</summary>
public readonly record struct ProjectileHit(float T, IDamageable Target);
