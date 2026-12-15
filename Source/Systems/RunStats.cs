using System;
using AIGame.Core;
using AIGame.Core.Enums;

namespace AIGame.Systems;

/// <summary>
/// Statistics of the current run for the Game Over and Victory screens. Collected through events; the time only
/// advances through <see cref="Update"/>, which the Playing state calls, so it is frozen while paused.
/// </summary>
public sealed class RunStats
{
    private readonly BossController _boss;

    /// <summary>Creates the stats and subscribes to the events they are collected from.</summary>
    public RunStats(PhaseManager phases, EnemySystem enemies, PowerUpSystem powerUps, BossController boss)
    {
        ArgumentNullException.ThrowIfNull(phases);
        ArgumentNullException.ThrowIfNull(enemies);
        ArgumentNullException.ThrowIfNull(powerUps);
        ArgumentNullException.ThrowIfNull(boss);

        _boss = boss;
        phases.OnPhaseChanged += HandlePhaseChanged;
        enemies.OnEnemyDied += HandleEnemyDied;
        powerUps.OnStackAdded += HandleStackAdded;
        Reset();
    }

    /// <summary>Seconds spent in the Playing state this run.</summary>
    public float TimeSurvived { get; private set; }

    public PhaseId PhaseReached { get; private set; }

    /// <summary>Enemies killed this run, Lethora included.</summary>
    public int EnemiesKilled { get; private set; }

    /// <summary>Groups Lethora summoned this run.</summary>
    public int BossWavesSummoned => _boss.GroupsSummoned;

    /// <summary>Highest stack count any timed power-up reached this run.</summary>
    public int HighestStack { get; private set; }

    /// <summary>Back to zero for a new run.</summary>
    public void Reset()
    {
        TimeSurvived = 0f;
        PhaseReached = PhaseId.Phase1;
        EnemiesKilled = 0;
        HighestStack = 0;
    }

    /// <summary>Adds Playing time.</summary>
    public void Update(float deltaTime) => TimeSurvived += deltaTime;

    private void HandlePhaseChanged(PhaseId oldPhase, PhaseId newPhase) => PhaseReached = newPhase;

    private void HandleEnemyDied(EnemyDiedArgs args) => EnemiesKilled++;

    private void HandleStackAdded(PowerUpType type, int stackCount) => HighestStack = Math.Max(HighestStack, stackCount);
}
