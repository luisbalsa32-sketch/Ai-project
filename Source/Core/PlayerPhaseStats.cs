namespace AIGame.Core;

/// <summary>Player stats that depend on the current phase.</summary>
/// <param name="MaxHp">Maximum hit points.</param>
/// <param name="BaseDamage">Damage per projectile before power-ups and element multipliers.</param>
/// <param name="AttacksPerSecond">Base auto-fire rate.</param>
public readonly record struct PlayerPhaseStats(int MaxHp, float BaseDamage, float AttacksPerSecond);
