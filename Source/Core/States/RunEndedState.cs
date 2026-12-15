using System;
using AIGame.Core.Enums;
using AIGame.Input;
using AIGame.Rendering;
using AIGame.Systems;
using AIGame.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Core.States;

/// <summary>
/// End-of-run screen over the frozen world, used for both Game Over and Victory: title, run stats and the options.
/// Input is ignored for a short delay; then R starts a new run and Q returns to the main menu (both fully reset).
/// </summary>
public sealed class RunEndedState : IGameState
{
    private const int StatLineCount = 5;

    private readonly GameStateMachine _stateMachine;
    private readonly InputManager _input;
    private readonly PlaceholderTextures _textures;
    private readonly BitmapFont _font;
    private readonly PlayingState _playing;
    private readonly string _title;
    private readonly Color _titleColor;
    private readonly Color _overlay;
    private readonly TextBuffer[] _statLines = new TextBuffer[StatLineCount];
    private float _inputDelayRemaining;

    /// <summary>Creates an end screen for <paramref name="id"/> (GameOver or Victory).</summary>
    public RunEndedState(
        GameState id,
        GameStateMachine stateMachine,
        InputManager input,
        PlaceholderTextures textures,
        BitmapFont font,
        PlayingState playing,
        string title,
        Color titleColor,
        Color overlay)
    {
        if (id is not (GameState.GameOver or GameState.Victory))
        {
            throw new ArgumentOutOfRangeException(nameof(id), id, "Only GameOver and Victory are end-of-run states.");
        }

        Id = id;
        _stateMachine = stateMachine;
        _input = input;
        _textures = textures;
        _font = font;
        _playing = playing;
        _title = title;
        _titleColor = titleColor;
        _overlay = overlay;
        for (int i = 0; i < StatLineCount; i++)
        {
            _statLines[i] = new TextBuffer();
        }
    }

    public GameState Id { get; }

    /// <summary>Starts the input delay and writes the stats once (they do not change on this screen).</summary>
    public void Enter()
    {
        _inputDelayRemaining = GameConfig.UI.EndScreenInputDelay;

        RunStats stats = _playing.Stats;
        _statLines[0].Clear().Append(GameConfig.UI.StatTimeText).AppendTime(MathF.Floor(stats.TimeSurvived));
        _statLines[1].Clear().Append(GameConfig.UI.StatPhaseText).Append(GameConfig.UI.PhaseNames[(int)stats.PhaseReached]);
        _statLines[2].Clear().Append(GameConfig.UI.StatKillsText).Append(stats.EnemiesKilled);
        _statLines[3].Clear().Append(GameConfig.UI.StatWavesText).Append(stats.BossWavesSummoned);
        _statLines[4].Clear().Append(GameConfig.UI.StatStackText).Append(stats.HighestStack);
    }

    public void Exit()
    {
    }

    public void Update(float deltaTime)
    {
        if (_inputDelayRemaining > 0f)
        {
            _inputDelayRemaining -= deltaTime;
            return;
        }

        if (_input.IsKeyPressed(GameConfig.Controls.Restart))
        {
            _playing.StartNewRun();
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

        _playing.DrawWorld(spriteBatch);

        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        spriteBatch.Draw(_textures.Pixel, new Rectangle(0, 0, width, height), _overlay);
        _font.DrawStringCentered(
            spriteBatch, _title, centerX, GameConfig.UI.ScreenTitleY, _titleColor, GameConfig.UI.HeadingScale, shadow: true);

        int y = GameConfig.UI.StatsY;
        for (int i = 0; i < StatLineCount; i++)
        {
            _font.DrawStringCentered(spriteBatch, _statLines[i].AsSpan(), centerX, y, GameConfig.UI.TextColor, shadow: true);
            y += GameConfig.UI.StatsLineHeight;
        }

        y += GameConfig.UI.StatsOptionsGap;
        _font.DrawStringCentered(spriteBatch, GameConfig.UI.RestartOptionText, centerX, y, GameConfig.UI.TextColor, shadow: true);
        _font.DrawStringCentered(
            spriteBatch, GameConfig.UI.MenuOptionText, centerX, y + GameConfig.UI.StatsLineHeight, GameConfig.UI.DimTextColor, shadow: true);
        spriteBatch.End();
    }
}
