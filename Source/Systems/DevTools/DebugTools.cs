#if DEBUG
using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Input;
using AIGame.Rendering;
using AIGame.UI;
using AIGame.UI.DevTools;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Systems.DevTools;

/// <summary>
/// Every Debug-build tool in one place, so the gameplay classes stay clean: the debug keys (forced end screens, HUD
/// and overlay toggles, verbose log, phase skip, kill all, jump to boss, boss damage), the enemy spawner, the
/// power-up tools, the P stress test, the window-title phase info and the F12 overlay. The whole class is compiled
/// only in Debug builds.
/// </summary>
public sealed class DebugTools
{
    private readonly GameStateMachine _stateMachine;
    private readonly InputManager _input;
    private readonly Player _player;
    private readonly PhaseManager _phases;
    private readonly EnemySystem _enemies;
    private readonly BossController _boss;
    private readonly DebugEnemySpawner _spawner;
    private readonly DebugPowerUpTools _powerUpTools;
    private readonly DebugPhaseInfo _phaseInfo;
    private readonly DebugOverlay _overlay;
    private readonly DebugStressTest _stress;
    private readonly DebugColliderOverlay _colliders;
    private readonly DebugAnimatorLabels _animatorLabels;
    private readonly DebugCloneDirections _cloneDirections;
    private readonly DebugSummonOverlay _summonOverlay;
    private int _timeScaleIndex;

    /// <summary>Creates the tools over the run's systems (created once by PlayingState).</summary>
    public DebugTools(
        GameStateMachine stateMachine,
        InputManager input,
        BitmapFont font,
        Texture2D pixel,
        Random random,
        Action<string> setWindowTitle,
        Player player,
        CloneSystem clones,
        PhaseManager phases,
        SpawnDirector spawnDirector,
        EnemyGroupTracker groups,
        EnemySystem enemies,
        ProjectileSystem projectiles,
        EnemyProjectileSystem enemyProjectiles,
        PowerUpSystem powerUps,
        PickupSystem pickups,
        DropSystem drops,
        BossController boss,
        SpriteLoadReport spriteReport)
    {
        _stateMachine = stateMachine;
        _input = input;
        _player = player;
        _phases = phases;
        _enemies = enemies;
        _boss = boss;
        _spawner = new DebugEnemySpawner(enemies, random);
        _powerUpTools = new DebugPowerUpTools(powerUps, pickups, drops);
        _phaseInfo = new DebugPhaseInfo(setWindowTitle, phases, spawnDirector, groups, enemies, player, powerUps, pickups, boss);
        _overlay = new DebugOverlay(font, phases, enemies, projectiles, enemyProjectiles, pickups, groups, spriteReport);
        _stress = new DebugStressTest(enemies, powerUps, random);
        _colliders = new DebugColliderOverlay(pixel, player, enemies);
        _animatorLabels = new DebugAnimatorLabels(font, enemies);
        _cloneDirections = new DebugCloneDirections(pixel, font, player, clones);
        _summonOverlay = new DebugSummonOverlay(pixel, boss, enemies.Capacity);
    }

    /// <summary>True while F11 hides the HUD.</summary>
    public bool IsHudHidden { get; private set; }

    /// <summary>True while G shows the placeholders instead of the sprite art.</summary>
    public bool ShowPlaceholders { get; private set; }

    /// <summary>Character animations on (T toggles; off draws frame 0).</summary>
    public bool AnimationsEnabled { get; private set; } = GameConfig.Animation.EnableAnimations;

    /// <summary>Slow motion (Y cycles): multiplies the deltaTime of the gameplay update only.</summary>
    public float TimeScale => GameConfig.Animation.DebugTimeScales[_timeScaleIndex];

    /// <summary>Resets the per-run tools (new run).</summary>
    public void Reset()
    {
        _phaseInfo.Reset();
        _stress.Reset();
        _summonOverlay.Reset();
    }

    /// <summary>
    /// Handles the debug keys at the start of the frame. Returns true if the game state changed, in which case the
    /// rest of the frame must be skipped.
    /// </summary>
    public bool HandleKeys()
    {
        if (_input.IsKeyPressed(GameConfig.Controls.DebugForceGameOver))
        {
            _stateMachine.ChangeState(GameState.GameOver);
            return true;
        }

        if (_input.IsKeyPressed(GameConfig.Controls.DebugForceVictory))
        {
            _stateMachine.ChangeState(GameState.Victory);
            return true;
        }

        HandleToggles();
        HandlePhaseKeys();
        HandleBossKeys();
        return false;
    }

    /// <summary>Spawner, power-up tools and stress test; call after aiming so the mouse world position is current.</summary>
    public void UpdateTools(Vector2 mouseWorld)
    {
        _spawner.Update(_input, _player, mouseWorld);
        _powerUpTools.Update(_input, mouseWorld);
        _stress.Update(_player);
    }

