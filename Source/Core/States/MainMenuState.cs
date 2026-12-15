using System;
using AIGame.Core.Enums;
using AIGame.Input;
using AIGame.Rendering;
using AIGame.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Core.States;

/// <summary>
/// Title screen over the slowly scrolling world grid: a bobbing, color-pulsing title, a blinking start prompt and
/// the controls. Enter starts a new run; Escape quits.
/// </summary>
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
    private readonly BitmapFont _font;
    private readonly GroundRenderer _ground;
    private readonly PlayingState _playing;
    private readonly Action _quitGame;
    private float _elapsed;

    /// <summary>Creates the main menu.</summary>
    public MainMenuState(
        GameStateMachine stateMachine,
        InputManager input,
        PlaceholderTextures textures,
        SpriteLibrary sprites,
        BitmapFont font,
        PlayingState playing,
        Action quitGame)
    {
        _stateMachine = stateMachine;
        _input = input;
        _textures = textures;
        _font = font;
        _ground = new GroundRenderer(sprites, new WorldGridRenderer(textures.Pixel));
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
        _elapsed = (_elapsed + deltaTime) % GameConfig.Time.AnimationClockWrap;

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
        const int centerX = width / 2;

        DrawScrollingGrid(spriteBatch);

        spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        spriteBatch.Draw(_textures.Pixel, new Rectangle(0, 0, width, height), GameConfig.UI.MenuOverlay);

        int bob = (int)MathF.Round(MathF.Sin(_elapsed * GameConfig.UI.TitleBobSpeed) * GameConfig.UI.TitleBobAmplitude);
        _font.DrawStringCentered(
            spriteBatch, GameConfig.UI.GameTitle, centerX, GameConfig.UI.TitleY + bob, GetTitleColor(),
            GameConfig.UI.TitleScale, shadow: true);

        if ((int)(_elapsed / GameConfig.UI.PromptBlinkInterval) % 2 == 0)
        {
            _font.DrawStringCentered(
                spriteBatch, GameConfig.UI.StartPromptText, centerX, GameConfig.UI.MenuPromptY, GameConfig.UI.TextColor,
                GameConfig.UI.LargeTextScale, shadow: true);
        }

        string[] controls = GameConfig.UI.ControlLines;
        for (int i = 0; i < controls.Length; i++)
        {
            _font.DrawStringCentered(
                spriteBatch, controls[i], centerX, GameConfig.UI.MenuControlsY + (i * GameConfig.UI.MenuLineHeight),
                GameConfig.UI.DimTextColor, shadow: true);
        }

        spriteBatch.End();
    }

    // Moves smoothly through the element colors, one full cycle per TitleColorCycle seconds.
    private Color GetTitleColor()
    {
        float position = (_elapsed / GameConfig.UI.TitleColorCycle) * TitlePalette.Length;
        int index = (int)position % TitlePalette.Length;
        float blend = position - MathF.Floor(position);
        return Color.Lerp(TitlePalette[index], TitlePalette[(index + 1) % TitlePalette.Length], blend);
    }

    private void DrawScrollingGrid(SpriteBatch spriteBatch)
    {
        Vector2 offset = GameConfig.UI.MenuScrollSpeed * _elapsed;
        int x = (int)MathF.Floor(offset.X);
        int y = (int)MathF.Floor(offset.Y);
        var visible = new Rectangle(x, y, GameConfig.Display.VirtualWidth, GameConfig.Display.VirtualHeight);

        spriteBatch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: Matrix.CreateTranslation(-x, -y, 0f));
        _ground.Draw(spriteBatch, visible, useTiles: true);
        spriteBatch.End();
    }
}
