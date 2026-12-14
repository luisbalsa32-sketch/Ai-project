using System;
using AIGame.Core;
using AIGame.Core.Enums;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>
/// Spawns enemy groups during the normal phases: the first group as soon as a phase starts, then one every group
/// interval while fewer than the maximum number of groups are active. Disabled in the boss phase, where only
/// BossController summons. Placement and group creation are done by the shared <see cref="GroupSpawner"/>.
/// </summary>
public sealed class SpawnDirector
{
    private const string LogTag = "Group";

    private readonly PhaseManager _phases;
    private readonly EnemyGroupTracker _groups;
    private readonly GroupSpawner _spawner;

    private float _timeSinceLastGroup;
    private bool _firstGroupPending;

    /// <summary>Creates the director. It restarts its interval whenever the phase changes.</summary>
    public SpawnDirector(PhaseManager phases, EnemyGroupTracker groups, GroupSpawner spawner)
    {
        ArgumentNullException.ThrowIfNull(phases);
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(spawner);

        _phases = phases;
        _groups = groups;
        _spawner = spawner;
        _phases.OnPhaseChanged += HandlePhaseChanged;
        Reset();
    }

    /// <summary>Size of the next group before the enemy cap is applied: round(BaseGroupSize * intensity).</summary>
    public int CurrentGroupSize => GameConfig.Spawning.GetGroupSize(_phases.CurrentIntensity);

    /// <summary>Seconds since the last group spawned in this phase.</summary>
    public float TimeSinceLastGroup => _timeSinceLastGroup;

    /// <summary>Makes the next group spawn immediately (start of a run).</summary>
    public void Reset()
    {
        _timeSinceLastGroup = 0f;
        _firstGroupPending = true;
    }

    /// <summary>Spawns a group if one is due and allowed. Returns true if a group spawned.</summary>
    /// <param name="deltaTime">Frame time in seconds.</param>
    /// <param name="visibleWorld">World rectangle currently on screen; groups spawn outside it.</param>
    public bool Update(float deltaTime, Rectangle visibleWorld)
    {
        if (!_phases.IsSpawningAllowed)
        {
            return false;
        }

        _timeSinceLastGroup += deltaTime;
        bool intervalElapsed = _firstGroupPending || _timeSinceLastGroup >= _phases.CurrentDefinition.GroupInterval;

        // If the limit blocks a due group, keep waiting and spawn as soon as a slot frees up.
        if (!intervalElapsed || _groups.ActiveCount >= GameConfig.Spawning.MaxActiveGroups)
        {
            return false;
        }

        EnemyGroup? group = _spawner.SpawnGroup(
            _phases.CurrentDefinition, _phases.CurrentPhase, CurrentGroupSize, visibleWorld, LogTag);
        if (group is null)
        {
            return false;
        }

        _timeSinceLastGroup = 0f;
        _firstGroupPending = false;
        return true;
    }

    private void HandlePhaseChanged(PhaseId oldPhase, PhaseId newPhase) => Reset();
}
