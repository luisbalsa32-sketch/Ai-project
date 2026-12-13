using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Input;
using AIGame.Rendering;
using AIGame.Systems;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Core.States;

/// <summary>The run itself: player movement, camera and aiming over an infinite placeholder world.</summary>
public sealed class PlayingState : IGameState
{
    private readonly GameStateMachine _stateMachine;
    private readonly InputManager _input;
    private readonly VirtualResolutionRenderer _virtualRenderer;

    private readonly Player _player = new();
    private readonly PlayerController _playerController = new();
    private readonly Camera2D _camera = new(GameConfig.Display.VirtualWidth, GameConfig.Display.VirtualHeight);

    private readonly WorldGridRenderer _gridRenderer;
    private readonly PlayerRenderer _playerRenderer;
    private readonly CrosshairRenderer _crosshairRenderer;

    private Vector2 _mouseWorld;

    /// <summary>Creates the playing state and its run objects. They are reset, not recreated, by <see cref="StartNewRun"/>.</summary>
    public PlayingState(
        GameStateMachine stateMachine, InputManager input, PlaceholderTextures textures, VirtualResolutionRenderer virtualRenderer)
    {
        _stateMachine = stateMachine;
        _input = input;
        _virtualRenderer = virtualRenderer;

        _gridRenderer = new WorldGridRenderer(textures.Pixel);
        _playerRenderer = new PlayerRenderer(textures.Pixel);
        _crosshairRenderer = new CrosshairRenderer(textures.Pixel);

        StartNewRun();
    }

    public GameState Id => GameState.Playing;

    /// <summary>
    /// Resets every run object for a fresh run. Called before entering from the main menu or on restart,
    /// but not when resuming from pause.
    /// </summary>
    public void StartNewRun()
    {
        _player.Reset(GameConfig.Player.SpawnPosition);
        _camera.SnapTo(_player.Position);
        _mouseWorld = _player.Position + _player.AimDirection;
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

        Vector2 moveInput = _playerController.ReadMoveInput(_input);
        _playerController.Move(_player, moveInput, deltaTime);

        _camera.Follow(_player.Position, deltaTime);

        // Aim after the camera has moved, so it uses the same matrix that Draw will use this frame.
        Vector2 mouseVirtual = _virtualRenderer.WindowToVirtual(_input.MouseWindowPosition);
        _mouseWorld = _camera.VirtualToWorld(mouseVirtual);
        _playerController.UpdateAim(_player, _mouseWorld);

        UpdateDebugShortcuts();
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: _camera.Transform);
        _gridRenderer.Draw(spriteBatch, _camera.VisibleWorldBounds);
        _playerRenderer.Draw(spriteBatch, _player);
        _crosshairRenderer.Draw(spriteBatch, _mouseWorld);
        spriteBatch.End();
    }

    [System.Diagnostics.Conditional("DEBUG")]
    private void UpdateDebugShortcuts()
    {
        if (_input.IsKeyPressed(GameConfig.Controls.DebugForceGameOver))
        {
            _stateMachine.ChangeState(GameState.GameOver);
        }
        else if (_input.IsKeyPressed(GameConfig.Controls.DebugForceVictory))
        {
            _stateMachine.ChangeState(GameState.Victory);
        }
    }
}
