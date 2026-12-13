using System;
using AIGame.Core.Enums;
using AIGame.Input;
using AIGame.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Core.States;

/// <summary>Title screen. Enter starts a new run; Escape quits.</summary>
public sealed class MainMenuState : IGameState
{
    private static readonly Color[] TitlePalette =
    {
        GameConfig.Elements.ArcaneColor,
        GameConfig.Elements.FireColor,
        GameConfig.Elements.LightningColor,
    };

    private readonly GameStateMachine _stateMachine;
    private readonly InputManager _input;
    private readonly PlaceholderTextures _textures;
    private readonly PlayingState _playing;
    private readonly Action _quitGame;

    /// <summary>Creates the main menu.</summary>
    public MainMenuState(
        GameStateMachine stateMachine, InputManager input, PlaceholderTextures textures, PlayingState playing, Action quitGame)
    {
        _stateMachine = stateMachine;
        _input = input;
        _textures = textures;
        _playing = playing;
        _quitGame = quitGame;
    }

    public GameState Id => GameState.MainMenu;

    public void Enter()
    {
    }

    public void Exit()
    {
    }

    public void Update(float deltaTime)
    {
        if (_input.IsKeyPressed(GameConfig.Controls.Start))
        {
            _playing.StartNewRun();
            _stateMachine.ChangeState(GameState.Playing);
        }
        else if (_input.IsKeyPressed(GameConfig.Controls.Quit))
        {
            _quitGame();
        }
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        const int width = GameConfig.Display.VirtualWidth;
        const int height = GameConfig.Display.VirtualHeight;
        int titleHeight = BlockText.MeasureHeight(GameConfig.UI.TitleCellSize);
        int titleY = (height - titleHeight) / 2;
        int hintY = titleY + titleHeight + GameConfig.UI.HintGap;

        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        spriteBatch.Draw(_textures.Pixel, new Rectangle(0, 0, width, height), GameConfig.UI.MainMenuBackground);
        BlockText.DrawCenteredMulticolor(
            spriteBatch, _textures.Pixel, GameConfig.UI.TitleText, width, titleY, GameConfig.UI.TitleCellSize, TitlePalette);
        BlockText.DrawCentered(
            spriteBatch, _textures.Pixel, GameConfig.UI.StartHintText, width, hintY, GameConfig.UI.HintCellSize, GameConfig.UI.TextColor);
        spriteBatch.End();
    }
}
