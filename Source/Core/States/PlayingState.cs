using System;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Input;
using AIGame.Rendering;
using AIGame.Systems;
using AIGame.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
#if DEBUG
using AIGame.Systems.DevTools;
using AIGame.UI.DevTools;
#endif

namespace AIGame.Core.States;

/// <summary>
/// The run itself: movement, camera, aiming, auto-fire, enemies, power-ups, pickups, projectiles, collisions, the
/// HUD, announcements and run stats.
/// </summary>
public sealed class PlayingState : IGameState
{
    private readonly GameStateMachine _stateMachine;
    private readonly InputManager _input;
    private readonly VirtualResolutionRenderer _virtualRenderer;

    private readonly Player _player = new();
    private readonly PlayerController _playerController = new();
    private readonly Camera2D _camera = new(GameConfig.Display.VirtualWidth, GameConfig.Display.VirtualHeight);

    private readonly SpatialHashGrid _collisionGrid = new(
        GameConfig.Collision.GridCellSize,
        GameConfig.Collision.GridBucketCount,
        GameConfig.Collision.MaxColliders,
        GameConfig.Collision.MaxGridEntries);

    private readonly CollisionSystem _collision;
    private readonly ProjectileSystem _projectiles;
    private readonly CloneSystem _clones = new(GameConfig.PowerUps.MaxStacksPerType);
    private readonly PlayerAttackSystem _playerAttack;
    private readonly EnemySystem _enemies = new(GameConfig.MaxEnemies);
    private readonly EnemyProjectileSystem _enemyProjectiles;
    private readonly EnemyAttackContext _enemyAttacks;
    private readonly PhaseManager _phases;
    private readonly EnemyGroupTracker _groups;
    private readonly GroupSpawner _groupSpawner;
    private readonly SpawnDirector _spawnDirector;
    private readonly PowerUpSystem _powerUps;
    private readonly PickupSystem _pickups;
    private readonly DropSystem _drops;
    private readonly BossController _boss;

    private readonly WorldGridRenderer _gridRenderer;
    private readonly PlayerRenderer _playerRenderer;
    private readonly CloneRenderer _cloneRenderer;
    private readonly PickupRenderer _pickupRenderer;
    private readonly ProjectileRenderer _projectileRenderer;
    private readonly EnemyRenderer _enemyRenderer;
    private readonly EnemyProjectileRenderer _enemyProjectileRenderer;
    private readonly CrosshairRenderer _crosshairRenderer;
    private readonly ParticleRenderer _particleRenderer;
    private readonly ParticleSystem _particles;
    private readonly ScreenShake _shake;
    private readonly AnnouncementQueue _announcements;
    private readonly HudRenderer _hud;

#if DEBUG
    private readonly DebugEnemySpawner _debugSpawner;
    private readonly DebugPowerUpTools _debugPowerUps;
    private readonly DebugPhaseInfo _debugPhaseInfo;
    private readonly DebugOverlay _debugOverlay;
    private readonly DebugStressTest _debugStress;
    private bool _isHudHidden;
#endif

    private Vector2 _mouseWorld;
    private Vector2 _mouseVirtual;

    /// <summary>Creates the playing state and its run objects. They are reset, not recreated, by <see cref="StartNewRun"/>.</summary>
    /// <param name="random">Shared seedable RNG (spawning, enemy elements and drops).</param>
    /// <param name="setWindowTitle">Debug builds use it to show run info in the window title.</param>
    public PlayingState(
        GameStateMachine stateMachine,
        InputManager input,
        PlaceholderTextures textures,
        BitmapFont font,
        VirtualResolutionRenderer virtualRenderer,
        Random random,
        Action<string> setWindowTitle)
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(setWindowTitle);

        _stateMachine = stateMachine;
        _input = input;
        _virtualRenderer = virtualRenderer;

