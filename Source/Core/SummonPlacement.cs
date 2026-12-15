using System;
using AIGame.Core.Enums;
using Microsoft.Xna.Framework;

namespace AIGame.Core;

/// <summary>
/// Where Lethora's summoned members appear: random points in a ring around her, uniform over the ring's area, kept
/// away from the player and from each other with a bounded number of retries. Pure and allocation-free.
/// </summary>
public static class SummonPlacement
{
    /// <summary>
    /// The configured minimum ring radius, raised to at least Lethora's collider radius plus the largest regular
    /// enemy collider radius, so no member is ever placed inside her.
    /// </summary>
    public static float EffectiveMinRadius { get; } = Math.Max(
        GameConfig.Boss.SummonRingMinRadius, GameConfig.Boss.Stats.ColliderRadius + LargestRegularColliderRadius());

    /// <summary>The configured maximum ring radius, never below <see cref="EffectiveMinRadius"/>.</summary>
    public static float EffectiveMaxRadius => Math.Max(GameConfig.Boss.SummonRingMaxRadius, EffectiveMinRadius);

    /// <summary>
    /// Fills the first <paramref name="count"/> entries of <paramref name="result"/> with member positions around
    /// <paramref name="center"/>. Each member tries up to <paramref name="maxAttempts"/> candidates and takes the first
    /// one at least <paramref name="minPlayerDistance"/> from the player and <paramref name="memberSpacing"/> from the
    /// members already placed. If none qualifies it keeps the best: a player-safe candidate with the most spacing,
    /// otherwise the candidate farthest from the player. Returns how many candidates were rejected.
    /// </summary>
    public static int GetPositions(
        Vector2 center,
        int count,
        float minRadius,
        float maxRadius,
        Vector2 playerPosition,
        float minPlayerDistance,
        float memberSpacing,
        int maxAttempts,
        Random random,
        Span<Vector2> result)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(count, result.Length);

        minRadius = MathF.Max(0f, minRadius);
        maxRadius = MathF.Max(minRadius, maxRadius);
        int attempts = Math.Max(1, maxAttempts);
        int rejected = 0;

        for (int i = 0; i < count; i++)
        {
            Vector2 bestSafe = Vector2.Zero;
            float bestSafeSpacing = -1f;
            Vector2 farthest = Vector2.Zero;
            float farthestPlayerDistance = -1f;
            bool placed = false;

            for (int attempt = 0; attempt < attempts; attempt++)
            {
                Vector2 candidate = SampleRing(center, minRadius, maxRadius, random);
                float playerDistance = Vector2.Distance(candidate, playerPosition);
                float spacing = NearestDistance(candidate, result[..i]);
                bool playerSafe = playerDistance >= minPlayerDistance;

                if (playerSafe && spacing >= memberSpacing)
                {
                    result[i] = candidate;
                    placed = true;
                    break;
                }

                rejected++;
                if (playerSafe && spacing > bestSafeSpacing)
                {
                    bestSafe = candidate;
                    bestSafeSpacing = spacing;
                }

                if (playerDistance > farthestPlayerDistance)
                {
                    farthest = candidate;
                    farthestPlayerDistance = playerDistance;
                }
            }

            if (!placed)
            {
                result[i] = bestSafeSpacing >= 0f ? bestSafe : farthest;
            }
        }

        return rejected;
    }

    /// <summary>Random point in the ring, uniform over its area (radius = sqrt of a uniform r² between min² and max²).</summary>
    public static Vector2 SampleRing(Vector2 center, float minRadius, float maxRadius, Random random)
    {
        float angle = random.NextSingle() * MathHelper.TwoPi;
        float minSquared = minRadius * minRadius;
        float radius = MathF.Sqrt(minSquared + (random.NextSingle() * ((maxRadius * maxRadius) - minSquared)));
        return center + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius);
    }

    // Distance to the closest already placed member; +infinity when there is none.
    private static float NearestDistance(Vector2 candidate, ReadOnlySpan<Vector2> placed)
    {
        float nearest = float.PositiveInfinity;
        for (int i = 0; i < placed.Length; i++)
        {
            nearest = MathF.Min(nearest, Vector2.Distance(candidate, placed[i]));
        }

        return nearest;
    }

    private static float LargestRegularColliderRadius()
    {
        float largest = 0f;
        for (int i = 0; i < GameConfig.Enemies.RegularTypeCount; i++)
        {
            largest = MathF.Max(largest, GameConfig.Enemies.GetStats((EnemyType)i).ColliderRadius);
        }

        return largest;
    }
}