    /// <summary>Window-title info and overlay measurements; call at the end of the frame.</summary>
    public void UpdateReadouts(float deltaTime)
    {
        _phaseInfo.Update(deltaTime);
        _overlay.Update(deltaTime);
        _summonOverlay.Update(deltaTime);
    }

    /// <summary>Draws the overlay if visible. Call inside a batch without the camera transform.</summary>
    public void DrawOverlay(SpriteBatch spriteBatch) => _overlay.Draw(spriteBatch);

    /// <summary>Draws the world-space tools (collider outlines). Call inside the camera-transformed world batch.</summary>
    public void DrawWorldOverlay(SpriteBatch spriteBatch, Rectangle visibleWorld)
    {
        _colliders.Draw(spriteBatch, visibleWorld);
        _cloneDirections.Draw(spriteBatch, visibleWorld);
        _summonOverlay.Draw(spriteBatch, visibleWorld);
        _animatorLabels.Draw(spriteBatch, visibleWorld);
    }

    private void HandleToggles()
    {
        if (_input.IsKeyPressed(GameConfig.Controls.DebugToggleHud))
        {
            IsHudHidden = !IsHudHidden;
        }

        if (_input.IsKeyPressed(GameConfig.Controls.DebugToggleOverlay))
        {
            _overlay.IsVisible = !_overlay.IsVisible;
        }

        if (_input.IsKeyPressed(GameConfig.Controls.DebugToggleVerboseLog))
        {
            DebugLog.VerboseEnabled = !DebugLog.VerboseEnabled;
        }

        if (_input.IsKeyPressed(GameConfig.Controls.DebugStressTest))
        {
            _stress.Toggle(_player);
        }

        if (_input.IsKeyPressed(GameConfig.Controls.DebugToggleSprites))
        {
            ShowPlaceholders = !ShowPlaceholders;
        }

        if (_input.IsKeyPressed(GameConfig.Controls.DebugToggleColliders))
        {
            _colliders.IsVisible = !_colliders.IsVisible;
            _cloneDirections.IsVisible = _colliders.IsVisible;
            _summonOverlay.IsVisible = _colliders.IsVisible;
        }

        if (_input.IsKeyPressed(GameConfig.Controls.DebugToggleAnimations))
        {
            AnimationsEnabled = !AnimationsEnabled;
        }

        if (_input.IsKeyPressed(GameConfig.Controls.DebugCycleTimeScale))
        {
            _timeScaleIndex = (_timeScaleIndex + 1) % GameConfig.Animation.DebugTimeScales.Length;
            DebugLog.Write($"[Debug] time scale x{TimeScale}");
        }

        if (_input.IsKeyPressed(GameConfig.Controls.DebugToggleAnimatorLabels))
        {
            _animatorLabels.IsVisible = !_animatorLabels.IsVisible;
        }
    }

    private void HandlePhaseKeys()
    {
        if (_input.IsKeyPressed(GameConfig.Controls.DebugSkipPhase))
        {
            _phases.SkipToWaitingForClear();
        }

        if (_input.IsKeyPressed(GameConfig.Controls.DebugKillAllEnemies))
        {
            _enemies.KillAll(includeBoss: false);
        }

        if (_input.IsKeyPressed(GameConfig.Controls.DebugJumpToBoss))
        {
            JumpToBossPhase();
        }

        if (_input.IsKeyPressed(GameConfig.Controls.DebugAdvancePhase))
        {
            AdvanceOnePhase();
        }
    }

    private void HandleBossKeys()
    {
        Enemy? boss = _boss.Boss;
        if (boss is null)
        {
            return;
        }

        if (_input.IsKeyPressed(GameConfig.Controls.DebugDamageBoss))
        {
            boss.TakeDamage(GameConfig.Boss.DebugDamage);
        }

        if (_input.IsKeyPressed(GameConfig.Controls.DebugSetBossLowHp))
        {
            boss.SetHpFraction(GameConfig.Boss.DebugHpFraction);
        }
    }

    // Through the normal flow, one step: clear the field and end the current phase, so PhaseManager starts the next one
    // (HP refill, power-up reset; entering Boss raises OnBossPhaseStarted). Does nothing in the boss phase.
    private void AdvanceOnePhase()
    {
        if (_phases.CurrentPhase == PhaseId.Boss)
        {
            return;
        }

        _enemies.KillAll();
        _phases.SkipToWaitingForClear();
        _phases.Update(0f, _enemies.AliveCount);
    }

    // Through the normal flow: clear the field, then end each remaining phase so PhaseManager advances one phase at a
    // time (HP refill, power-up reset) and finally enters Boss and raises OnBossPhaseStarted.
    private void JumpToBossPhase()
    {
        if (_phases.CurrentPhase == PhaseId.Boss)
        {
            return;
        }

        _enemies.KillAll();
        while (_phases.CurrentPhase != PhaseId.Boss)
        {
            _phases.SkipToWaitingForClear();
            _phases.Update(0f, _enemies.AliveCount);
        }
    }
}
#endif