        // Systems are created once; StartNewRun resets them. Their event subscriptions therefore live as long as
        // this state, and no enemy can die (so nothing can drop) while another state is active.
        _collision = new CollisionSystem(_collisionGrid, GameConfig.Collision.MaxCandidatesPerQuery);
        _projectiles = new ProjectileSystem(_collision, GameConfig.Projectiles.PoolCapacity);
        _playerAttack = new PlayerAttackSystem(_projectiles, _clones);
        _enemyProjectiles = new EnemyProjectileSystem(_collision, GameConfig.Enemies.ProjectilePoolCapacity);
        _enemyAttacks = new EnemyAttackContext(_enemyProjectiles);
        _phases = new PhaseManager(_player);
        _groups = new EnemyGroupTracker(_enemies, GameConfig.Spawning.MaxTrackedGroups);
        _groupSpawner = new GroupSpawner(_enemies, _groups, random);
        _spawnDirector = new SpawnDirector(_phases, _groups, _groupSpawner);
        _powerUps = new PowerUpSystem(_player, _phases);
        _pickups = new PickupSystem(_powerUps, GameConfig.Pickups.MaxPickups);
        _drops = new DropSystem(_enemies, _phases, _pickups, random);
        _boss = new BossController(_phases, _enemies, _groupSpawner, _drops);
        Stats = new RunStats(_phases, _enemies, _powerUps, _boss);
        _announcements = new AnnouncementQueue(_phases, _powerUps, _boss);

        var icons = new PowerUpIcons(textures.Pixel);
        _gridRenderer = new WorldGridRenderer(textures.Pixel);
        _playerRenderer = new PlayerRenderer(textures.Pixel);
        _cloneRenderer = new CloneRenderer(textures.Pixel);
        _pickupRenderer = new PickupRenderer(textures.Pixel, icons);
        _projectileRenderer = new ProjectileRenderer(textures.Pixel);
        _enemyRenderer = new EnemyRenderer(textures.Pixel);
        _enemyProjectileRenderer = new EnemyProjectileRenderer(textures.Pixel);
        _crosshairRenderer = new CrosshairRenderer(textures.Pixel);
        _particleRenderer = new ParticleRenderer(textures.Pixel);

        // Effects get their own RNG (seeded from the shared one), so they never change the gameplay sequence.
        var effectsRandom = new Random(random.Next());
        _particles = new ParticleSystem(GameConfig.Effects.MaxParticles, effectsRandom);
        _shake = new ScreenShake(effectsRandom);
        _collision.OnEnemyHit += OnEnemyHit;
        _enemies.OnEnemyDied += OnEnemyDiedEffects;
        _player.OnDamaged += OnPlayerDamaged;
        _hud = new HudRenderer(textures.Pixel, font, icons, _player, _phases, _enemies, _boss, _powerUps, _announcements);

#if DEBUG
        _debugSpawner = new DebugEnemySpawner(_enemies, random);
        _debugPowerUps = new DebugPowerUpTools(_powerUps, _pickups, _drops);
        _debugPhaseInfo = new DebugPhaseInfo(
            setWindowTitle, _phases, _spawnDirector, _groups, _enemies, _player, _powerUps, _pickups, _boss);
        _debugOverlay = new DebugOverlay(font, _phases, _enemies, _projectiles, _enemyProjectiles, _pickups, _groups);
        _debugStress = new DebugStressTest(_enemies, _powerUps, random);
#endif

