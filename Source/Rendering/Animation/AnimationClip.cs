using System;

namespace AIGame.Rendering.Animation;

/// <summary>
/// Timing of one animation: how many frames, how long each lasts and whether it loops. It holds no textures, so the
/// same clip drives procedurally generated frames today and real spritesheet frames later.
/// </summary>
public sealed class AnimationClip
{
    private readonly float[] _frameDurations;

    /// <summary>Creates a clip from per-frame durations (seconds). Distance-driven clips (Move) ignore them.</summary>
    public AnimationClip(float[] frameDurations, bool loop)
    {
        ArgumentNullException.ThrowIfNull(frameDurations);
        if (frameDurations.Length == 0)
        {
            throw new ArgumentException("A clip needs at least one frame.", nameof(frameDurations));
        }

        _frameDurations = (float[])frameDurations.Clone();
        Loop = loop;
        float total = 0f;
        foreach (float duration in _frameDurations)
        {
            total += duration;
        }

        TotalDuration = total;
    }

    public int FrameCount => _frameDurations.Length;

    public bool Loop { get; }

    public float TotalDuration { get; }

    public float GetFrameDuration(int frame) => _frameDurations[frame];
}
