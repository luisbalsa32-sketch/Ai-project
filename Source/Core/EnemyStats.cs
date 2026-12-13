namespace AIGame.Core;

/// <summary>Combat and movement stats of an enemy or the boss. Ranges are in virtual pixels; zero means "not used".</summary>
/// <param name="MaxHp">Maximum hit points.</param>
/// <param name="Damage">Flat damage dealt to the player per hit.</param>
/// <param name="AttacksPerSecond">Attack rate.</param>
/// <param name="MoveSpeed">Movement speed in pixels per second.</param>
/// <param name="MeleeRange">Distance between the collider edges at which a melee attack lands.</param>
/// <param name="RangedAttackRange">Centre-to-centre distance at which a ranged attack is fired.</param>
/// <param name="RangedAttackCooldown">Extra cooldown of the long-range attack in seconds (Demon only).</param>
/// <param name="KeepDistance">Centre-to-centre distance a ranged enemy tries to keep from the player.</param>
/// <param name="KeepDistanceTolerance">How far it may drift from <paramref name="KeepDistance"/> before it moves again.</param>
/// <param name="ColliderRadius">Radius of the circle collider.</param>
public readonly record struct EnemyStats(
    int MaxHp,
    float Damage,
    float AttacksPerSecond,
    float MoveSpeed,
    float MeleeRange,
    float RangedAttackRange,
    float RangedAttackCooldown,
    float KeepDistance,
    float KeepDistanceTolerance,
    float ColliderRadius);
