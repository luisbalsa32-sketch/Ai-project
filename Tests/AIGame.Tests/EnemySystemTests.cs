using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class EnemySystemTests
{
    [Fact]
    public void Spawn_FailsGracefully_AtTheEnemyCap_AndLethoraStillFits()
    {
        var enemies = new EnemySystem(GameConfig.MaxEnemies);
        int regularCap = GameConfig.MaxEnemies - GameConfig.Enemies.ReservedBossSlots;
        for (int i = 0; i < regularCap; i++)
        {
            Assert.NotNull(enemies.Spawn(EnemyType.Orc, Element.Arcane, new Vector2(i, 0f)));
        }

        Assert.Equal(0, enemies.AvailableSlots);
        Assert.Null(enemies.Spawn(EnemyType.Dragon, Element.Fire, Vector2.Zero));

        Enemy? boss = enemies.SpawnBoss(Vector2.Zero);
        Assert.NotNull(boss);
        Assert.Equal(EnemyType.Lethora, boss.Type);
        Assert.Equal(GameConfig.Boss.Element, boss.Element);
        Assert.Equal(GameConfig.MaxEnemies, enemies.ActiveCount);
        Assert.Null(enemies.SpawnBoss(Vector2.Zero));
    }

    [Fact]
    public void Lethora_UsesBossStats_AndCannotBeSpawnedAsARegularEnemy()
    {
        var enemies = new EnemySystem(4);

        Enemy boss = enemies.SpawnBoss(Vector2.Zero)!;

        Assert.Equal(GameConfig.Boss.Stats, boss.Stats);
        Assert.Equal(30000f, boss.MaxHp);
        Assert.Throws<ArgumentException>(() => enemies.Spawn(EnemyType.Lethora, Element.Arcane, Vector2.Zero));
    }

    [Fact]
    public void KillAll_CanSpareLethora()
    {
        var enemies = new EnemySystem(8);
        Enemy boss = enemies.SpawnBoss(Vector2.Zero)!;
        enemies.Spawn(EnemyType.Orc, Element.Fire, Vector2.One);

        enemies.KillAll(includeBoss: false);

        Assert.True(boss.IsAlive);
        Assert.Equal(1, enemies.AliveCount);
    }

    [Fact]
    public void Spawn_UsesTypeStats_AndElementOnlyChangesElement()
    {
        var enemies = new EnemySystem(4);

        Enemy fire = enemies.Spawn(EnemyType.Demon, Element.Fire, Vector2.Zero)!;
        Enemy lightning = enemies.Spawn(EnemyType.Demon, Element.Lightning, Vector2.Zero)!;

        Assert.Equal(GameConfig.Enemies.GetStats(EnemyType.Demon), fire.Stats);
        Assert.Equal(fire.Stats, lightning.Stats);
        Assert.Equal(800f, fire.Hp);
        Assert.Equal(-1, fire.GroupId);
        Assert.Equal(Element.Lightning, lightning.Element);
    }

    [Fact]
    public void Death_RaisesEventOnce_AndEnemyIsRemovedOnlyAtEndOfFrame()
    {
        var enemies = new EnemySystem(4);
        var deaths = new List<EnemyDiedArgs>();
        enemies.OnEnemyDied += deaths.Add;
        Enemy orc = enemies.Spawn(EnemyType.Orc, Element.Fire, new Vector2(5f, 6f), groupId: 3)!;

        orc.TakeDamage(250f);
        Assert.Empty(deaths);

        orc.TakeDamage(100f);
        orc.TakeDamage(100f);

        Assert.Single(deaths);
        Assert.Equal(new EnemyDiedArgs(EnemyType.Orc, Element.Fire, new Vector2(5f, 6f), 3), deaths[0]);
        Assert.False(orc.IsAlive);
        Assert.Equal(1, enemies.ActiveCount);

        Assert.Equal(1, enemies.RemoveDead());
        Assert.Equal(0, enemies.ActiveCount);
    }

    [Fact]
    public void Clear_ReturnsEveryEnemy_SoTheFullCapCanSpawnAgain()
    {
        var enemies = new EnemySystem(10);
        int regularCap = 10 - GameConfig.Enemies.ReservedBossSlots;
        for (int i = 0; i < regularCap; i++)
        {
            enemies.Spawn(EnemyType.Orc, Element.Arcane, Vector2.Zero);
        }

        enemies.SpawnBoss(Vector2.Zero);
        enemies.GetActive(0).TakeDamage(1000f);
        enemies.Clear();

        Assert.Equal(0, enemies.ActiveCount);
        Assert.Equal(regularCap, enemies.AvailableSlots);
        for (int i = 0; i < regularCap; i++)
        {
            Enemy enemy = enemies.Spawn(EnemyType.Dragon, Element.Fire, Vector2.Zero)!;
            Assert.True(enemy.IsAlive);
            Assert.Equal(2500f, enemy.Hp);
        }
    }

    [Fact]
    public void PlayerProjectile_HitsEnemiesWithElementMultiplier_AndPiercesTen()
    {
        var (collision, grid) = TestFactory.CreateCollision();
        var projectiles = new ProjectileSystem(collision, 8);
        var enemies = new EnemySystem(20);
        var row = new Enemy[12];
        for (int i = 0; i < row.Length; i++)
        {
            row[i] = enemies.Spawn(EnemyType.Dragon, Element.Arcane, new Vector2(60f + (i * 30f), 0f))!;
        }

        enemies.RegisterColliders(grid);
        projectiles.SpawnPlayerProjectile(Vector2.Zero, Vector2.UnitX, 100f, Element.Fire);
        for (int i = 0; i < 120; i++)
        {
            projectiles.Update(1f / 60f);
        }

        // Fire -> Arcane is x1.5.
        for (int i = 0; i < 10; i++)
        {
            Assert.Equal(2500f - 150f, row[i].Hp);
        }

        Assert.Equal(2500f, row[10].Hp);
        Assert.Equal(2500f, row[11].Hp);
    }

    [Fact]
    public void Separation_PushesStackedEnemiesApart()
    {
        var (collision, grid) = TestFactory.CreateCollision();
        var enemies = new EnemySystem(10);
        for (int i = 0; i < 10; i++)
        {
            enemies.Spawn(EnemyType.Orc, Element.Arcane, Vector2.Zero);
        }

        for (int frame = 0; frame < 120; frame++)
        {
            grid.Clear();
            enemies.RegisterColliders(grid);
            collision.SeparateEnemies(enemies, 1f / 60f);
        }

        for (int i = 0; i < enemies.ActiveCount; i++)
        {
            for (int j = i + 1; j < enemies.ActiveCount; j++)
            {
                float distance = Vector2.Distance(enemies.GetActive(i).Position, enemies.GetActive(j).Position);
                Assert.True(distance > 1f, $"Enemies {i} and {j} are still stacked ({distance}).");
            }
        }
    }
}
