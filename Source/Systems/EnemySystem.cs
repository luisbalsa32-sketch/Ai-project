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

    // Lethora instances in the active list (dead ones included until RemoveDead), for the reserved slot.
    private int _activeBossCount;

    /// <summary>Creates the system with a pre-warmed pool. <paramref name="capacity"/> is also the alive-enemy cap.</summary>
    public EnemySystem(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

        Action<Enemy> onKilled = HandleKilled;
        int nextId = 0;
        _pool = new ObjectPool<Enemy>(capacity, () => new Enemy(nextId++, onKilled), enemy => enemy.Reset());
        _active = new Enemy?[capacity];

        // Indexed by EnemyType. Dragon and Lethora share one ranged keep-distance instance; their stats differ.
        var rangedKeepDistance = new RangedKeepDistanceBehavior();
        _behaviorsByType = new IEnemyBehavior[]
        {
            new MeleeChaseBehavior(),
            new MeleeRangedBehavior(),
            rangedKeepDistance,
            rangedKeepDistance,
        };
    }

    /// <summary>Raised the moment an enemy's HP reaches zero (once per enemy).</summary>
    public event Action<EnemyDiedArgs>? OnEnemyDied;

    /// <summary>Enemies in the active list, including ones that died this frame and are not removed yet.</summary>
    public int ActiveCount => _activeCount;

    /// <summary>Living enemies (debug spawns included). Drops the moment an enemy dies.</summary>
    public int AliveCount { get; private set; }

    /// <summary>Maximum number of enemies at once, Lethora included.</summary>
    public int Capacity => _pool.Capacity;

    /// <summary>
    /// How many more regular enemies can be spawned right now. Regular enemies may fill the cap minus the slots
    /// reserved for Lethora, so she can always spawn.
    /// </summary>
    public int AvailableSlots =>
        Math.Max(0, Math.Min(_pool.AvailableCount, Capacity - GameConfig.Enemies.ReservedBossSlots - (_activeCount - _activeBossCount)));

    /// <summary>Active enemy at <paramref name="index"/> (0..ActiveCount-1).</summary>
    public Enemy GetActive(int index) => _active[index]!;

    /// <summary>Spawns a regular enemy. Returns null (and spawns nothing) when no regular slot is free.</summary>
    public Enemy? Spawn(EnemyType type, Element element, Vector2 position, int groupId = GameConfig.Spawning.NoGroup)
    {
        if (type == EnemyType.Lethora)
        {
            throw new ArgumentException("Lethora is spawned with SpawnBoss.", nameof(type));
        }

        return AvailableSlots > 0 ? Activate(type, element, position, groupId) : null;
    }

    /// <summary>Spawns Lethora (her element comes from GameConfig.Boss). Uses the reserved slot, so it only fails if
    /// the whole pool is in use.</summary>
    public Enemy? SpawnBoss(Vector2 position) =>
        _pool.AvailableCount > 0
            ? Activate(EnemyType.Lethora, GameConfig.Boss.Element, position, GameConfig.Spawning.NoGroup)
            : null;

    /// <summary>
    /// Kills every living enemy through the normal death path, so death events fire (debug tool).
    /// With <paramref name="includeBoss"/> false, Lethora is spared.
    /// </summary>
    public void KillAll(bool includeBoss = true)
    {
        for (int i = 0; i < _activeCount; i++)
        {
            Enemy enemy = _active[i]!;
            if (enemy.IsAlive && (includeBoss || enemy.Type != EnemyType.Lethora))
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

            // A summoned enemy waits out its grace window: no movement, no attack (it can still be hit).
            if (!enemy.IsInSummonGrace)
            {
                _behaviorsByType[(int)enemy.Type].Update(enemy, player, attacks, deltaTime);
            }

            enemy.FacingLeft = FacingRules.ResolveFacingLeft(
                enemy.FacingLeft, player.Position.X - enemy.Position.X, GameConfig.Sprites.EnemyFacingDeadZone);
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

    private Enemy? Activate(EnemyType type, Element element, Vector2 position, int groupId)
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
        if (type == EnemyType.Lethora)
        {
            _activeBossCount++;
        }

        return enemy;
    }

    private void HandleKilled(Enemy enemy)
    {
        AliveCount--;
        OnEnemyDied?.Invoke(new EnemyDiedArgs(enemy.Type, enemy.Element, enemy.Position, enemy.GroupId, enemy.FacingLeft));
    }

    private void RemoveAt(int index)
    {
        Enemy enemy = _active[index]!;
        if (enemy.Type == EnemyType.Lethora)
        {
            _activeBossCount--;
        }

        _activeCount--;
        _active[index] = _active[_activeCount];
        _active[_activeCount] = null;
        _pool.Return(enemy);
    }
}
