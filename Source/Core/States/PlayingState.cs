using System;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Input;
using AIGame.Rendering;
using AIGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
#if DEBUG
using AIGame.Rendering.DevTools;
using AIGame.Systems.DevTools;
#endif

namespace AIGame.Core.States;

/// <summary>The run itself: movement, camera, aiming, auto-fire, enemies, projectiles and collisions.</summary>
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
    private readonly PlayerAttackSystem _playerAttack;
    private readonly EnemySystem _enemies = new(GameConfig.MaxEnemies);
    private readonly EnemyProjectileSystem _enemyProjectiles;
    private readonly EnemyAttackContext _enemyAttacks;
    private readonly PhaseManager _phases;
    private readonly EnemyGroupTracker _groups;
    private readonly SpawnDirector _spawnDirector;

    private readonly WorldGridRenderer _gridRenderer;
    private readonly PlayerRenderer _playerRenderer;
    private readonly ProjectileRenderer _projectileRenderer;
    private readonly EnemyRenderer _enemyRenderer;
    private readonly EnemyProjectileRenderer _enemyProjectileRenderer;
    private readonly CrosshairRenderer _crosshairRenderer;
    private readonly PlayerHealthBarRenderer _healthBarRenderer;

#if DEBUG
    private readonly DebugEnemySpawner _debugSpawner;
    private readonly DebugPhaseInfo _debugPhaseInfo;
    private readonly PhaseProgressBarRenderer _phaseBarRenderer;
#endif

    private Vector2 _mouseWorld;

    /// <summary>Creates the playing state and its run objects. They are reset, not recreated, by <see cref="StartNewRun"/>.</summary>
    /// <param name="random">Shared seedable RNG (spawning and enemy elements, later drops).</param>
    /// <param name="setWindowTitle">Debug builds use it to show phase info in the window title.</param>
    public PlayingState(
        GameStateMachine stateMachine,
        InputManager input,
        PlaceholderTextures textures,
        VirtualResolutionRenderer virtualRenderer,
        Random random,
        Action<string> setWindowTitle)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(setWindowTitle);

        _stateMachine = stateMachine;
        _input = input;
        _virtualRenderer = virtualRenderer;

        _collision = new CollisionSystem(_collisionGrid, GameConfig.Collision.MaxCandidatesPerQuery);
        _projectiles = new ProjectileSystem(_collision, GameConfig.Projectiles.PoolCapacity);
        _playerAttack = new PlayerAttackSystem(_projectiles);
        _enemyProjectiles = new EnemyProjectileSystem(_collision, GameConfig.Enemies.ProjectilePoolCapacity);
        _enemyAttacks = new EnemyAttackContext(_enemyProjectiles);
        _phases = new PhaseManager(_player);
        _groups = new EnemyGroupTracker(_enemies, GameConfig.Spawning.MaxTrackedGroups);
        _spawnDirector = new SpawnDirector(_phases, _enemies, _groups, random);

        _gridRenderer = new WorldGridRenderer(textures.Pixel);
        _playerRenderer = new PlayerRenderer(textures.Pixel);
        _projectileRenderer = new ProjectileRenderer(textures.Pixel);
        _enemyRenderer = new EnemyRenderer(textures.Pixel);
        _enemyProjectileRenderer = new EnemyProjectileRenderer(textures.Pixel);
        _crosshairRenderer = new CrosshairRenderer(textures.Pixel);
        _healthBarRenderer = new PlayerHealthBarRenderer(textures.Pixel);

#if DEBUG
        _debugSpawner = new DebugEnemySpawner(_enemies, random);
        _debugPhaseInfo = new DebugPhaseInfo(setWindowTitle, _phases, _spawnDirector, _groups, _enemies);
        _phaseBarRenderer = new PhaseProgressBarRenderer(textures.Pixel);
#endif

        StartNewRun();
    }

    public GameState Id => GameState.Playing;

    /// <summary>
    /// Resets every run object for a fresh run: player, camera, cooldown, phases, spawn director, groups, enemies and
    /// both kinds of projectiles. Called before entering from the main menu or on restart, but not when resuming from pause.
    /// </summary>
    public void StartNewRun()
    {
        _player.Reset(GameConfig.Player.SpawnPosition);
        _camera.SnapTo(_player.Position);
        _mouseWorld = _player.Position + _player.AimDirection;
        _projectiles.Clear();
        _enemyProjectiles.Clear();
        _enemies.Clear();
        _groups.Reset();
        _phases.Reset();
        _spawnDirector.Reset();
        _playerAttack.Reset();
        _collisionGrid.Clear();
#if DEBUG
        _debugPhaseInfo.Reset();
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
        Vector2 mouseVirtual = _virtualRenderer.WindowToVirtual(_input.MouseWindowPosition);
        _mouseWorld = _camera.VirtualToWorld(mouseVirtual);
        _playerController.UpdateAim(_player, _mouseWorld);

#if DEBUG
        _debugSpawner.Update(_input, _player, _mouseWorld);
#endif

        _phases.Update(deltaTime, _enemies.AliveCount);
        _spawnDirector.Update(deltaTime, _camera.VisibleWorldBounds);
        _enemies.Update(_player, _enemyAttacks, deltaTime);

        // Separation needs neighbours at their new positions; projectiles need the separated positions.
        RebuildCollisionGrid();
        _collision.SeparateEnemies(_enemies, deltaTime);
        RebuildCollisionGrid();

        _playerAttack.Update(_player, deltaTime);
        _projectiles.Update(deltaTime);
        _enemyProjectiles.Update(_player, deltaTime);

        // End of frame: dead enemies go back to the pool only now, never while a list is being iterated.
        _enemies.RemoveDead();

#if DEBUG
        _debugPhaseInfo.Update(deltaTime);
#endif

        if (!_player.IsAlive)
        {
            _stateMachine.ChangeState(GameState.GameOver);
        }
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        Rectangle visibleWorld = _camera.VisibleWorldBounds;

        spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: _camera.Transform);
        _gridRenderer.Draw(spriteBatch, visibleWorld);
        _enemyRenderer.Draw(spriteBatch, _enemies, visibleWorld);
        _playerRenderer.Draw(spriteBatch, _player);
        _projectileRenderer.Draw(spriteBatch, _projectiles, visibleWorld);
        _enemyProjectileRenderer.Draw(spriteBatch, _enemyProjectiles, visibleWorld);
        _crosshairRenderer.Draw(spriteBatch, _mouseWorld);
        spriteBatch.End();

        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _healthBarRenderer.Draw(spriteBatch, _player);
#if DEBUG
        _phaseBarRenderer.Draw(spriteBatch, _phases);
#endif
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

        if (_input.IsKeyPressed(GameConfig.Controls.DebugSkipPhase))
        {
            _phases.SkipToWaitingForClear();
        }

        if (_input.IsKeyPressed(GameConfig.Controls.DebugKillAllEnemies))
        {
            _enemies.KillAll();
        }

        // TODO: remove the 1/2/3 element keys when the type-change pickups are implemented.
        if (_input.IsKeyPressed(GameConfig.Controls.DebugSetArcane))
        {
            _player.Element = Element.Arcane;
        }
        else if (_input.IsKeyPressed(GameConfig.Controls.DebugSetFire))
        {
            _player.Element = Element.Fire;
        }
        else if (_input.IsKeyPressed(GameConfig.Controls.DebugSetLightning))
        {
            _player.Element = Element.Lightning;
        }

        return false;
    }
#endif
}
