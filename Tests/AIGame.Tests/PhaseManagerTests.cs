using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;

namespace AIGame.Tests;

public class PhaseManagerTests
{
    // A power of two, so the timer adds up exactly to 120 s.
    private const float Step = 0.5f;

    private static void Run(PhaseManager phases, float seconds, int enemiesAlive)
    {
        int steps = (int)MathF.Round(seconds / Step);
        for (int i = 0; i < steps; i++)
        {
            phases.Update(Step, enemiesAlive);
        }
    }

    private static void ClearPhase(PhaseManager phases)
    {
        phases.SkipToWaitingForClear();
        phases.Update(Step, enemiesAlive: 0);
    }

    [Fact]
    public void StartsInPhase1_Running_WithTimerAtZero()
    {
        var phases = new PhaseManager(new Player());

        Assert.Equal(PhaseId.Phase1, phases.CurrentPhase);
        Assert.Equal(PhaseState.Running, phases.State);
        Assert.Equal(0f, phases.PhaseElapsed);
        Assert.Equal(GameConfig.Phases.NormalPhaseDuration, phases.PhaseDuration);
        Assert.Equal(0.4f, phases.CurrentIntensity);
        Assert.True(phases.IsSpawningAllowed);
    }

    [Fact]
    public void TimerEnd_StopsSpawning_AndWaitsWhileEnemiesAreAlive()
    {
        var phases = new PhaseManager(new Player());

        Run(phases, 119.5f, enemiesAlive: 3);
        Assert.Equal(PhaseState.Running, phases.State);

        Run(phases, 0.5f, enemiesAlive: 3);
        Assert.Equal(PhaseState.WaitingForClear, phases.State);
        Assert.False(phases.IsSpawningAllowed);

        Run(phases, 300f, enemiesAlive: 1);
        Assert.Equal(PhaseId.Phase1, phases.CurrentPhase);
        Assert.Equal(PhaseState.WaitingForClear, phases.State);
    }

    [Fact]
    public void FieldCleared_StartsNextPhase_WithItsTimerAtZero()
    {
        var phases = new PhaseManager(new Player());
        Run(phases, 120f, enemiesAlive: 2);

        phases.Update(Step, enemiesAlive: 0);

        Assert.Equal(PhaseId.Phase2, phases.CurrentPhase);
        Assert.Equal(PhaseState.Running, phases.State);
        Assert.Equal(0f, phases.PhaseElapsed);
        Assert.Equal(0.6f, phases.CurrentIntensity);
    }

    [Fact]
    public void PhaseChange_AppliesNewStats_RefillsHp_AndKeepsElement()
    {
        var player = new Player { Element = Element.Lightning };
        var phases = new PhaseManager(player);
        player.TakeDamage(100f);

        ClearPhase(phases);
        Assert.Equal(700f, player.MaxHp);
        Assert.Equal(700f, player.Hp);
        Assert.Equal(400f, player.Stats.BaseDamage);
        Assert.Equal(Element.Lightning, player.Element);

        ClearPhase(phases);
        Assert.Equal(1500f, player.Hp);
        Assert.Equal(700f, player.Stats.BaseDamage);
        Assert.Equal(Element.Lightning, player.Element);
    }

    [Fact]
    public void AfterPhase3_EntersBossPlaceholder_WithEvents_AndNoSpawning()
    {
        var player = new Player();
        var phases = new PhaseManager(player);
        var changes = new List<(PhaseId Old, PhaseId New)>();
        int bossStarts = 0;
        phases.OnPhaseChanged += (oldPhase, newPhase) => changes.Add((oldPhase, newPhase));
        phases.OnBossPhaseStarted += () => bossStarts++;

        ClearPhase(phases);
        ClearPhase(phases);
        player.TakeDamage(500f);
        ClearPhase(phases);
        Run(phases, 1000f, enemiesAlive: 0);

        Assert.Equal(
            new[] { (PhaseId.Phase1, PhaseId.Phase2), (PhaseId.Phase2, PhaseId.Phase3), (PhaseId.Phase3, PhaseId.Boss) },
            changes);
        Assert.Equal(1, bossStarts);
        Assert.Equal(PhaseId.Boss, phases.CurrentPhase);
        Assert.Equal(PhaseState.Boss, phases.State);
        Assert.False(phases.IsSpawningAllowed);
        Assert.Equal(1500f, player.Hp);
        Assert.Equal(700f, player.Stats.BaseDamage);
    }

    [Fact]
    public void Reset_ReturnsToPhase1_WithoutEvents()
    {
        var phases = new PhaseManager(new Player());
        ClearPhase(phases);
        Run(phases, 10f, enemiesAlive: 0);
        int changes = 0;
        phases.OnPhaseChanged += (_, _) => changes++;

        phases.Reset();

        Assert.Equal(PhaseId.Phase1, phases.CurrentPhase);
        Assert.Equal(PhaseState.Running, phases.State);
        Assert.Equal(0f, phases.PhaseElapsed);
        Assert.Equal(0, changes);
    }
}
