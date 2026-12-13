using AIGame.AI;
using AIGame.Entities;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

/// <summary>Test double that counts attack attempts without applying any damage.</summary>
internal sealed class FakeAttackContext : IEnemyAttackContext
{
    public int MeleeCount { get; private set; }

    public int ProjectileCount { get; private set; }

    /// <summary>Kind of each attack in order: 'M' melee, 'R' ranged.</summary>
    public List<char> Sequence { get; } = new();

    public Vector2 LastProjectileDirection { get; private set; }

    public bool FireProjectile(Enemy attacker, Vector2 direction)
    {
        ProjectileCount++;
        Sequence.Add('R');
        LastProjectileDirection = direction;
        return true;
    }

    public bool MeleeHit(Enemy attacker, Player target)
    {
        MeleeCount++;
        Sequence.Add('M');
        return true;
    }
}
