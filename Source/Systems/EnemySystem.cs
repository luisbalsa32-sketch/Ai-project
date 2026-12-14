using System;
using AIGame.AI;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>
/// Owns the enemy pool, the active list and one instance of each behavior. Enemies that die during a frame stay in
/// the active list (ignored, since they are not alive) until <see cref="RemoveDead"/> runs at the end of the frame.
/// </summary>
public sealed class EnemySystem
{
    private readonly ObjectPool<Enemy> _pool;
    private readonly Enemy?[] _active;
    private readonly IEnemyBehavior[] _behaviorsByType;
    private int _activeCount;

    /// <summary>Creates the system with a pre-warmed pool. <paramref name="capacity"/> is also the alive-enemy cap.</summary>
    public EnemySystem(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        Action<Enemy> onKilled = HandleKilled;
        int nextId = 0;
        _pool = new ObjectPool<Enemy>(capacity, () => new Enemy(nextId++, onKilled), enemy => enemy.Reset());
        _active = new Enemy?[capacity];

        // Indexed by EnemyType.
        _behaviorsByType = new IEnemyBehavior[]
        {
            new MeleeChaseBehavior(),
            new MeleeRangedBehavior(),
            new RangedKeepDistanceBehavior(),
        };
    }

    /// <summary>Raised the moment an enemy's HP reaches zero (once per enemy).</summary>
    public event Action<EnemyDiedArgs>? OnEnemyDied;

    /// <summary>Enemies in the active list, including ones that died this frame and are not removed yet.</summary>
    public int ActiveCount => _activeCount;

    /// <summary>Living enemies (debug spawns included). Drops the moment an enemy dies.</summary>
    public int AliveCount { get; private set; }

    /// <summary>Maximum number of enemies at once.</summary>
    public int Capacity => _pool.Capacity;

    /// <summary>How many more enemies can be spawned right now without exceeding the cap.</summary>
    public int AvailableSlots => _pool.AvailableCount;

    /// <summary>Active enemy at <paramref name="index"/> (0..ActiveCount-1).</summary>
    public Enemy GetActive(int index) => _active[index]!;

    /// <summary>Spawns an enemy. Returns null (and spawns nothing) when the enemy cap is reached.</summary>
    public Enemy? Spawn(EnemyType type, Element element, Vector2 position, int groupId = GameConfig.Spawning.NoGroup)
    {
        Enemy? enemy = _pool.Get();
        if (enemy is null)
        {
            return null;
        }

        enemy.Spawn(type, element, position, GameConfig.Enemies.GetStats(type), groupId);
        _active[_activeCount] = enemy;
        _activeCount++;
        AliveCount++;
        return enemy;
    }

    /// <summary>Kills every living enemy through the normal death path, so death events fire (debug tool).</summary>
    public void KillAll()
    {
        for (int i = 0; i < _activeCount; i++)
        {
            Enemy enemy = _active[i]!;
            if (enemy.IsAlive)
            {
                enemy.TakeDamage(enemy.Hp);
            }
        }
    }

    /// <summary>Runs the timers and the AI of every living enemy.</summary>
    public void Update(Player player, IEnemyAttackContext attacks, float deltaTime)
    {
        for (int i = 0; i < _activeCount; i++)
        {
            Enemy enemy = _active[i]!;
            if (!enemy.IsAlive)
            {
                continue;
            }

            enemy.UpdateTimers(deltaTime);
            _behaviorsByType[(int)enemy.Type].Update(enemy, player, attacks, deltaTime);
        }
    }

    /// <summary>Inserts every living enemy into the broad-phase grid.</summary>
    public void RegisterColliders(SpatialHashGrid grid)
    {
        for (int i = 0; i < _activeCount; i++)
        {
            Enemy enemy = _active[i]!;
            if (enemy.IsAlive)
            {
                grid.Insert(enemy);
            }
        }
    }

    /// <summary>Returns dead enemies to the pool. Call once at the end of the frame. Returns how many were removed.</summary>
    public int RemoveDead()
    {
        int removed = 0;

        // Backwards, so swap-removal only moves enemies that were already checked.
        for (int i = _activeCount - 1; i >= 0; i--)
        {
            if (!_active[i]!.IsAlive)
            {
                RemoveAt(i);
                removed++;
            }
        }

        return removed;
    }

    /// <summary>Returns every enemy to the pool without raising death events.</summary>
    public void Clear()
    {
        for (int i = _activeCount - 1; i >= 0; i--)
        {
            RemoveAt(i);
        }

        AliveCount = 0;
    }

    private void HandleKilled(Enemy enemy)
    {
        AliveCount--;
        OnEnemyDied?.Invoke(new EnemyDiedArgs(enemy.Type, enemy.Element, enemy.Position, enemy.GroupId));
    }

    private void RemoveAt(int index)
    {
        Enemy enemy = _active[index]!;
        _activeCount--;
        _active[index] = _active[_activeCount];
        _active[_activeCount] = null;
        _pool.Return(enemy);
    }
}
