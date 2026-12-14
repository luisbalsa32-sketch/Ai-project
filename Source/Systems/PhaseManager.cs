using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;

namespace AIGame.Systems;

/// <summary>
/// Runs the phase flow: Phase 1-3 timers, waiting for the field to be cleared, and the boss phase.
/// The timer only advances through <see cref="Update"/>, so it freezes whenever the Playing state is paused.
/// </summary>
public sealed class PhaseManager
{
    private readonly Player _player;

    /// <summary>Creates the manager for <paramref name="player"/>, starting at Phase 1.</summary>
    public PhaseManager(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        _player = player;
        Reset();
    }

    /// <summary>Raised after every phase change (old phase, new phase), once the player stats are applied.</summary>
    public event Action<PhaseId, PhaseId>? OnPhaseChanged;

    /// <summary>Raised when the boss phase starts, after <see cref="OnPhaseChanged"/>.</summary>
    public event Action? OnBossPhaseStarted;

    public PhaseId CurrentPhase { get; private set; }

    public PhaseState State { get; private set; }

    /// <summary>Seconds spent in the current phase while Running (does not grow while waiting for the clear).</summary>
    public float PhaseElapsed { get; private set; }

    /// <summary>Duration of the current phase in seconds; 0 for the untimed boss phase.</summary>
    public float PhaseDuration { get; private set; }

    /// <summary>Data of the current phase.</summary>
    public PhaseDefinition CurrentDefinition => GameConfig.Phases.GetDefinition(CurrentPhase);

    public float CurrentIntensity => CurrentDefinition.Intensity;

    /// <summary>Seconds left on the phase timer (0 once it ran out or for the boss phase).</summary>
    public float TimeRemaining => MathF.Max(0f, PhaseDuration - PhaseElapsed);

    /// <summary>True only while a normal phase's timer is running.</summary>
    public bool IsSpawningAllowed => State == PhaseState.Running && CurrentPhase != PhaseId.Boss;

    /// <summary>Back to Phase 1 with the timer at 0. Raises no events; the player is reset separately.</summary>
    public void Reset() => Begin(PhaseId.Phase1);

    /// <summary>Advances the timer, or moves to the next phase once the field is clear.</summary>
    /// <param name="deltaTime">Frame time in seconds.</param>
    /// <param name="enemiesAlive">Living enemies on the field, group members and debug spawns alike.</param>
    public void Update(float deltaTime, int enemiesAlive)
    {
        switch (State)
        {
            case PhaseState.Running:
                PhaseElapsed = MathF.Min(PhaseElapsed + deltaTime, PhaseDuration);
                if (PhaseElapsed >= PhaseDuration)
                {
                    State = PhaseState.WaitingForClear;
                }

                break;

            case PhaseState.WaitingForClear:
                if (enemiesAlive == 0)
                {
                    AdvancePhase();
                }

                break;
        }
    }

    /// <summary>Ends the current phase's timer now (debug). Does nothing outside Running.</summary>
    public void SkipToWaitingForClear()
    {
        if (State != PhaseState.Running)
        {
            return;
        }

        PhaseElapsed = PhaseDuration;
        State = PhaseState.WaitingForClear;
    }

    private void AdvancePhase()
    {
        PhaseId oldPhase = CurrentPhase;
        PhaseId newPhase = oldPhase + 1;

        Begin(newPhase);

        // New max HP and damage, HP refilled; the element is kept by SetPhase.
        _player.SetPhase(newPhase);
        LogPhaseChanged(oldPhase, newPhase);
        OnPhaseChanged?.Invoke(oldPhase, newPhase);

        if (newPhase == PhaseId.Boss)
        {
            OnBossPhaseStarted?.Invoke();
        }
    }

    private void Begin(PhaseId phase)
    {
        CurrentPhase = phase;
        PhaseElapsed = 0f;
        PhaseDefinition definition = GameConfig.Phases.GetDefinition(phase);
        PhaseDuration = GetEffectiveDuration(definition);
        State = definition.IsTimed ? PhaseState.Running : PhaseState.Boss;
    }

    [System.Diagnostics.Conditional("DEBUG")]
    private void LogPhaseChanged(PhaseId oldPhase, PhaseId newPhase) =>
        System.Diagnostics.Debug.WriteLine(
            $"[Phase] {oldPhase} -> {newPhase}: max HP {_player.MaxHp}, damage {_player.Stats.BaseDamage}, element {_player.Element}");

    private static float GetEffectiveDuration(PhaseDefinition definition)
    {
        if (!definition.IsTimed)
        {
            return GameConfig.Phases.UntimedDuration;
        }

#if DEBUG
        if (GameConfig.Phases.DebugPhaseDurationOverride is float overrideDuration)
        {
            return overrideDuration;
        }
#endif

        return definition.Duration;
    }
}
