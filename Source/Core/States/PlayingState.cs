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

/// <summary>The run itself: movement, camera, aiming, auto-fire and projectile collisions.</summary>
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

    private readonly ProjectileSystem _projectiles;
    private readonly PlayerAttackSystem _playerAttack;

    private readonly WorldGridRenderer _gridRenderer;
    private readonly PlayerRenderer _playerRenderer;
    private readonly ProjectileRenderer _projectileRenderer;
    private readonly CrosshairRenderer _crosshairRenderer;

#if DEBUG
    private readonly DebugTargetSystem _debugTargets = new();
    private readonly TargetDummyRenderer _debugTargetRenderer;
#endif

    private Vector2 _mouseWorld;

    /// <summary>Creates the playing state and its run objects. They are reset, not recreated, by <see cref="StartNewRun"/>.</summary>
    public PlayingState(
        GameStateMachine stateMachine, InputManager input, PlaceholderTextures textures, VirtualResolutionRenderer virtualRenderer)
    {
        _stateMachine = stateMachine;
        _input = input;
        _virtualRenderer = virtualRenderer;

        var collision = new CollisionSystem(_collisionGrid, GameConfig.Collision.MaxCandidatesPerQuery);
        _projectiles = new ProjectileSystem(collision, GameConfig.Projectiles.PoolCapacity);
        _playerAttack = new PlayerAttackSystem(_projectiles);

        _gridRenderer = new WorldGridRenderer(textures.Pixel);
        _playerRenderer = new PlayerRenderer(textures.Pixel);
        _projectileRenderer = new ProjectileRenderer(textures.Pixel);
        _crosshairRenderer = new CrosshairRenderer(textures.Pixel);
#if DEBUG
        _debugTargetRenderer = new TargetDummyRenderer(textures.Pixel);
#endif

        StartNewRun();
    }

    public GameState Id => GameState.Playing;

    /// <summary>
    /// Resets every run object for a fresh run: player, camera, cooldown, projectiles and (Debug) dummies.
    /// Called before entering from the main menu or on restart, but not when resuming from pause.
    /// </summary>
    public void StartNewRun()
    {
        _player.Reset(GameConfig.Player.SpawnPosition);
        _camera.SnapTo(_player.Position);
        _mouseWorld = _player.Position + _player.AimDirection;
        _projectiles.Clear();
        _playerAttack.Reset();
        _collisionGrid.Clear();
#if DEBUG
        _debugTargets.Reset(_player.Position);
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

        Vector2 moveInput = _playerController.ReadMoveInput(_input);
        _playerController.Move(_player, moveInput, deltaTime);

        _camera.Follow(_player.Position, deltaTime);

        // Aim after the camera has moved, so it uses the same matrix that Draw will use this frame.
        Vector2 mouseVirtual = _virtualRenderer.WindowToVirtual(_input.MouseWindowPosition);
        _mouseWorld = _camera.VirtualToWorld(mouseVirtual);
        _playerController.UpdateAim(_player, _mouseWorld);

        RebuildCollisionGrid();
        _playerAttack.Update(_player, deltaTime);
        _projectiles.Update(deltaTime);

#if DEBUG
        _debugTargets.Update(deltaTime);
#endif
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        Rectangle visibleWorld = _camera.VisibleWorldBounds;

        spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: _camera.Transform);
        _gridRenderer.Draw(spriteBatch, visibleWorld);
#if DEBUG
        _debugTargetRenderer.Draw(spriteBatch, _debugTargets, visibleWorld);
#endif
        _playerRenderer.Draw(spriteBatch, _player);
        _projectileRenderer.Draw(spriteBatch, _projectiles, visibleWorld);
        _crosshairRenderer.Draw(spriteBatch, _mouseWorld);
        spriteBatch.End();
    }

    private void RebuildCollisionGrid()
    {
        _collisionGrid.Clear();
#if DEBUG
        _debugTargets.RegisterColliders(_collisionGrid);
#endif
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
