using AIGame.Core.Enums;
using AIGame.Input;
using AIGame.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Core.States;

/// <summary>The run itself. For now an empty screen; gameplay systems will be added here.</summary>
public sealed class PlayingState : IGameState
{
    private readonly GameStateMachine _stateMachine;
    private readonly InputManager _input;
    private readonly PlaceholderTextures _textures;

    /// <summary>Creates the playing state.</summary>
    public PlayingState(GameStateMachine stateMachine, InputManager input, PlaceholderTextures textures)
    {
        _stateMachine = stateMachine;
        _input = input;
        _textures = textures;
    }

    public GameState Id => GameState.Playing;

    /// <summary>
    /// Resets every system and pool for a fresh run. Called before entering from the main menu or on restart,
    /// but not when resuming from pause. Stub until gameplay systems exist.
    /// </summary>
    public void StartNewRun()
    {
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

        UpdateDebugShortcuts();
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        spriteBatch.Draw(
            _textures.Pixel,
            new Rectangle(0, 0, GameConfig.Display.VirtualWidth, GameConfig.Display.VirtualHeight),
            GameConfig.UI.PlayingBackground);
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
