namespace AIGame.Core.Enums;

/// <summary>How a character's procedural animation moves (see GameConfig.Animation).</summary>
public enum AnimationArchetype
{
    /// <summary>Footsteps: contact squash and a bob with a lean on the passing frames.</summary>
    Walker,

    /// <summary>Like <see cref="Walker"/> with a slower cycle, a deeper squash and a bigger bob (stomping).</summary>
    Heavy,

    /// <summary>Flying or floating: a vertical hover bob and a small stretch cycle instead of footsteps.</summary>
    Hover,
}
