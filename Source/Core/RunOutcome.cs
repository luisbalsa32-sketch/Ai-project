using AIGame.Core.Enums;

namespace AIGame.Core;

/// <summary>End-of-frame rule that decides whether the run is over.</summary>
public static class RunOutcome
{
    /// <summary>
    /// GameOver when the player is dead (checked first, so it wins over Victory in the same frame), Victory when
    /// Lethora is dead and no enemy is alive, otherwise Playing (the run goes on).
    /// </summary>
    public static GameState Evaluate(bool playerAlive, bool bossDefeated, int enemiesAlive)
    {
        if (!playerAlive)
        {
            return GameState.GameOver;
        }

        return bossDefeated && enemiesAlive == 0 ? GameState.Victory : GameState.Playing;
    }
}