        StartNewRun();
    }

    public GameState Id => GameState.Playing;

    /// <summary>Statistics of the current run (read by the Game Over and Victory screens).</summary>
    public RunStats Stats { get; }

    /// <summary>
    /// Resets every run object for a fresh run: player, camera, cooldown, phases, spawn director, boss controller,
    /// groups, enemies, power-ups, clones, pickups, drops, both kinds of projectiles, stats, announcements and the
    /// HUD. Called before entering from the main menu, on restart and when returning to the menu, but not when
    /// resuming from pause.
    /// </summary>
    public void StartNewRun()
    {
        _boss.Reset();
        _player.Reset(GameConfig.Player.SpawnPosition);
        _camera.SnapTo(_player.Position);
        _mouseWorld = _player.Position + _player.AimDirection;
        _projectiles.Clear();
        _enemyProjectiles.Clear();
        _enemies.Clear();
        _groups.Reset();
        _phases.Reset();
        _spawnDirector.Reset();
        _powerUps.Reset();
        _clones.Reset();
        _pickups.Clear();
        _drops.Reset();
        _playerAttack.Reset();
        _collisionGrid.Clear();
        _particles.Clear();
        _shake.Reset();
        Stats.Reset();
        _announcements.StartRun();
        _hud.Reset();
#if DEBUG
        _debugPhaseInfo.Reset();
        _debugStress.Reset();
#endif
    }

    public void Enter()
    {
    }

    public void Exit()
    {
    }

    public void Update(float deltaTime)
    {
        if (_input.IsKeyPressed(GameConfig.Controls.Pause))
        {
            _stateMachine.ChangeState(GameState.Paused);
            return;
        }

#if DEBUG
        if (UpdateDebugShortcuts())
        {
            return;
        }
#endif

        _player.UpdateTimers(deltaTime);
        Vector2 moveInput = _playerController.ReadMoveInput(_input);
        _playerController.Move(_player, moveInput, deltaTime);

        _camera.Follow(_player.Position, deltaTime);

        // Aim after the camera has moved, so it uses the same matrix that Draw will use this frame.
        // The unshaken camera is used, so screen shake never moves the aim.
        _mouseVirtual = _virtualRenderer.WindowToVirtual(_input.MouseWindowPosition);
        _mouseWorld = _camera.VirtualToWorld(_mouseVirtual);
        _playerController.UpdateAim(_player, _mouseWorld);

#if DEBUG
        _debugSpawner.Update(_input, _player, _mouseWorld);
        _debugPowerUps.Update(_input, _mouseWorld);
        _debugStress.Update(_player);
#endif

        _phases.Update(deltaTime, _enemies.AliveCount);
        _spawnDirector.Update(deltaTime, _camera.VisibleWorldBounds);
        _boss.Update(deltaTime, _camera.VisibleWorldBounds);
        _enemies.Update(_player, _enemyAttacks, deltaTime);

        // Separation needs neighbours at their new positions; projectiles need the separated positions.
        RebuildCollisionGrid();
        _collision.SeparateEnemies(_enemies, deltaTime);
        RebuildCollisionGrid();

        _powerUps.Update(deltaTime);
        _clones.Update(_player, deltaTime);
        _playerAttack.Update(_player, deltaTime);
        _projectiles.Update(deltaTime);
        _enemyProjectiles.Update(_player, deltaTime);
        _pickups.Update(_player, deltaTime);

        // End of frame: dead enemies go back to the pool only now, never while a list is being iterated.
        _enemies.RemoveDead();

        // HUD-side timers and effects: only advanced here, so they freeze while paused.
        _particles.Update(deltaTime);
        _shake.Update(deltaTime);
        Stats.Update(deltaTime);
        _announcements.Update(deltaTime);
        _hud.Update(deltaTime);

#if DEBUG
        _debugPhaseInfo.Update(deltaTime);
        _debugOverlay.Update(deltaTime);
#endif

        // Player death wins: a frame where both happen is a Game Over, never a Victory.
        GameState outcome = RunOutcome.Evaluate(_player.IsAlive, _boss.IsBossDefeated, _enemies.AliveCount);
        if (outcome != GameState.Playing)
        {
            if (outcome == GameState.Victory)
            {
                LogVictory();
            }

            _stateMachine.ChangeState(outcome);
        }
    }

    [System.Diagnostics.Conditional("DEBUG")]
    private void LogVictory() =>
        System.Diagnostics.Debug.WriteLine($"[Boss] victory: Lethora dead and the field is clear ({_boss.GroupsSummoned} groups summoned)");

    /// <summary>Draws the world and the HUD.</summary>
    public void Draw(SpriteBatch spriteBatch)
    {
        DrawWorld(spriteBatch);

        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
#if DEBUG
        if (!_isHudHidden)
        {
            _hud.Draw(spriteBatch);
        }

        _debugOverlay.Draw(spriteBatch);
#else
        _hud.Draw(spriteBatch);
#endif
        _crosshairRenderer.Draw(spriteBatch, _mouseVirtual);
        spriteBatch.End();
    }

    private void OnEnemyHit(Vector2 position, Element element) =>
        _particles.Emit(position, PlaceholderTextures.GetElementColor(element), GameConfig.Effects.HitParticleCount);

    private void OnEnemyDiedEffects(EnemyDiedArgs args)
    {
        bool isBoss = args.Type == EnemyType.Lethora;
        int count = isBoss ? GameConfig.Effects.BossDeathParticleCount : GameConfig.Effects.DeathParticleCount;
        _particles.Emit(args.Position, PlaceholderTextures.GetElementColor(args.Element), count);
        if (isBoss)
        {
            _shake.Start(GameConfig.Effects.BossDeathShakeStrength, GameConfig.Effects.BossDeathShakeDuration);
        }
    }

    private void OnPlayerDamaged(float amount) =>
        _shake.Start(GameConfig.Effects.PlayerHitShakeStrength, GameConfig.Effects.PlayerHitShakeDuration);

    /// <summary>Draws the world only (camera space); the end screens draw it frozen under their overlay.</summary>
    public void DrawWorld(SpriteBatch spriteBatch)
    {
        Rectangle visibleWorld = _camera.VisibleWorldBounds;

        // Shake only offsets the draw matrix; culling and aiming keep using the unshaken camera.
        Vector2 shake = _shake.Offset;
        visibleWorld.Inflate((int)MathF.Ceiling(MathF.Abs(shake.X)), (int)MathF.Ceiling(MathF.Abs(shake.Y)));
        Matrix transform = _camera.Transform * Matrix.CreateTranslation(shake.X, shake.Y, 0f);

        spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: transform);
        _gridRenderer.Draw(spriteBatch, visibleWorld);
        _pickupRenderer.Draw(spriteBatch, _pickups, visibleWorld);
        _enemyRenderer.Draw(spriteBatch, _enemies, visibleWorld);
        _cloneRenderer.Draw(spriteBatch, _clones, _player, visibleWorld);
        _playerRenderer.Draw(spriteBatch, _player);
        _projectileRenderer.Draw(spriteBatch, _projectiles, visibleWorld);
        _enemyProjectileRenderer.Draw(spriteBatch, _enemyProjectiles, visibleWorld);
        _particleRenderer.Draw(spriteBatch, _particles, visibleWorld);
        spriteBatch.End();
    }

    private void RebuildCollisionGrid()
    {
        _collisionGrid.Clear();
        _enemies.RegisterColliders(_collisionGrid);
    }

