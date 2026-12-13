using AIGame.Core;

namespace AIGame.Tests;

public class ObjectPoolTests
{
    private sealed class Item
    {
        public int Value { get; set; }
    }

    [Fact]
    public void Constructor_PreWarmsAllInstances()
    {
        int created = 0;
        var pool = new ObjectPool<Item>(4, () => { created++; return new Item(); });

        Assert.Equal(4, created);
        Assert.Equal(4, pool.AvailableCount);
        Assert.Equal(0, pool.ActiveCount);
    }

    [Fact]
    public void Get_WhenExhausted_ReturnsNullWithoutCreating()
    {
        int created = 0;
        var pool = new ObjectPool<Item>(2, () => { created++; return new Item(); });

        Assert.NotNull(pool.Get());
        Assert.NotNull(pool.Get());
        Assert.Null(pool.Get());
        Assert.Equal(2, created);
        Assert.Equal(2, pool.ActiveCount);
    }

    [Fact]
    public void Return_RunsResetAndReusesInstance()
    {
        var pool = new ObjectPool<Item>(1, () => new Item(), item => item.Value = 0);

        Item first = pool.Get()!;
        first.Value = 42;
        pool.Return(first);
        Item second = pool.Get()!;

        Assert.Same(first, second);
        Assert.Equal(0, second.Value);
    }

    [Fact]
    public void Return_MoreThanCapacity_Throws()
    {
        var pool = new ObjectPool<Item>(1, () => new Item());

        Assert.Throws<InvalidOperationException>(() => pool.Return(new Item()));
    }

    [Fact]
    public void Constructor_NonPositiveCapacity_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ObjectPool<Item>(0, () => new Item()));
    }
}
