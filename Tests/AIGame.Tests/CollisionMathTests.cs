using AIGame.Core;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class CollisionMathTests
{
    [Fact]
    public void Segment_ThroughCircle_HitsAtEntryPoint()
    {
        bool hit = CollisionMath.SegmentIntersectsCircle(
            new Vector2(0f, 0f), new Vector2(100f, 0f), new Vector2(50f, 0f), 10f, out float t);

        Assert.True(hit);
        Assert.Equal(0.4f, t, 0.0001f);
    }

    [Fact]
    public void Segment_PassingBeside_Misses()
    {
        Assert.False(CollisionMath.SegmentIntersectsCircle(
            new Vector2(0f, 0f), new Vector2(100f, 0f), new Vector2(50f, 20f), 10f, out _));
    }

    [Fact]
    public void Segment_EndingBeforeCircle_Misses()
    {
        Assert.False(CollisionMath.SegmentIntersectsCircle(
            new Vector2(0f, 0f), new Vector2(30f, 0f), new Vector2(50f, 0f), 10f, out _));
    }

    [Fact]
    public void Segment_StartingPastCircle_Misses()
    {
        Assert.False(CollisionMath.SegmentIntersectsCircle(
            new Vector2(70f, 0f), new Vector2(100f, 0f), new Vector2(50f, 0f), 10f, out _));
    }

    [Fact]
    public void Segment_Tangent_Hits()
    {
        Assert.True(CollisionMath.SegmentIntersectsCircle(
            new Vector2(0f, 10f), new Vector2(100f, 10f), new Vector2(50f, 0f), 10f, out _));
    }

    [Fact]
    public void Segment_StartingInside_HitsAtZero()
    {
        bool hit = CollisionMath.SegmentIntersectsCircle(
            new Vector2(48f, 0f), new Vector2(100f, 0f), new Vector2(50f, 0f), 10f, out float t);

        Assert.True(hit);
        Assert.Equal(0f, t);
    }

    [Fact]
    public void Segment_FastAndThin_DoesNotTunnel()
    {
        // One 400 px step straight through a small circle: a point check at either end would miss it.
        Assert.True(CollisionMath.SegmentIntersectsCircle(
            new Vector2(0f, 0f), new Vector2(400f, 0f), new Vector2(200f, 0f), 3f, out _));
    }

    [Fact]
    public void Rotate_QuarterTurn_IsClockwiseOnScreen()
    {
        Vector2 rotated = CollisionMath.Rotate(Vector2.UnitX, MathHelper.PiOver2);

        Assert.Equal(0f, rotated.X, 0.0001f);
        Assert.Equal(1f, rotated.Y, 0.0001f);
    }
}
