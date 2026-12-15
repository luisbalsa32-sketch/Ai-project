using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Core.States;
using Microsoft.Xna.Framework.Graphics;

namespace AIGame.Tests;

public class GameStateMachineTests
{
    private sealed class FakeState : IGameState
    {
        public FakeState(GameState id) => Id = id;

        public GameState Id { get; }

        public int EnterCount { get; private set; }

        public int ExitCount { get; private set; }

        public void Enter() => EnterCount++;

        public void Exit() => ExitCount++;

        public void Update(float deltaTime)
        {
        }

        public void Draw(SpriteBatch spriteBatch)
        {
        }
    }

    private static (GameStateMachine Machine, Dictionary<GameState, FakeState> States) CreateStarted(GameState initial)
    {
        var machine = new GameStateMachine();
        var states = new Dictionary<GameState, FakeState>();
        foreach (GameState id in Enum.GetValues<GameState>())
        {
            states[id] = new FakeState(id);
            machine.Register(states[id]);
        }

        machine.Start(initial);
        return (machine, states);
    }

    [Theory]
    [InlineData(GameState.MainMenu, GameState.Playing)]
    [InlineData(GameState.Playing, GameState.Paused)]
    [InlineData(GameState.Paused, GameState.Playing)]
    [InlineData(GameState.Paused, GameState.MainMenu)]
    [InlineData(GameState.Playing, GameState.GameOver)]
    [InlineData(GameState.Playing, GameState.Victory)]
    [InlineData(GameState.GameOver, GameState.Playing)]
    [InlineData(GameState.Victory, GameState.Playing)]
    [InlineData(GameState.GameOver, GameState.MainMenu)]
    [InlineData(GameState.Victory, GameState.MainMenu)]
    public void ChangeState_AllowedTransition_ExitsOldAndEntersNew(GameState from, GameState to)
    {
        var (machine, states) = CreateStarted(from);

        machine.ChangeState(to);

        Assert.Equal(to, machine.CurrentState);
        Assert.Equal(1, states[from].ExitCount);
        Assert.Equal(1, states[to].EnterCount);
    }

    [Theory]
    [InlineData(GameState.MainMenu, GameState.Paused)]
    [InlineData(GameState.MainMenu, GameState.GameOver)]
    [InlineData(GameState.Paused, GameState.GameOver)]
    [InlineData(GameState.GameOver, GameState.Victory)]
    [InlineData(GameState.Playing, GameState.Playing)]
    public void ChangeState_DisallowedTransition_ThrowsAndKeepsState(GameState from, GameState to)
    {
        var (machine, _) = CreateStarted(from);

        Assert.Throws<InvalidOperationException>(() => machine.ChangeState(to));
        Assert.Equal(from, machine.CurrentState);
    }

    [Fact]
    public void Register_SameStateTwice_Throws()
    {
        var machine = new GameStateMachine();
        machine.Register(new FakeState(GameState.MainMenu));

        Assert.Throws<InvalidOperationException>(() => machine.Register(new FakeState(GameState.MainMenu)));
    }

    [Fact]
    public void Update_BeforeStart_Throws()
    {
        var machine = new GameStateMachine();

        Assert.Throws<InvalidOperationException>(() => machine.Update(0.016f));
    }
}
