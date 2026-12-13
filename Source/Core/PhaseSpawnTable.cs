namespace AIGame.Core;

/// <summary>Per-phase spawn probabilities (rolled per enemy) and the drop chance on enemy death. Values are 0..1.</summary>
/// <param name="OrcChance">Chance that a spawned enemy is an Orc.</param>
/// <param name="DemonChance">Chance that a spawned enemy is a Demon.</param>
/// <param name="DragonChance">Chance that a spawned enemy is a Dragon.</param>
/// <param name="DropChance">Chance that a dying enemy drops a pickup.</param>
public readonly record struct PhaseSpawnTable(float OrcChance, float DemonChance, float DragonChance, float DropChance);
