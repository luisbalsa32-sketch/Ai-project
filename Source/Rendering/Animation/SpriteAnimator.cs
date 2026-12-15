using System;
using AIGame.Core;
using AIGame.Core.Enums;
using Microsoft.Xna.Framework;

namespace AIGame.Rendering.Animation;

/// <summary>
/// Animation state of one character, stored inside the entity (a struct: no allocation, reset on reuse). Pure logic:
/// it reads clip timing from an <see cref="AnimationClipSet"/> and never touches textures.
/// <list type="bullet">
/// <item>Idle / Move are the base state. Move advances by distance (one cycle per stride), so feet never slide.</item>
/// <item>Attack / Cast play once over the base state; a new trigger restarts the clip (never queued).</item>
/// <item>Hurt only adds a whole-pixel shake for its duration; the base or action frames keep playing.</item>
/// </list>
/// Priority of <see cref="State"/>: Attack/Cast, then Hurt, then Move, then Idle.
/// </summary>
public struct SpriteAnimator
{
    private AnimationState _baseState;
    private int _baseFrame;
    private float _baseTime;
    private float _moveProgress;
    private bool _actionActive;
    private AnimationState _actionState;
    private int _actionFrame;
    private float _actionTime;
    private float _hurtRemaining;
    private float _hurtElapsed;
    private float _clock;
    private Vector2 _previousPosition;

    /// <summary>True when the art (which faces right) is drawn flipped.</summary>
    public bool FacingLeft { get; set; }

    /// <summary>The state by priority: Attack/Cast, then Hurt, then Move, then Idle.</summary>
    public readonly AnimationState State =>
        _actionActive ? _actionState : _hurtRemaining > 0f ? AnimationState.Hurt : _baseState;

    /// <summary>The clip whose frame is shown: the action if one plays, otherwise Idle or Move (Hurt has no frames).</summary>
    public readonly AnimationState FrameState => _actionActive ? _actionState : _baseState;

    /// <summary>Frame index within <see cref="FrameState"/>'s clip.</summary>
    public readonly int FrameIndex => _actionActive ? _actionFrame : _baseFrame;

    /// <summary>Position within the Move cycle, 0 (inclusive) to 1 (exclusive).</summary>
    public readonly float MoveProgress => _moveProgress;

    /// <summary>Seconds in the current frame of the time-driven clip shown.</summary>
    public readonly float StateTime => _actionActive ? _actionTime : _baseTime;

    /// <summary>Animation clock (wraps), used for the hover bob and Lethora's aura.</summary>
    public readonly float Clock => _clock;

    /// <summary>Clears everything for a new life of the entity at <paramref name="position"/>.</summary>
    public void Reset(Vector2 position, bool facingLeft)
    {
        this = default;
        _baseState = AnimationState.Idle;
        _previousPosition = position;
        FacingLeft = facingLeft;
    }

    /// <summary>Updates from the entity's position this frame (the velocity is the change since the last update).</summary>
    public void UpdateFromPosition(AnimationClipSet clips, AnimationProfile profile, float deltaTime, Vector2 position)
    {
        Vector2 velocity = deltaTime > 0f ? (position - _previousPosition) / deltaTime : Vector2.Zero;
        _previousPosition = position;
        Update(clips, profile, deltaTime, velocity);
    }

    /// <summary>Advances every timer. Idle and actions use deltaTime (remainder carried); Move uses velocity * deltaTime.</summary>
    public void Update(AnimationClipSet clips, AnimationProfile profile, float deltaTime, Vector2 velocity)
    {
        if (!(deltaTime > 0f) || !float.IsFinite(deltaTime))
        {
            return;
        }

        _clock += deltaTime;
        if (_clock >= GameConfig.Time.AnimationClockWrap)
        {
            _clock -= GameConfig.Time.AnimationClockWrap;
        }

        if (_hurtRemaining > 0f)
        {
            _hurtRemaining = MathF.Max(0f, _hurtRemaining - deltaTime);
            _hurtElapsed += deltaTime;
        }

        UpdateAction(clips, deltaTime);
        UpdateBase(clips, profile, deltaTime, velocity);
    }

