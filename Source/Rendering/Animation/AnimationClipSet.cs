using AIGame.Core;

namespace AIGame.Rendering.Animation;

/// <summary>The clips of one character (from its <see cref="AnimationProfile"/>) and the frame counts the generator produces.</summary>
public sealed class AnimationClipSet
{
    public const int IdleFrameCount = 2;
    public const int MoveFrameCount = 4;
    public const int AttackFrameCount = 3;
    public const int CastFrameCount = 2;

    /// <summary>Builds the clips of a profile. Cast exists only when the profile has a cast duration.</summary>
    public AnimationClipSet(AnimationProfile profile)
    {
        float idleFrame = profile.IdlePeriod / IdleFrameCount;
        Idle = new AnimationClip(new[] { idleFrame, idleFrame }, loop: true);

        // Distance-driven: the durations are unused, see SpriteAnimator.
        Move = new AnimationClip(new float[MoveFrameCount], loop: true);
        StrideLength = profile.StrideLength;

        float windUp = profile.AttackDuration * profile.AttackWindUpShare;
        float strike = profile.AttackDuration * profile.AttackStrikeShare;
        Attack = new AnimationClip(new[] { windUp, strike, profile.AttackDuration - windUp - strike }, loop: false);

        if (profile.CastDuration > 0f)
        {
            float castFrame = profile.CastDuration / CastFrameCount;
            Cast = new AnimationClip(new[] { castFrame, castFrame }, loop: false);
        }
    }

    public AnimationClip Idle { get; }

    /// <summary>Advanced by distance: one full cycle every <see cref="StrideLength"/> pixels.</summary>
    public AnimationClip Move { get; }

    public AnimationClip Attack { get; }

    /// <summary>The short firing pulse, or null for characters that never cast (Melee and Ranged use Attack).</summary>
    public AnimationClip? Cast { get; }

    public float StrideLength { get; }
}