#if DEBUG
    /// <summary>Debug-only keys. Returns true if the state changed and the rest of Update must be skipped.</summary>
    private bool UpdateDebugShortcuts()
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

        if (_input.IsKeyPressed(GameConfig.Controls.DebugToggleHud))
        {
            _isHudHidden = !_isHudHidden;
        }

        if (_input.IsKeyPressed(GameConfig.Controls.DebugToggleOverlay))
        {
            _debugOverlay.IsVisible = !_debugOverlay.IsVisible;
        }

        if (_input.IsKeyPressed(GameConfig.Controls.DebugToggleVerboseLog))
        {
            DebugLog.VerboseEnabled = !DebugLog.VerboseEnabled;
        }

        if (_input.IsKeyPressed(GameConfig.Controls.DebugStressTest))
        {
            _debugStress.Toggle(_player);
        }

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

        Enemy? boss = _boss.Boss;
        if (boss is not null)
        {
            if (_input.IsKeyPressed(GameConfig.Controls.DebugDamageBoss))
            {
                boss.TakeDamage(GameConfig.Boss.DebugDamage);
            }

            if (_input.IsKeyPressed(GameConfig.Controls.DebugSetBossLowHp))
            {
                boss.SetHpFraction(GameConfig.Boss.DebugHpFraction);
            }
        }

        return false;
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
#endif
}
