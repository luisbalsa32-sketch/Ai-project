using AIGame.Core.Enums;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>
/// A dying character's dissolve, played after the enemy itself is already dead and back in its pool. Visual only; owned
/// and reused by <see cref="DeathEffectSystem"/>.
/// </summary>
public sealed class DeathEffect
{
    public bool IsActive { get; private set; }

    public EnemyType Type { get; private set; }

    public Element Element { get; private set; }

    public bool FacingLeft { get; private set; }

    public Vector2 Position { get; private set; }

    public float Time { get; private set; }

    public float Duration { get; private set; }

    public int StageCount { get; private set; }

    /// <summary>Spawn order, so the oldest effect can be recycled.</summary>
    public long Order { get; private set; }

    /// <summary>Dissolve stage shown now, 0 (full sprite) to <see cref="StageCount"/> - 1.</summary>
    public int Stage => StageCount <= 1 || Duration <= 0f
        ? 0
        : System.Math.Min(StageCount - 1, (int)(Time / Duration * StageCount));

    /// <summary>Starts the effect.</summary>
    public void Start(EnemyType type, Element element, bool facingLeft, Vector2 position, float duration, int stageCount, long order)
    {
        Type = type;
        Element = element;
        FacingLeft = facingLeft;
        Position = position;
        Duration = duration;
        StageCount = stageCount;
        Order = order;
        Time = 0f;
        IsActive = true;
    }

    /// <summary>Advances the effect; it ends when its duration has elapsed.</summary>
    public void Update(float deltaTime)
    {
        Time += deltaTime;
        if (Time >= Duration)
        {
            IsActive = false;
        }
    }

    public void Deactivate() => IsActive = false;
}
