using AIGame.Core.Enums;
using AIGame.Input;
using AIGame.Rendering;
using AIGame.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Core.States;

/// <summary>
/// Freezes the run and draws it (world and HUD) under a dark overlay. Escape resumes; Q returns to the main menu
/// with a full reset.
/// </summary>
public sealed class PausedState : IGameState
{
    private readonly GameStateMachine _stateMachine;
    private readonly InputManager _input;
    private readonly PlaceholderTextures _textures;
    private readonly BitmapFont _font;
    private readonly PlayingState _playing;

    /// <summary>Creates the pause screen on top of <paramref name="playing"/>.</summary>
    public PausedState(
        GameStateMachine stateMachine, InputManager input, PlaceholderTextures textures, BitmapFont font, PlayingState playing)
    {
        _stateMachine = stateMachine;
        _input = input;
        _textures = textures;
        _font = font;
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
            _playing.StartNewRun();
            _stateMachine.ChangeState(GameState.MainMenu);
        }
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        const int width = GameConfig.Display.VirtualWidth;
        const int height = GameConfig.Display.VirtualHeight;
        const int centerX = width / 2;
        int optionsY = GameConfig.UI.ScreenOptionsY;

        _playing.Draw(spriteBatch);

        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        spriteBatch.Draw(_textures.Pixel, new Rectangle(0, 0, width, height), GameConfig.UI.PauseOverlay);
        _font.DrawStringCentered(
            spriteBatch, GameConfig.UI.PausedText, centerX, GameConfig.UI.ScreenTitleY, GameConfig.UI.TextColor,
            GameConfig.UI.HeadingScale, shadow: true);
        _font.DrawStringCentered(spriteBatch, GameConfig.UI.ResumeOptionText, centerX, optionsY, GameConfig.UI.TextColor, shadow: true);
        _font.DrawStringCentered(
            spriteBatch, GameConfig.UI.MenuOptionText, centerX, optionsY + GameConfig.UI.StatsLineHeight, GameConfig.UI.DimTextColor, shadow: true);
        spriteBatch.End();
    }
}
