using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Core.States;
using AIGame.Input;
using AIGame.Rendering;
using AIGame.Rendering.ImageProcessing;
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
    private readonly IImageDecoder _imageDecoder;

    private SpriteBatch _spriteBatch = null!;
    private PlaceholderTextures _textures = null!;
    private SpriteLibrary _sprites = null!;
    private BitmapFont _font = null!;
    private VirtualResolutionRenderer _renderer = null!;
    private bool _isApplyingResize;
    private Point _windowedSize = new(
        GameConfig.Display.VirtualWidth * GameConfig.Display.InitialWindowScale,
        GameConfig.Display.VirtualHeight * GameConfig.Display.InitialWindowScale);

    /// <summary>Creates the game; <paramref name="imageDecoder"/> is the platform's CPU image decoder for the sprite files.</summary>
    public Game1(IImageDecoder imageDecoder)
    {
        ArgumentNullException.ThrowIfNull(imageDecoder);
        _imageDecoder = imageDecoder;
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = GameConfig.Display.VirtualWidth * GameConfig.Display.InitialWindowScale,
            PreferredBackBufferHeight = GameConfig.Display.VirtualHeight * GameConfig.Display.InitialWindowScale,
            SynchronizeWithVerticalRetrace = GameConfig.Time.UseVSync,
        };

        // Variable timestep: one Update per frame with the real (clamped) delta, so a stall such as dragging the
        // window never turns into a burst of catch-up updates.
        IsFixedTimeStep = GameConfig.Time.UseFixedTimeStep;
        Content.RootDirectory = "Content";
        Window.Title = GameConfig.UI.GameTitle;
        // The in-game crosshair replaces the system cursor.
        IsMouseVisible = false;
        Window.AllowUserResizing = true;
        Window.ClientSizeChanged += OnClientSizeChanged;
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _textures = new PlaceholderTextures(GraphicsDevice);
        // The sprite library is fully loaded here, before RegisterStates creates any state, system or renderer that
        // uses it. Renderers look sprites up from it on every draw; nothing keeps a Sprite of its own.
        _sprites = new SpriteLibrary(GraphicsDevice, _imageDecoder);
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
        _sprites.Dispose();
        _textures.Dispose();
        _spriteBatch.Dispose();
        base.UnloadContent();
    }

    protected override void Update(GameTime gameTime)
    {
        _input.Update();
        HandleFullscreenToggle();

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
        var playing = new PlayingState(_stateMachine, _input, _textures, _sprites, _font, _renderer, random, title => Window.Title = title);

        _stateMachine.Register(new MainMenuState(_stateMachine, _input, _textures, _sprites, _font, playing, Exit));
        _stateMachine.Register(playing);
        _stateMachine.Register(new PausedState(_stateMachine, _input, _textures, _font, playing));
        _stateMachine.Register(new RunEndedState(
            GameState.GameOver, _stateMachine, _input, _textures, _font, playing, GameConfig.UI.GameOverText,
            GameConfig.UI.GameOverTitleColor, GameConfig.UI.GameOverOverlay));
        _stateMachine.Register(new RunEndedState(
            GameState.Victory, _stateMachine, _input, _textures, _font, playing, GameConfig.UI.VictoryText,
            GameConfig.UI.VictoryTitleColor, GameConfig.UI.VictoryOverlay));
    }

    // Alt+Enter: borderless fullscreen at the desktop resolution <-> the previous window size. Handled before the
    // states, and the Enter press is consumed so it does not also start a run on the main menu.
    private void HandleFullscreenToggle()
    {
        bool altDown = _input.IsKeyDown(GameConfig.Controls.FullscreenModifierLeft)
            || _input.IsKeyDown(GameConfig.Controls.FullscreenModifierRight);
        if (!altDown || !_input.IsKeyPressed(GameConfig.Controls.ToggleFullscreen))
        {
            return;
        }

        _input.ConsumePress(GameConfig.Controls.ToggleFullscreen);
        _isApplyingResize = true;
        if (_graphics.IsFullScreen)
        {
            _graphics.IsFullScreen = false;
            _graphics.PreferredBackBufferWidth = _windowedSize.X;
            _graphics.PreferredBackBufferHeight = _windowedSize.Y;
        }
        else
        {
            PresentationParameters parameters = GraphicsDevice.PresentationParameters;
            _windowedSize = new Point(parameters.BackBufferWidth, parameters.BackBufferHeight);
            DisplayMode display = GraphicsDevice.Adapter.CurrentDisplayMode;
            _graphics.HardwareModeSwitch = false;
            _graphics.PreferredBackBufferWidth = display.Width;
            _graphics.PreferredBackBufferHeight = display.Height;
            _graphics.IsFullScreen = true;
        }

        _graphics.ApplyChanges();
        _isApplyingResize = false;
        UpdateRendererDestination();
    }

    // Losing focus (alt-tab, clicking another window) pauses a run in progress.
    protected override void OnDeactivated(object sender, EventArgs args)
    {
        if (_stateMachine.IsStarted && _stateMachine.CurrentState == GameState.Playing)
        {
            _stateMachine.ChangeState(GameState.Paused);
        }

        base.OnDeactivated(sender, args);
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
