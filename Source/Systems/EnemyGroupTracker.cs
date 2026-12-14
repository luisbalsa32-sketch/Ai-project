using System;
using System.Diagnostics;
using AIGame.Core;
using AIGame.Core.Enums;

namespace AIGame.Systems;

/// <summary>
/// Tracks spawned groups and their living members through the enemy death event. All groups are pre-allocated;
/// a group stops being tracked only when its last member dies.
/// </summary>
public sealed class EnemyGroupTracker
{
    private readonly EnemyGroup[] _groups;
    private int _trackedCount;
    private int _nextGroupId;

    /// <summary>Creates the tracker and subscribes to <paramref name="enemies"/>' death event.</summary>
    public EnemyGroupTracker(EnemySystem enemies, int capacity)
    {
        ArgumentNullException.ThrowIfNull(enemies);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        _groups = new EnemyGroup[capacity];
        for (int i = 0; i < capacity; i++)
        {
            _groups[i] = new EnemyGroup();
        }

        enemies.OnEnemyDied += HandleEnemyDied;
    }

    /// <summary>Groups with at least one living member.</summary>
    public int TrackedCount => _trackedCount;

    /// <summary>Groups that count toward the active-group limit.</summary>
    public int ActiveCount
    {
        get
        {
            int active = 0;
            for (int i = 0; i < _trackedCount; i++)
            {
                if (_groups[i].IsActive)
                {
                    active++;
                }
            }

            return active;
        }
    }

    /// <summary>Tracked group at <paramref name="index"/> (0..TrackedCount-1).</summary>
    public EnemyGroup GetTracked(int index) => _groups[index];

    /// <summary>
    /// Starts tracking a new group of <paramref name="size"/> living members and gives it the next id.
    /// Returns null if <paramref name="size"/> is not positive or no group slot is free.
    /// </summary>
    public EnemyGroup? CreateGroup(int size, PhaseId phase)
    {
        if (size <= 0 || _trackedCount == _groups.Length)
        {
            return null;
        }

        EnemyGroup group = _groups[_trackedCount];
        group.Start(_nextGroupId, size, phase);
        _nextGroupId++;
        _trackedCount++;
        return group;
    }

    /// <summary>Forgets every group and restarts the id counter at 0.</summary>
    public void Reset()
    {
        _trackedCount = 0;
        _nextGroupId = 0;
    }

    private void HandleEnemyDied(EnemyDiedArgs args)
    {
        if (args.GroupId == GameConfig.Spawning.NoGroup)
        {
            return;
        }

        int index = IndexOf(args.GroupId);
        if (index < 0)
        {
            return;
        }

        EnemyGroup group = _groups[index];
        bool wasActive = group.IsActive;
        group.RegisterDeath();

        if (group.AliveCount == 0)
        {
            Untrack(index);
        }
        else if (wasActive && !group.IsActive)
        {
            LogBecameInactive(group);
        }
    }

    private int IndexOf(int groupId)
    {
        for (int i = 0; i < _trackedCount; i++)
        {
            if (_groups[i].GroupId == groupId)
            {
                return i;
            }
        }

        return -1;
    }

    // Swap with the last tracked group; instances are swapped, never discarded.
    private void Untrack(int index)
    {
        int last = _trackedCount - 1;
        (_groups[index], _groups[last]) = (_groups[last], _groups[index]);
        _trackedCount--;
    }

    [Conditional("DEBUG")]
    private static void LogBecameInactive(EnemyGroup group) =>
        Debug.WriteLine(
            $"[Group] #{group.GroupId} inactive: {group.AliveCount}/{group.OriginalSize} alive (below {GameConfig.Spawning.InactiveGroupThreshold:P0})");
}
