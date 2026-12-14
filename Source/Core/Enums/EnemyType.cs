namespace AIGame.Core.Enums;

/// <summary>
/// Enemy types. The first <see cref="GameConfig.Enemies.RegularTypeCount"/> values are the regular types the spawner
/// can roll; <see cref="Lethora"/> is the boss and is only spawned by BossController.
/// </summary>
public enum EnemyType
{
    Orc,
    Demon,
    Dragon,
    Lethora,
}
