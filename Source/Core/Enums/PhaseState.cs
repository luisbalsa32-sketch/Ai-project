namespace AIGame.Core.Enums;

/// <summary>What the phase manager is doing.</summary>
public enum PhaseState
{
    /// <summary>The phase timer is counting and enemies spawn.</summary>
    Running,

    /// <summary>The timer ended: spawning stopped, waiting until every enemy is dead.</summary>
    WaitingForClear,

    /// <summary>Boss phase (placeholder for now): no timer, normal spawning disabled.</summary>
    Boss,
}
