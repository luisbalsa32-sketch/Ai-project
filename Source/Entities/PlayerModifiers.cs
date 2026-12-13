namespace AIGame.Entities;

/// <summary>
/// Bonuses applied on top of the player's phase stats. Timed power-ups will write these later;
/// with the defaults the player fires one straight projectile at base rate and damage.
/// </summary>
public sealed class PlayerModifiers
{
    /// <summary>Additive attack-rate bonus (0.25 = +25%).</summary>
    public float FireRateBonus { get; set; }

    /// <summary>Additive damage bonus (0.25 = +25%).</summary>
    public float DamageBonus { get; set; }

    /// <summary>Projectiles fired in addition to the first one, as a fan.</summary>
    public int ExtraProjectiles { get; set; }

    /// <summary>Removes every bonus.</summary>
    public void Reset()
    {
        FireRateBonus = 0f;
        DamageBonus = 0f;
        ExtraProjectiles = 0;
    }
}
