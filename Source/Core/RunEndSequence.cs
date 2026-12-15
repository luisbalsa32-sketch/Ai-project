using AIGame.Core.Enums;

namespace AIGame.Core;

/// <summary>
/// Decides when the run ends. The outcome is evaluated exactly as <see cref="RunOutcome.Evaluate"/> does (Game Over is
/// immediate); a Victory is decided the moment its condition becomes true, then the Victory screen waits
/// <c>victoryDelay</c> seconds while the game is frozen, so the boss's death can be seen.
/// </summary>
public sealed class RunEndSequence
{
    private readonly float _victoryDelay;
    private float _remaining;

    /// <summary>Creates the sequence. A delay of 0 or less shows the Victory screen immediately.</summary>
    public RunEndSequence(float victoryDelay)
    {
        _victoryDelay = victoryDelay;
    }

    /// <summary>True between the Victory condition and the Victory screen: gameplay must not update.</summary>
    public bool IsVictoryPending { get; private set; }

    /// <summary>
    /// Evaluates the run after a gameplay frame. Returns the state to change to now (GameOver, or Victory when there is
    /// no delay), or Playing while the run goes on or the Victory delay has just started.
    /// </summary>
    public GameState Evaluate(bool playerAlive, bool bossDefeated, int enemiesAlive)
    {
        GameState outcome = RunOutcome.Evaluate(playerAlive, bossDefeated, enemiesAlive);
        if (outcome != GameState.Victory || _victoryDelay <= 0f)
        {
            return outcome;
        }

        IsVictoryPending = true;
        _remaining = _victoryDelay;
        return GameState.Playing;
    }

    /// <summary>Advances the Victory delay. Returns Victory when it has elapsed, otherwise Playing.</summary>
    public GameState UpdatePending(float deltaTime)
    {
        if (!IsVictoryPending)
        {
            return GameState.Playing;
        }

        _remaining -= deltaTime;
        if (_remaining > 0f)
        {
            return GameState.Playing;
        }

        IsVictoryPending = false;
        return GameState.Victory;
    }

    /// <summary>New run: no pending Victory.</summary>
    public void Reset()
    {
        IsVictoryPending = false;
        _remaining = 0f;
    }
}
