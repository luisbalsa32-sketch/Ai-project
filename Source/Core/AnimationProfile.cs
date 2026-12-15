using AIGame.Core.Enums;

namespace AIGame.Core;

/// <summary>
/// Procedural animation values of one character (pixels are virtual pixels at the sprite's target height, times in
/// seconds). Visual only. Deformations are whole rows, columns and pixels, so keep them small (1 to 3 px).
/// </summary>
public sealed record AnimationProfile
{
    public AnimationArchetype Archetype { get; init; }

    /// <summary>Distance travelled in one full Move cycle (4 frames). Larger = slower steps at the same speed.</summary>
    public float StrideLength { get; init; }

    /// <summary>Walkers: pixels the body rises on the passing frames.</summary>
    public int MoveBobHeight { get; init; }

    /// <summary>Pixels the top of the sprite shifts on the passing frames (Hover: the constant forward lean).</summary>
    public int MoveLean { get; init; }

    /// <summary>Rows removed on the contact frames (Hover: rows of the stretch cycle).</summary>
    public int MoveSquashRows { get; init; }

    /// <summary>Duration of one full breathing cycle (2 frames).</summary>
    public float IdlePeriod { get; init; }

    /// <summary>Rows of the breathing squash (Hover: of the stretch).</summary>
    public int IdleAmplitude { get; init; }

    /// <summary>Hover: pixels the sprite rises at the top of the hover bob (0 = no hover).</summary>
    public int HoverAmplitude { get; init; }

    /// <summary>Hover: duration of one full hover bob.</summary>
    public float HoverPeriod { get; init; }

    /// <summary>Total duration of the Attack clip (wind-up, strike, recover).</summary>
    public float AttackDuration { get; init; }

    /// <summary>Share of <see cref="AttackDuration"/> of the wind-up frame (0..1).</summary>
    public float AttackWindUpShare { get; init; }

    /// <summary>Share of <see cref="AttackDuration"/> of the strike frame (0..1); recover gets the rest.</summary>
    public float AttackStrikeShare { get; init; }

    /// <summary>Pixels of lean back (wind-up) and forward (strike).</summary>
    public int AttackLean { get; init; }

    /// <summary>Rows removed on the wind-up.</summary>
    public int AttackSquashRows { get; init; }

    /// <summary>Rows added on the strike.</summary>
    public int AttackStretchRows { get; init; }

    /// <summary>Duration of the Cast pulse (0 = no Cast clip).</summary>
    public float CastDuration { get; init; }

    /// <summary>Rows added on the Cast pulse.</summary>
    public int CastStretchRows { get; init; }

    /// <summary>Duration of the hurt shake after a hit.</summary>
    public float HurtDuration { get; init; }

    /// <summary>Pixels of the hurt shake (alternating left and right).</summary>
    public int HurtAmplitude { get; init; }
}
