namespace AIGame.Entities;

/// <summary>
/// Bonuses applied on top of the player's phase stats, written by PowerUpSystem from the active stacks.
/// With the defaults the player fires one straight projectile at base rate and damage.
/// </summary>
public sealed class PlayerModifiers
{
    /// <summary>Additive attack-rate bonus (0.25 = +25%).</summary>
    public float FireRateBonus { get; set; }

    /// <summary>Additive damage bonus (0.25 = +25%).</summary>
    public float DamageBonus { get; set; }

    /// <summary>Projectiles fired in addition to the first one, as a fan.</summary>
    public int ExtraProjectiles { get; set; }

    /// <summary>Clones around the player; each fires in the direction of its own slot (CloneSlots).</summary>
    public int CloneCount { get; set; }

    /// <summary>Removes every bonus.</summary>
    public void Reset()
    {
        FireRateBonus = 0f;
        DamageBonus = 0f;
        ExtraProjectiles = 0;
        CloneCount = 0;
    }
}
