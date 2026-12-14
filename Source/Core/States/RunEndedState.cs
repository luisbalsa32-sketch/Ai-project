using System;
using AIGame.Core.Enums;
using AIGame.Input;
using AIGame.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Core.States;

/// <summary>End-of-run screen, used for both Game Over and Victory. R starts a new run.</summary>
public sealed class RunEndedState : IGameState
{
    private readonly GameStateMachine _stateMachine;
    private readonly InputManager _input;
    private readonly PlaceholderTextures _textures;
    private readonly PlayingState _playing;
    private readonly string _heading;
    private readonly Color _headingColor;
    private readonly Color _background;

    /// <summary>Creates an end screen for <paramref name="id"/> (GameOver or Victory).</summary>
    public RunEndedState(
        GameState id,
        GameStateMachine stateMachine,
        InputManager input,
        PlaceholderTextures textures,
        PlayingState playing,
        string heading,
        Color headingColor,
        Color background)
    {
        if (id is not (GameState.GameOver or GameState.Victory))
        {
            throw new ArgumentOutOfRangeException(nameof(id), id, "Only GameOver and Victory are end-of-run states.");
        }

        Id = id;
        _stateMachine = stateMachine;
        _input = input;
        _textures = textures;
        _playing = playing;
        _heading = heading;
        _headingColor = headingColor;
        _background = background;
    }

    public GameState Id { get; }

    public void Enter()
    {
    }

    public void Exit()
    {
    }

    public void Update(float deltaTime)
    {
        if (_input.IsKeyPressed(GameConfig.Controls.Restart))
        {
            _playing.StartNewRun();
            _stateMachine.ChangeState(GameState.Playing);
        }
    }

    public void Draw(SpriteBatch spriteBatch)
    {
        const int width = GameConfig.Display.VirtualWidth;
        const int height = GameConfig.Display.VirtualHeight;
        int headingHeight = BlockText.MeasureHeight(GameConfig.UI.HeadingCellSize);
        int headingY = (height - headingHeight) / 2;
        int hintY = headingY + headingHeight + GameConfig.UI.HintGap;

        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        spriteBatch.Draw(_textures.Pixel, new Rectangle(0, 0, width, height), _background);
        BlockText.DrawCentered(
            spriteBatch, _textures.Pixel, _heading, width, headingY, GameConfig.UI.HeadingCellSize, _headingColor);
        BlockText.DrawCentered(
            spriteBatch, _textures.Pixel, GameConfig.UI.RestartHintText, width, hintY, GameConfig.UI.HintCellSize, GameConfig.UI.TextColor);
        spriteBatch.End();
    }
}
