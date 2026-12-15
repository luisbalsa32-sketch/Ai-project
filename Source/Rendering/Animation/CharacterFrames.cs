using System;
using AIGame.Core.Enums;

namespace AIGame.Rendering.Animation;

/// <summary>
/// The drawable frames of one character: one sprite array per clip (with silhouettes) and the dissolve stages. All share
/// one canvas size and origin. Built today from <see cref="FrameImageSet"/>; a spritesheet loader could build the same
/// object, and the renderers would not change.
/// </summary>
public sealed class CharacterFrames : IDisposable
{
    private readonly Sprite[] _idle;
    private readonly Sprite[] _move;
    private readonly Sprite[] _attack;
    private readonly Sprite[]? _cast;
    private readonly Sprite[] _dissolve;

    /// <summary>Wraps the frames. <paramref name="bodyTopOffset"/> is the rows from the body's top down to the origin.</summary>
    public CharacterFrames(Sprite[] idle, Sprite[] move, Sprite[] attack, Sprite[]? cast, Sprite[] dissolve, int bodyTopOffset)
    {
        _idle = idle;
        _move = move;
        _attack = attack;
        _cast = cast;
        _dissolve = dissolve;
        BodyTopOffset = bodyTopOffset;
    }

    /// <summary>The still frame (Idle frame 0), drawn when animations are off.</summary>
    public Sprite Frame0 => _idle[0];

    /// <summary>Rows from the top of the body (not the padded canvas) down to the origin: the HP bar sits above it.</summary>
    public int BodyTopOffset { get; }

    public int DissolveStageCount => _dissolve.Length;

    /// <summary>The frame of a clip; Hurt and unknown states show Idle, a missing Cast shows Idle frame 0.</summary>
    public Sprite GetFrame(AnimationState clip, int frameIndex) => clip switch
    {
        AnimationState.Move => Pick(_move, frameIndex),
        AnimationState.Attack => Pick(_attack, frameIndex),
        AnimationState.Cast => _cast is null ? _idle[0] : Pick(_cast, frameIndex),
        _ => Pick(_idle, frameIndex),
    };

    /// <summary>Dissolve stage 0 (full) to <see cref="DissolveStageCount"/> - 1.</summary>
    public Sprite GetDissolveStage(int stage) => _dissolve[Math.Clamp(stage, 0, _dissolve.Length - 1)];

    public void Dispose()
    {
        DisposeAll(_idle);
        DisposeAll(_move);
        DisposeAll(_attack);
        if (_cast is not null)
        {
            DisposeAll(_cast);
        }

        DisposeAll(_dissolve);
    }

    private static Sprite Pick(Sprite[] frames, int index) => frames[(int)((uint)index % (uint)frames.Length)];

    private static void DisposeAll(Sprite[] sprites)
    {
        foreach (Sprite sprite in sprites)
        {
            sprite.Dispose();
        }
    }
}
