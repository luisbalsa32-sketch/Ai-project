using System;
using AIGame.Core.Enums;

namespace AIGame.Core;

/// <summary>Data of one run phase.</summary>
/// <param name="Duration">Length of the phase in seconds; 0 means untimed (boss phase).</param>
/// <param name="Intensity">Enemy intensity, used to size spawn groups.</param>
/// <param name="OrcWeight">Chance in whole percent that a spawned enemy is an Orc.</param>
/// <param name="DemonWeight">Chance in whole percent that a spawned enemy is a Demon.</param>
/// <param name="DragonWeight">Chance in whole percent that a spawned enemy is a Dragon.</param>
/// <param name="DropChance">Chance (0..1) that a dying enemy drops a pickup.</param>
/// <param name="GroupInterval">Minimum seconds between two group spawns.</param>
public readonly record struct PhaseDefinition(
    float Duration,
    float Intensity,
    int OrcWeight,
    int DemonWeight,
    int DragonWeight,
    float DropChance,
    float GroupInterval)
{
    /// <summary>True for phases that end when their timer runs out.</summary>
    public bool IsTimed => Duration > 0f;

    /// <summary>Sum of the spawn weights (100 when the data is valid).</summary>
    public int TotalSpawnWeight => OrcWeight + DemonWeight + DragonWeight;

    /// <summary>Spawn weight of the given enemy type.</summary>
    public int GetSpawnWeight(EnemyType type) => type switch
    {
        EnemyType.Orc => OrcWeight,
        EnemyType.Demon => DemonWeight,
        EnemyType.Dragon => DragonWeight,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown enemy type."),
    };
}
