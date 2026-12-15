using System;
using Microsoft.Xna.Framework;

namespace AIGame.Core;

/// <summary>Narrow-phase geometry helpers.</summary>
public static class CollisionMath
{
    /// <summary>True when two circles touch or overlap.</summary>
    public static bool CirclesOverlap(Vector2 centerA, float radiusA, Vector2 centerB, float radiusB)
    {
        float touchDistance = radiusA + radiusB;
        return Vector2.DistanceSquared(centerA, centerB) <= touchDistance * touchDistance;
    }

    /// <summary>
    /// Swept test of the segment <paramref name="start"/> -> <paramref name="end"/> against a circle.
    /// <paramref name="t"/> is the first contact point along the segment (0 = start, 1 = end).
    /// A segment that starts inside the circle hits at t = 0.
    /// </summary>
    public static bool SegmentIntersectsCircle(Vector2 start, Vector2 end, Vector2 center, float radius, out float t)
    {
        Vector2 fromCenter = start - center;
        float startOutside = fromCenter.LengthSquared() - (radius * radius);
        if (startOutside <= 0f)
        {
            t = 0f;
            return true;
        }

        Vector2 segment = end - start;
        float a = segment.LengthSquared();
        if (a <= float.Epsilon)
        {
            t = 0f;
            return false;
        }

        float b = 2f * Vector2.Dot(fromCenter, segment);
        float discriminant = (b * b) - (4f * a * startOutside);
        if (discriminant < 0f)
        {
            t = 0f;
            return false;
        }

        // The start is outside, so both roots share a sign and the smaller one is the entry point.
        float entry = (-b - MathF.Sqrt(discriminant)) / (2f * a);
        if (entry < 0f || entry > 1f)
        {
            t = 0f;
            return false;
        }

        t = entry;
        return true;
    }

    /// <summary>Rotates <paramref name="vector"/> by <paramref name="radians"/> (positive = clockwise on screen, Y down).</summary>
    public static Vector2 Rotate(Vector2 vector, float radians)
    {
        float cos = MathF.Cos(radians);
        float sin = MathF.Sin(radians);
        return new Vector2((vector.X * cos) - (vector.Y * sin), (vector.X * sin) + (vector.Y * cos));
    }
}
