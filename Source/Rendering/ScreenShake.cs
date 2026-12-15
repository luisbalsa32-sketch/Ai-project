using System;
using AIGame.Core;
using Microsoft.Xna.Framework;

namespace AIGame.Rendering;

/// <summary>
/// Render-only camera shake. A shake fades out linearly over its duration; a weaker shake never cuts a stronger one
/// short. The offset is picked in <see cref="Update"/> (whole pixels) and only added to the world draw matrix, so
/// aiming, which uses the unshaken camera, is not affected.
/// </summary>
public sealed class ScreenShake
{
    private readonly Random _random;
    private float _strength;
    private float _duration;
    private float _remaining;

    /// <summary>Creates the shake with its own RNG (so it never changes the gameplay random sequence).</summary>
    public ScreenShake(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        _random = random;
    }

    /// <summary>Current draw offset in virtual pixels.</summary>
    public Vector2 Offset { get; private set; }

    /// <summary>Current peak offset, decaying to 0 at the end of the shake.</summary>
    public float CurrentStrength => _remaining > 0f && _duration > 0f ? _strength * (_remaining / _duration) : 0f;

    /// <summary>Starts a shake, unless a stronger one is still running or shaking is disabled.</summary>
    public void Start(float strength, float duration)
    {
        if (!GameConfig.Effects.ScreenShakeEnabled || duration <= 0f || strength < CurrentStrength)
        {
            return;
        }

        _strength = strength;
        _duration = duration;
        _remaining = duration;
    }

    /// <summary>Advances the fade and picks this frame's offset.</summary>
    public void Update(float deltaTime)
    {
        _remaining = MathF.Max(0f, _remaining - deltaTime);
        float strength = CurrentStrength;
        Offset = strength > 0f
            ? new Vector2(MathF.Round(RandomSigned() * strength), MathF.Round(RandomSigned() * strength))
            : Vector2.Zero;
    }

    /// <summary>Stops any shake.</summary>
    public void Reset()
    {
        _remaining = 0f;
        Offset = Vector2.Zero;
    }

    private float RandomSigned() => ((float)_random.NextDouble() * 2f) - 1f;
}
