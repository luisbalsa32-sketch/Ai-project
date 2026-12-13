using AIGame.Core.Enums;
using AIGame.Input;
using AIGame.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Core.States;

/// <summary>Freezes the run and draws it dimmed underneath. Escape resumes; M returns to the main menu.</summary>
public sealed class PausedState : IGameState
{
    private readonly GameStateMachine _stateMachine;
    private readonly InputManager _input;
    private readonly PlaceholderTextures _textures;
    private readonly PlayingState _playing;

    /// <summary>Creates the pause screen on top of <paramref name="playing"/>.</summary>
    public PausedState(GameStateMachine stateMachine, InputManager input, PlaceholderTextures textures, PlayingState playing)
    {
        _stateMachine = stateMachine;
        _input = input;
        _textures = textures;
        _playing = playing;
    }

    public GameState Id => GameState.Paused;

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
            _stateMachine.ChangeState(GameState.Playing);
        }
        else if (_input.IsKeyPressed(GameConfig.Controls.ReturnToMenu))
        {
            _stateMachine.ChangeState(GameState.MainMenu);
        }
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        const int width = GameConfig.Display.VirtualWidth;
        const int height = GameConfig.Display.VirtualHeight;
        int headingHeight = BlockText.MeasureHeight(GameConfig.UI.HeadingCellSize);
        int textY = (height - headingHeight) / 2;
        int hintY = textY + headingHeight + GameConfig.UI.HintGap;

        _playing.Draw(spriteBatch);

        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        spriteBatch.Draw(_textures.Pixel, new Rectangle(0, 0, width, height), GameConfig.UI.PauseOverlay);
        BlockText.DrawCentered(
            spriteBatch, _textures.Pixel, GameConfig.UI.PausedText, width, textY, GameConfig.UI.HeadingCellSize, GameConfig.UI.TextColor);
        BlockText.DrawCentered(
            spriteBatch, _textures.Pixel, GameConfig.UI.PauseHintText, width, hintY, GameConfig.UI.HintCellSize, GameConfig.UI.TextColor);
        spriteBatch.End();
    }
}
