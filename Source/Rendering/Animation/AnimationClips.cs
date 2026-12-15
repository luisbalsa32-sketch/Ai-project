using System;
using AIGame.Core;
using AIGame.Core.Enums;

namespace AIGame.Rendering.Animation;

/// <summary>The clip set of every character, built once from GameConfig.Animation.</summary>
public static class AnimationClips
{
    public static readonly AnimationClipSet Mage = new(GameConfig.Animation.Mage);
    public static readonly AnimationClipSet Orc = new(GameConfig.Animation.Orc);
    public static readonly AnimationClipSet Demon = new(GameConfig.Animation.Demon);
    public static readonly AnimationClipSet Dragon = new(GameConfig.Animation.Dragon);
    public static readonly AnimationClipSet Lethora = new(GameConfig.Animation.Lethora);

    /// <summary>Clip set of an enemy type (Lethora included).</summary>
    public static AnimationClipSet GetEnemy(EnemyType type) => type switch
    {
        EnemyType.Orc => Orc,
        EnemyType.Demon => Demon,
        EnemyType.Dragon => Dragon,
        EnemyType.Lethora => Lethora,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown enemy type."),
    };
}
