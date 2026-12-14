#if DEBUG
using System;
using AIGame.Core;

namespace AIGame.Systems.DevTools;

/// <summary>
/// Debug-only: shows phase, state, time left, intensity, groups, enemies alive and group size in the window title,
/// refreshed at most a few times per second. Allocating the title string is accepted in Debug builds only.
/// </summary>
public sealed class DebugPhaseInfo
{
    private readonly Action<string> _setWindowTitle;
    private readonly PhaseManager _phases;
    private readonly SpawnDirector _director;
    private readonly EnemyGroupTracker _groups;
    private readonly EnemySystem _enemies;
    private float _timeUntilRefresh;

    /// <summary>Creates the reporter.</summary>
    public DebugPhaseInfo(
        Action<string> setWindowTitle, PhaseManager phases, SpawnDirector director, EnemyGroupTracker groups, EnemySystem enemies)
    {
        ArgumentNullException.ThrowIfNull(setWindowTitle);
        _setWindowTitle = setWindowTitle;
        _phases = phases;
        _director = director;
        _groups = groups;
        _enemies = enemies;
    }

    /// <summary>Refreshes the title when the refresh interval has passed.</summary>
    public void Update(float deltaTime)
    {
        _timeUntilRefresh -= deltaTime;
        if (_timeUntilRefresh > 0f)
        {
            return;
        }

        _timeUntilRefresh = GameConfig.DebugPhaseInfo.TitleRefreshInterval;
        _setWindowTitle(
            $"{GameConfig.UI.TitleText} | {_phases.CurrentPhase} {_phases.State} | left {_phases.TimeRemaining:0.0}s | " +
            $"intensity {_phases.CurrentIntensity:0.0} | groups {_groups.ActiveCount} active / {_groups.TrackedCount} tracked | " +
            $"enemies {_enemies.AliveCount} | group size {_director.CurrentGroupSize}");
    }

    /// <summary>Makes the next update refresh the title at once (new run).</summary>
    public void Reset() => _timeUntilRefresh = 0f;
}
#endif
