using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class EnemyGroupTrackerTests
{
    private static (EnemySystem Enemies, EnemyGroupTracker Groups) Create()
    {
        var enemies = new EnemySystem(GameConfig.MaxEnemies);
        return (enemies, new EnemyGroupTracker(enemies, GameConfig.Spawning.MaxTrackedGroups));
    }

    private static EnemyGroup SpawnGroup(EnemySystem enemies, EnemyGroupTracker groups, int size)
    {
        EnemyGroup group = groups.CreateGroup(size, PhaseId.Phase1)!;
        for (int i = 0; i < size; i++)
        {
            enemies.Spawn(EnemyType.Orc, Element.Arcane, Vector2.Zero, group.GroupId);
        }

        return group;
    }

    private static void KillMembers(EnemySystem enemies, int groupId, int count)
    {
        for (int i = 0; i < enemies.ActiveCount && count > 0; i++)
        {
            var enemy = enemies.GetActive(i);
            if (enemy.IsAlive && enemy.GroupId == groupId)
            {
                enemy.TakeDamage(enemy.Hp);
                count--;
            }
        }

        enemies.RemoveDead();
    }

    [Fact]
    public void GroupOfFive_StaysActive_UntilAllMembersAreDead()
    {
        var (enemies, groups) = Create();
        EnemyGroup group = SpawnGroup(enemies, groups, 5);

        KillMembers(enemies, group.GroupId, 4);
        Assert.True(group.IsActive);
        Assert.Equal(1, groups.ActiveCount);

        KillMembers(enemies, group.GroupId, 1);
        Assert.Equal(0, groups.TrackedCount);
        Assert.Equal(0, groups.ActiveCount);
    }

    [Fact]
    public void GroupOfTwelve_BecomesInactive_WithOneSurvivor_ButStaysTracked()
    {
        var (enemies, groups) = Create();
        EnemyGroup group = SpawnGroup(enemies, groups, 12);

        KillMembers(enemies, group.GroupId, 10);
        Assert.True(group.IsActive);

        KillMembers(enemies, group.GroupId, 1);
        Assert.False(group.IsActive);
        Assert.Equal(0, groups.ActiveCount);
        Assert.Equal(1, groups.TrackedCount);
        Assert.Equal(1, enemies.AliveCount);
    }

    [Fact]
    public void GroupIds_Increment_AndResetRestartsThem()
    {
        var (_, groups) = Create();

        Assert.Equal(0, groups.CreateGroup(3, PhaseId.Phase1)!.GroupId);
        Assert.Equal(1, groups.CreateGroup(3, PhaseId.Phase1)!.GroupId);

        groups.Reset();

        Assert.Equal(0, groups.TrackedCount);
        Assert.Equal(0, groups.CreateGroup(3, PhaseId.Phase1)!.GroupId);
    }

    [Fact]
    public void DebugSpawns_AreIgnoredByGroups_ButCountAsAlive()
    {
        var (enemies, groups) = Create();
        EnemyGroup group = SpawnGroup(enemies, groups, 5);
        enemies.Spawn(EnemyType.Dragon, Element.Fire, Vector2.Zero);

        KillMembers(enemies, GameConfig.Spawning.NoGroup, 1);

        Assert.Equal(5, group.AliveCount);
        Assert.Equal(5, enemies.AliveCount);
    }

    [Fact]
    public void KillAll_GoesThroughTheDeathEvent()
    {
        var (enemies, groups) = Create();
        SpawnGroup(enemies, groups, 5);
        SpawnGroup(enemies, groups, 7);

        enemies.KillAll();

        Assert.Equal(0, enemies.AliveCount);
        Assert.Equal(0, groups.TrackedCount);
    }
}
