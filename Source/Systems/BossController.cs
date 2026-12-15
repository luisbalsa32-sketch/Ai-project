using System;
using System.Diagnostics;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Rendering.Animation;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>
/// Runs the Lethora encounter. When the boss phase starts she enters just outside the view and summons her first
/// group. Every group (the first included) appears in a ring around her current position at the moment of the summon.
/// She keeps one summoned group at a time: once every member of it is dead a summon timer starts, and when it ends
/// the next group spawns. Her death stops summoning for good and spawns her guaranteed drop.
/// The timer only advances through <see cref="Update"/>, so it freezes while the game is paused.
/// </summary>
public sealed class BossController
{
    private const string LogTag = "BossGroup";

    private readonly PhaseManager _phases;
    private readonly EnemySystem _enemies;
    private readonly GroupSpawner _spawner;
    private readonly DropSystem _drops;

    private bool _encounterPending;
    private bool _summonPending;
    private bool _summonTimerRunning;
    private float _summonTimeRemaining;
    private int _currentGroupId;
    private float _auraBoostRemaining;

    /// <summary>Creates the controller and subscribes to the boss phase start and to enemy deaths.</summary>
    public BossController(PhaseManager phases, EnemySystem enemies, GroupSpawner spawner, DropSystem drops)
    {
        ArgumentNullException.ThrowIfNull(phases);
        ArgumentNullException.ThrowIfNull(enemies);
        ArgumentNullException.ThrowIfNull(spawner);
        ArgumentNullException.ThrowIfNull(drops);

        _phases = phases;
        _enemies = enemies;
        _spawner = spawner;
        _drops = drops;
        _phases.OnBossPhaseStarted += HandleBossPhaseStarted;
        _enemies.OnEnemyDied += HandleEnemyDied;
        Reset();
    }

    /// <summary>Raised once when Lethora dies, after her guaranteed drop has spawned.</summary>
    public event Action? OnBossDefeated;

    /// <summary>Raised for each member of a summoned group, with its spawn position (summon effects).</summary>
    public event Action<Vector2>? OnEnemySummoned;

    /// <summary>Lethora while she is alive; null before she spawns and after she dies.</summary>
    public Enemy? Boss { get; private set; }

    public bool IsBossAlive => Boss is not null;

    /// <summary>True once Lethora has died in this run (Victory still needs the field to be clear).</summary>
    public bool IsBossDefeated { get; private set; }

    public float BossHp => Boss?.Hp ?? 0f;

    public float BossMaxHp => GameConfig.Boss.Stats.MaxHp;

    /// <summary>Living members of the current summoned group (0 when none is alive).</summary>
    public int CurrentGroupAlive { get; private set; }

    /// <summary>Members the current (or last) summoned group spawned with.</summary>
    public int CurrentGroupOriginalSize { get; private set; }

    /// <summary>Seconds until the next summon, or null when the summon timer is not counting.</summary>
    public float? SummonTimeRemaining => _summonTimerRunning ? _summonTimeRemaining : null;

    /// <summary>Groups Lethora has summoned in this run (the first one included).</summary>
    public int GroupsSummoned { get; private set; }

    /// <summary>Strength of the aura pulse after a summon: 1 right after it, fading to 0. Visual only.</summary>
    public float AuraBoost => GameConfig.Boss.SummonAuraBoostDuration > 0f
        ? Math.Clamp(_auraBoostRemaining / GameConfig.Boss.SummonAuraBoostDuration, 0f, 1f)
        : 0f;

    /// <summary>Forgets the encounter (new run). Raises no events.</summary>
    public void Reset()
    {
        Boss = null;
        IsBossDefeated = false;
        _encounterPending = false;
        _summonPending = false;
        _summonTimerRunning = false;
        _summonTimeRemaining = 0f;
        _currentGroupId = GameConfig.Spawning.NoGroup;
        CurrentGroupAlive = 0;
        CurrentGroupOriginalSize = 0;
        GroupsSummoned = 0;
        _auraBoostRemaining = 0f;
    }

