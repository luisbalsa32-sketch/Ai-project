namespace AIGame.Core;

/// <summary>Combat and movement stats of an enemy or the boss. Ranges are in virtual pixels; zero means "not used".</summary>
/// <param name="MaxHp">Maximum hit points.</param>
/// <param name="Damage">Flat damage dealt to the player per hit.</param>
/// <param name="AttacksPerSecond">Attack rate.</param>
/// <param name="MoveSpeed">Movement speed in pixels per second.</param>
/// <param name="MeleeRange">Distance at which a melee attack lands.</param>
/// <param name="RangedAttackRange">Distance at which a ranged attack is fired.</param>
/// <param name="RangedAttackCooldown">Extra cooldown of the long-range attack in seconds (Demon only).</param>
/// <param name="KeepDistance">Distance a ranged enemy tries to keep from the player.</param>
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
    float ColliderRadius);
