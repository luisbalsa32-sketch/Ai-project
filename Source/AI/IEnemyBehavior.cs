using AIGame.Entities;

namespace AIGame.AI;

/// <summary>Movement and attack logic of one kind of enemy. Implementations are stateless; per-enemy state lives on <see cref="Enemy"/>.</summary>
public interface IEnemyBehavior
{
    /// <summary>Moves the enemy and performs the attacks that are due this frame.</summary>
    void Update(Enemy enemy, Player player, IEnemyAttackContext attacks, float deltaTime);
}