    /// <summary>Starts the encounter if it is due, runs the summon timer and summons the next group when allowed.</summary>
    /// <param name="deltaTime">Frame time in seconds.</param>
    /// <param name="visibleWorld">World rectangle currently on screen; Lethora enters just outside it.</param>
    /// <param name="playerPosition">Summoned members are kept away from the player.</param>
    public void Update(float deltaTime, Rectangle visibleWorld, Vector2 playerPosition)
    {
        _auraBoostRemaining = MathF.Max(0f, _auraBoostRemaining - deltaTime);

        if (_encounterPending)
        {
            TryStartEncounter(visibleWorld);
        }

        if (!IsBossAlive)
        {
            return;
        }

        if (_summonTimerRunning)
        {
            _summonTimeRemaining -= deltaTime;
            if (_summonTimeRemaining <= 0f)
            {
                _summonTimerRunning = false;
                _summonTimeRemaining = 0f;
                _summonPending = true;
            }
        }

        // If the enemy cap leaves no room, retry every frame until at least one enemy fits.
        if (_summonPending)
        {
            TrySummonGroup(playerPosition);
        }
    }

    private void HandleBossPhaseStarted() => _encounterPending = true;

    private void TryStartEncounter(Rectangle visibleWorld)
    {
        Enemy? boss = _enemies.SpawnBoss(_spawner.PickClusterCenter(visibleWorld));
        if (boss is null)
        {
            return;
        }

        _encounterPending = false;
        Boss = boss;
        LogBossSpawned(boss);
        _summonPending = true;
    }

    // Her position is read now, at the moment of the summon, so the group appears around where she is.
    private void TrySummonGroup(Vector2 playerPosition)
    {
        Enemy boss = Boss!;
        int size = GameConfig.Spawning.GetGroupSize(_phases.CurrentIntensity);
        EnemyGroup? group = _spawner.SpawnSummonedGroup(
            _phases.CurrentDefinition, _phases.CurrentPhase, size, boss.Position, playerPosition, LogTag);
        if (group is null)
        {
            return;
        }

        boss.Animator.Trigger(AnimationClips.Lethora, AttackKind.Ranged);
        _auraBoostRemaining = GameConfig.Boss.SummonAuraBoostDuration;
        ReadOnlySpan<Vector2> positions = _spawner.LastSummonPositions;
        for (int i = 0; i < positions.Length; i++)
        {
            OnEnemySummoned?.Invoke(positions[i]);
        }

        _summonPending = false;
        _currentGroupId = group.GroupId;
        CurrentGroupAlive = group.OriginalSize;
        CurrentGroupOriginalSize = group.OriginalSize;
        GroupsSummoned++;
    }

    private void HandleEnemyDied(EnemyDiedArgs args)
    {
        if (args.Type == EnemyType.Lethora)
        {
            HandleBossDied(args.Position);
            return;
        }

        if (args.GroupId == GameConfig.Spawning.NoGroup || args.GroupId != _currentGroupId)
        {
            return;
        }

        CurrentGroupAlive--;
        if (CurrentGroupAlive > 0)
        {
            return;
        }

        _currentGroupId = GameConfig.Spawning.NoGroup;
        if (IsBossAlive)
        {
            _summonTimerRunning = true;
            _summonTimeRemaining = GameConfig.Boss.SummonDelay;
            LogSummonTimerStarted(args.GroupId);
        }
    }

    // Summoning stops for good: a running timer is cancelled and no group is ever summoned again.
    private void HandleBossDied(Vector2 position)
    {
        if (Boss is null)
        {
            return;
        }

        Boss = null;
        IsBossDefeated = true;
        _summonPending = false;
        _summonTimerRunning = false;
        _summonTimeRemaining = 0f;
        LogBossDied(position);

        _drops.SpawnGuaranteedDrop(position);
        LogGuaranteedDrop(position);
        OnBossDefeated?.Invoke();
    }

    [Conditional("DEBUG")]
    private static void LogBossSpawned(Enemy boss) =>
        DebugLog.Write($"[Boss] Lethora spawned at {boss.Position}: {boss.MaxHp} HP, element {boss.Element}");

    [Conditional("DEBUG")]
    private static void LogSummonTimerStarted(int groupId) =>
        DebugLog.Write($"[Boss] group #{groupId} fully dead: next summon in {GameConfig.Boss.SummonDelay} s");

    [Conditional("DEBUG")]
    private void LogBossDied(Vector2 position) =>
        DebugLog.Write($"[Boss] Lethora died at {position} after {GroupsSummoned} groups: summoning stopped");

    [Conditional("DEBUG")]
    private static void LogGuaranteedDrop(Vector2 position) =>
        DebugLog.Write($"[Boss] guaranteed drop spawned at {position}");
}