    /// <summary>Starts (or restarts) the Attack clip, or the Cast clip for <see cref="AttackKind.Cast"/> if the set has one.</summary>
    public void Trigger(AnimationClipSet clips, AttackKind kind)
    {
        if (kind == AttackKind.Cast && clips.Cast is null)
        {
            return;
        }

        _actionActive = true;
        _actionState = kind == AttackKind.Cast ? AnimationState.Cast : AnimationState.Attack;
        _actionFrame = 0;
        _actionTime = 0f;
    }

    /// <summary>Starts (or restarts) the hurt shake.</summary>
    public void TriggerHurt(AnimationProfile profile)
    {
        _hurtRemaining = profile.HurtDuration;
        _hurtElapsed = 0f;
    }

    /// <summary>Pixels the sprite is raised by the hover bob (0 for non-hover characters).</summary>
    public readonly int GetHoverHeight(AnimationProfile profile)
    {
        if (profile.HoverAmplitude <= 0 || profile.HoverPeriod <= 0f)
        {
            return 0;
        }

        float phase = _clock / profile.HoverPeriod * MathHelper.TwoPi;
        return (int)MathF.Round(profile.HoverAmplitude * (0.5f - (0.5f * MathF.Cos(phase))));
    }

    /// <summary>Whole-pixel draw offset: the hover bob (up) and the hurt shake (left / right).</summary>
    public readonly Point GetDrawOffset(AnimationProfile profile)
    {
        int shake = 0;
        if (_hurtRemaining > 0f)
        {
            int step = (int)(_hurtElapsed / GameConfig.Animation.HurtShakeInterval);
            shake = step % 2 == 0 ? profile.HurtAmplitude : -profile.HurtAmplitude;
        }

        return new Point(shake, -GetHoverHeight(profile));
    }

    private void UpdateAction(AnimationClipSet clips, float deltaTime)
    {
        if (!_actionActive)
        {
            return;
        }

        AnimationClip? clip = _actionState == AnimationState.Cast ? clips.Cast : clips.Attack;
        if (clip is null)
        {
            _actionActive = false;
            return;
        }

        _actionTime += deltaTime;
        while (_actionActive && _actionTime >= clip.GetFrameDuration(_actionFrame))
        {
            _actionTime -= clip.GetFrameDuration(_actionFrame);
            _actionFrame++;
            if (_actionFrame >= clip.FrameCount)
            {
                _actionActive = false;
                _actionFrame = 0;
                _actionTime = 0f;
            }
        }
    }

    private void UpdateBase(AnimationClipSet clips, AnimationProfile profile, float deltaTime, Vector2 velocity)
    {
        float speed = velocity.Length();
        bool moving = float.IsFinite(speed) && speed >= GameConfig.Animation.StoppedSpeedThreshold;
        AnimationState wanted = moving ? AnimationState.Move : AnimationState.Idle;
        if (wanted != _baseState)
        {
            _baseState = wanted;
            _baseFrame = 0;
            _baseTime = 0f;
            _moveProgress = 0f;
        }

        if (moving)
        {
            AdvanceMove(clips, speed * deltaTime);
        }
        else
        {
            AdvanceIdle(clips.Idle, deltaTime, profile);
        }
    }

    private void AdvanceMove(AnimationClipSet clips, float distance)
    {
        if (clips.StrideLength <= 0f)
        {
            return;
        }

        _moveProgress += distance / clips.StrideLength;
        _moveProgress -= MathF.Floor(_moveProgress);
        _baseFrame = Math.Min(clips.Move.FrameCount - 1, (int)(_moveProgress * clips.Move.FrameCount));
    }

    private void AdvanceIdle(AnimationClip idle, float deltaTime, AnimationProfile profile)
    {
        if (profile.IdlePeriod <= 0f)
        {
            return;
        }

        _baseTime += deltaTime;
        while (_baseTime >= idle.GetFrameDuration(_baseFrame))
        {
            _baseTime -= idle.GetFrameDuration(_baseFrame);
            _baseFrame = (_baseFrame + 1) % idle.FrameCount;
        }
    }
}
