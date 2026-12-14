#if DEBUG
using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;

namespace AIGame.Systems.DevTools;

/// <summary>
/// Debug-only: shows phase, state, time left, intensity, groups, enemies alive, group size, element, power-up stacks
/// pickups on the ground and, during the boss fight, boss HP, boss group, summon timer and groups summoned in the
/// window title,
/// refreshed at most a few times per second. Allocating the title string is accepted in Debug builds only.
/// </summary>
public sealed class DebugPhaseInfo
{
    private readonly Action<string> _setWindowTitle;
    private readonly PhaseManager _phases;
    private readonly SpawnDirector _director;
    private readonly EnemyGroupTracker _groups;
    private readonly EnemySystem _enemies;
    private readonly Player _player;
    private readonly PowerUpSystem _powerUps;
    private readonly PickupSystem _pickups;
    private readonly BossController _boss;
    private float _timeUntilRefresh;

    /// <summary>Creates the reporter.</summary>
    public DebugPhaseInfo(
        Action<string> setWindowTitle,
        PhaseManager phases,
        SpawnDirector director,
        EnemyGroupTracker groups,
        EnemySystem enemies,
        Player player,
        PowerUpSystem powerUps,
        PickupSystem pickups,
        BossController boss)
    {
        ArgumentNullException.ThrowIfNull(setWindowTitle);
        _setWindowTitle = setWindowTitle;
        _phases = phases;
        _director = director;
        _groups = groups;
        _enemies = enemies;
        _player = player;
        _powerUps = powerUps;
        _pickups = pickups;
        _boss = boss;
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
            $"enemies {_enemies.AliveCount} | group size {_director.CurrentGroupSize} | element {_player.Element} | " +
            $"stacks FR{Stacks(PowerUpType.FireRate)} DMG{Stacks(PowerUpType.Damage)} XP{Stacks(PowerUpType.ExtraProjectile)} " +
            $"CL{Stacks(PowerUpType.Clone)} RG{Stacks(PowerUpType.Regeneration)} | pickups {_pickups.ActiveCount}" +
            BossText());
    }

    private int Stacks(PowerUpType type) => _powerUps.GetStackCount(type);

    private string BossText()
    {
        if (!_boss.IsBossAlive && !_boss.IsBossDefeated)
        {
            return string.Empty;
        }

        string hp = _boss.IsBossAlive ? $"{_boss.BossHp:0}/{_boss.BossMaxHp:0}" : "dead";
        string timer = _boss.SummonTimeRemaining is float remaining ? $"{remaining:0.0}s" : "-";
        return $" | boss {hp} | boss group {_boss.CurrentGroupAlive}/{_boss.CurrentGroupOriginalSize} | " +
               $"summon {timer} | summoned {_boss.GroupsSummoned}";
    }

    /// <summary>Makes the next update refresh the title at once (new run).</summary>
    public void Reset() => _timeUntilRefresh = 0f;
}
#endif
