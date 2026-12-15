using System;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Systems;

namespace AIGame.UI;

/// <summary>
/// On-screen messages driven by game events: big centred announcements (phase start, phase cleared, boss start,
/// boss defeated) shown one after another with a fade, and small pickup labels (newest at the bottom, oldest
/// dropped when full). Texts are preset strings from GameConfig, so nothing is allocated. Timers only advance
/// through <see cref="Update"/>, which the Playing state calls, so everything freezes while paused.
/// </summary>
public sealed class AnnouncementQueue
{
    private readonly string[] _pending = new string[GameConfig.UI.AnnouncementQueueCapacity];
    private readonly string[] _labels = new string[GameConfig.UI.PickupLabelCapacity];
    private readonly float[] _labelTimes = new float[GameConfig.UI.PickupLabelCapacity];
    private int _pendingStart;
    private int _pendingCount;
    private float _currentElapsed;

    /// <summary>Creates the queue and subscribes to the events that trigger messages.</summary>
    public AnnouncementQueue(PhaseManager phases, PowerUpSystem powerUps, BossController boss)
    {
        ArgumentNullException.ThrowIfNull(phases);
        ArgumentNullException.ThrowIfNull(powerUps);
        ArgumentNullException.ThrowIfNull(boss);

        phases.OnPhaseChanged += HandlePhaseChanged;
        phases.OnBossPhaseStarted += HandleBossPhaseStarted;
        powerUps.OnPickupApplied += HandlePickupApplied;
        boss.OnBossDefeated += HandleBossDefeated;
    }

    /// <summary>The big announcement on screen, or null.</summary>
    public string? Current { get; private set; }

    /// <summary>Opacity of <see cref="Current"/> (fade in, hold, fade out).</summary>
    public float CurrentAlpha
    {
        get
        {
            float remaining = GameConfig.UI.AnnouncementDuration - _currentElapsed;
            float fadeIn = Math.Clamp(_currentElapsed / GameConfig.UI.AnnouncementFadeIn, 0f, 1f);
            float fadeOut = Math.Clamp(remaining / GameConfig.UI.AnnouncementFadeOut, 0f, 1f);
            return MathF.Min(fadeIn, fadeOut);
        }
    }

    /// <summary>Pickup labels on screen; index 0 is the oldest (drawn at the top).</summary>
    public int LabelCount { get; private set; }

    public string GetLabel(int index) => _labels[index];

    /// <summary>Opacity of label <paramref name="index"/> (fades out at the end of its time).</summary>
    public float GetLabelAlpha(int index) => Math.Clamp(_labelTimes[index] / GameConfig.UI.PickupLabelFadeOut, 0f, 1f);

    /// <summary>Clears everything and announces the first phase (new run).</summary>
    public void StartRun()
    {
        Current = null;
        _currentElapsed = 0f;
        _pendingStart = 0;
        _pendingCount = 0;
        LabelCount = 0;
        Enqueue(GameConfig.UI.PhaseNames[(int)PhaseId.Phase1]);
    }

    /// <summary>Advances the fades and shows the next waiting announcement.</summary>
    public void Update(float deltaTime)
    {
        if (Current is not null)
        {
            _currentElapsed += deltaTime;
            if (_currentElapsed >= GameConfig.UI.AnnouncementDuration)
            {
                Current = null;
            }
        }

        if (Current is null && _pendingCount > 0)
        {
            Current = _pending[_pendingStart];
            _pendingStart = (_pendingStart + 1) % _pending.Length;
            _pendingCount--;
            _currentElapsed = 0f;
        }

        UpdateLabels(deltaTime);
    }

    private void UpdateLabels(float deltaTime)
    {
        int kept = 0;
        for (int i = 0; i < LabelCount; i++)
        {
            float time = _labelTimes[i] - deltaTime;
            if (time > 0f)
            {
                _labels[kept] = _labels[i];
                _labelTimes[kept] = time;
                kept++;
            }
        }

        LabelCount = kept;
    }

    private void Enqueue(string text)
    {
        if (_pendingCount == _pending.Length)
        {
            _pendingStart = (_pendingStart + 1) % _pending.Length;
            _pendingCount--;
        }

        _pending[(_pendingStart + _pendingCount) % _pending.Length] = text;
        _pendingCount++;
    }

    private void AddLabel(string text)
    {
        if (LabelCount == _labels.Length)
        {
            for (int i = 1; i < LabelCount; i++)
            {
                _labels[i - 1] = _labels[i];
                _labelTimes[i - 1] = _labelTimes[i];
            }

            LabelCount--;
        }

        _labels[LabelCount] = text;
        _labelTimes[LabelCount] = GameConfig.UI.PickupLabelDuration;
        LabelCount++;
    }

    private void HandlePhaseChanged(PhaseId oldPhase, PhaseId newPhase)
    {
        Enqueue(GameConfig.UI.PhaseClearedTexts[(int)oldPhase]);
        if (newPhase != PhaseId.Boss)
        {
            Enqueue(GameConfig.UI.PhaseNames[(int)newPhase]);
        }
    }

    private void HandleBossPhaseStarted() => Enqueue(GameConfig.UI.BossStartText);

    private void HandleBossDefeated() => Enqueue(GameConfig.UI.BossDefeatedText);

    private void HandlePickupApplied(PickupContent content) =>
        AddLabel(content.Kind == PickupKind.TimedPowerUp
            ? GameConfig.UI.PowerUpPickupLabels[(int)content.PowerUp]
            : GameConfig.UI.ElementPickupLabels[(int)content.Element]);
}
