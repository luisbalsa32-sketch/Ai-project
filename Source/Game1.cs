using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Core.States;
using AIGame.Input;
using AIGame.Rendering;
using AIGame.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame;

/// <summary>Game entry: creates the shared services and delegates Update/Draw to the current game state.</summary>
public class Game1 : Microsoft.Xna.Framework.Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly InputManager _input = new();
    private readonly GameStateMachine _stateMachine = new();

    private SpriteBatch _spriteBatch = null!;
    private PlaceholderTextures _textures = null!;
    private BitmapFont _font = null!;
    private VirtualResolutionRenderer _renderer = null!;
    private bool _isApplyingResize;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = GameConfig.Display.VirtualWidth * GameConfig.Display.InitialWindowScale,
            PreferredBackBufferHeight = GameConfig.Display.VirtualHeight * GameConfig.Display.InitialWindowScale,
        };
        Content.RootDirectory = "Content";
        // The in-game crosshair replaces the system cursor.
        IsMouseVisible = false;
        Window.AllowUserResizing = true;
        Window.ClientSizeChanged += OnClientSizeChanged;
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _textures = new PlaceholderTextures(GraphicsDevice);
        _font = new BitmapFont(GraphicsDevice);
        _renderer = new VirtualResolutionRenderer(GraphicsDevice, GameConfig.Display.VirtualWidth, GameConfig.Display.VirtualHeight);
        UpdateRendererDestination();

        GameConfig.Phases.ValidateDefinitions();
        RegisterStates();
        _stateMachine.Start(GameState.MainMenu);
    }

    protected override void UnloadContent()
    {
        _renderer.Dispose();
        _font.Dispose();
        _textures.Dispose();
        _spriteBatch.Dispose();
        base.UnloadContent();
    }

    protected override void Update(GameTime gameTime)
    {
        _input.Update();

        float deltaTime = MathF.Min((float)gameTime.ElapsedGameTime.TotalSeconds, GameConfig.Time.MaxDeltaTime);
        _stateMachine.Update(deltaTime);

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        _renderer.BeginVirtual();
        _stateMachine.Draw(_spriteBatch);
        _renderer.EndVirtual(_spriteBatch, GameConfig.UI.LetterboxColor);

        base.Draw(gameTime);
    }

    private void RegisterStates()
    {
        Random random = GameConfig.Rng.UseFixedSeed ? new Random(GameConfig.Rng.FixedSeed) : new Random();
        var playing = new PlayingState(_stateMachine, _input, _textures, _font, _renderer, random, title => Window.Title = title);

        _stateMachine.Register(new MainMenuState(_stateMachine, _input, _textures, _font, playing, Exit));
        _stateMachine.Register(playing);
        _stateMachine.Register(new PausedState(_stateMachine, _input, _textures, _font, playing));
        _stateMachine.Register(new RunEndedState(
            GameState.GameOver, _stateMachine, _input, _textures, _font, playing, GameConfig.UI.GameOverText,
            GameConfig.UI.GameOverTitleColor, GameConfig.UI.GameOverOverlay));
        _stateMachine.Register(new RunEndedState(
            GameState.Victory, _stateMachine, _input, _textures, _font, playing, GameConfig.UI.VictoryText,
            GameConfig.UI.VictoryTitleColor, GameConfig.UI.VictoryOverlay));
    }

    private void OnClientSizeChanged(object? sender, EventArgs e)
    {
        Rectangle bounds = Window.ClientBounds;
        if (_isApplyingResize || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        _isApplyingResize = true;
        _graphics.PreferredBackBufferWidth = bounds.Width;
        _graphics.PreferredBackBufferHeight = bounds.Height;
        _graphics.ApplyChanges();
        _isApplyingResize = false;

        UpdateRendererDestination();
    }

    private void UpdateRendererDestination()
    {
        if (_renderer is null)
        {
            return;
        }

        PresentationParameters parameters = GraphicsDevice.PresentationParameters;
        _renderer.UpdateDestination(parameters.BackBufferWidth, parameters.BackBufferHeight);
    }
}
