using System;
using AIGame.Core.Enums;
using AIGame.Core.States;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Core;

/// <summary>Owns the game states and the explicit list of allowed transitions between them.</summary>
public sealed class GameStateMachine
{
    private static readonly int StateCount = Enum.GetValues<GameState>().Length;

    private readonly IGameState?[] _states = new IGameState?[StateCount];
    private readonly bool[,] _allowedTransitions = new bool[StateCount, StateCount];
    private IGameState? _current;

    /// <summary>Creates the machine with the game's transition table.</summary>
    public GameStateMachine()
    {
        Allow(GameState.MainMenu, GameState.Playing);
        Allow(GameState.Playing, GameState.Paused);
        Allow(GameState.Playing, GameState.GameOver);
        Allow(GameState.Playing, GameState.Victory);
        Allow(GameState.Paused, GameState.Playing);
        Allow(GameState.Paused, GameState.MainMenu);
        Allow(GameState.GameOver, GameState.Playing);
        Allow(GameState.Victory, GameState.Playing);
        Allow(GameState.GameOver, GameState.MainMenu);
        Allow(GameState.Victory, GameState.MainMenu);
    }

    /// <summary>The active state. Throws if <see cref="Start"/> was not called.</summary>
    public GameState CurrentState => Current.Id;

    /// <summary>True once <see cref="Start"/> has been called.</summary>
    public bool IsStarted => _current is not null;

    private IGameState Current => _current ?? throw new InvalidOperationException("The state machine has not been started.");

    /// <summary>Adds a state implementation. Each GameState can be registered once.</summary>
    public void Register(IGameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (_states[(int)state.Id] is not null)
        {
            throw new InvalidOperationException($"State {state.Id} is already registered.");
        }

        _states[(int)state.Id] = state;
    }

    /// <summary>Enters the initial state.</summary>
    public void Start(GameState initialState)
    {
        if (_current is not null)
        {
            throw new InvalidOperationException("The state machine has already been started.");
        }

        _current = GetRegistered(initialState);
        _current.Enter();
    }

    /// <summary>True if the transition table allows going from <paramref name="from"/> to <paramref name="to"/>.</summary>
    public bool CanTransition(GameState from, GameState to) => _allowedTransitions[(int)from, (int)to];

    /// <summary>Exits the current state and enters <paramref name="next"/>.</summary>
    /// <exception cref="InvalidOperationException">The transition is not in the table.</exception>
    public void ChangeState(GameState next)
    {
        IGameState current = Current;
        if (!CanTransition(current.Id, next))
        {
            throw new InvalidOperationException($"Transition {current.Id} -> {next} is not allowed.");
        }

        IGameState nextState = GetRegistered(next);
        current.Exit();
        _current = nextState;
        nextState.Enter();
    }

    /// <summary>Updates the current state.</summary>
    public void Update(float deltaTime) => Current.Update(deltaTime);

    /// <summary>Draws the current state.</summary>
    public void Draw(SpriteBatch spriteBatch) => Current.Draw(spriteBatch);

    private void Allow(GameState from, GameState to) => _allowedTransitions[(int)from, (int)to] = true;

    private IGameState GetRegistered(GameState state) =>
        _states[(int)state] ?? throw new InvalidOperationException($"State {state} is not registered.");
}
