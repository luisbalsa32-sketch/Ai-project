using AIGame.Core;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class SpatialHashGridTests
{
    private static SpatialHashGrid CreateGrid() => new(cellSize: 64f, bucketCount: 256, maxItems: 32, maxEntries: 128);

    [Fact]
    public void QuerySegment_FindsNearbyAndSkipsFarTargets()
    {
        var grid = CreateGrid();
        var near = new FakeTarget(new Vector2(50f, 0f));
        var far = new FakeTarget(new Vector2(5000f, 5000f));
        grid.Insert(near);
        grid.Insert(far);
        var buffer = new IDamageable[8];

        int count = grid.QuerySegment(new Vector2(0f, 0f), new Vector2(100f, 0f), 3f, buffer);

        Assert.Contains(near, buffer.Take(count));
        Assert.DoesNotContain(far, buffer.Take(count));
    }

    [Fact]
    public void QuerySegment_TargetSpanningSeveralCells_IsReturnedOnce()
    {
        var grid = CreateGrid();
        var onCorner = new FakeTarget(new Vector2(64f, 64f), radius: 10f);
        grid.Insert(onCorner);
        var buffer = new IDamageable[8];

        int count = grid.QuerySegment(new Vector2(0f, 0f), new Vector2(128f, 128f), 3f, buffer);

        Assert.Equal(1, count);
        Assert.Same(onCorner, buffer[0]);
    }

    [Fact]
    public void QuerySegment_WorksWithNegativeCoordinates()
    {
        var grid = CreateGrid();
        var target = new FakeTarget(new Vector2(-300f, -170f));
        grid.Insert(target);
        var buffer = new IDamageable[8];

        int count = grid.QuerySegment(new Vector2(-320f, -170f), new Vector2(-280f, -170f), 3f, buffer);

        Assert.Equal(1, count);
    }

    [Fact]
    public void Clear_RemovesEverything()
    {
        var grid = CreateGrid();
        grid.Insert(new FakeTarget(new Vector2(10f, 10f)));
        grid.Clear();
        var buffer = new IDamageable[8];

        int count = grid.QuerySegment(new Vector2(0f, 0f), new Vector2(20f, 20f), 3f, buffer);

        Assert.Equal(0, count);
        Assert.Equal(0, grid.Count);
    }

    [Fact]
    public void Constructor_BucketCountNotPowerOfTwo_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SpatialHashGrid(64f, 100, 8, 8));
    }
}
