using AIGame.Core.Enums;
using Microsoft.Xna.Framework;

namespace AIGame.Core;

/// <summary>Data of an enemy death, passed to OnEnemyDied listeners (drops, spawner, UI). A struct, so raising it never allocates.</summary>
/// <param name="Type">Type of the enemy that died.</param>
/// <param name="Element">Its element.</param>
/// <param name="Position">Where it died, in world space.</param>
/// <param name="GroupId">Its spawn group, or -1.</param>
/// <param name="FacingLeft">Visual only: the way it faced, so its death effect faces the same way.</param>
public readonly record struct EnemyDiedArgs(EnemyType Type, Element Element, Vector2 Position, int GroupId, bool FacingLeft = false);
