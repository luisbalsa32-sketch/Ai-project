using AIGame.Core;
using AIGame.Core.Enums;

namespace AIGame.Systems;

/// <summary>A spawned group of enemies, tracked to enforce the active-group limit. Pooled by EnemyGroupTracker.</summary>
public sealed class EnemyGroup
{
    public int GroupId { get; private set; }

    /// <summary>Members actually spawned.</summary>
    public int OriginalSize { get; private set; }

    public int AliveCount { get; private set; }

    public PhaseId Phase { get; private set; }

    /// <summary>
    /// True while the group counts toward the active-group limit: someone is alive and at least the configured
    /// fraction (10%) of the original members are still alive.
    /// </summary>
    public bool IsActive =>
        AliveCount > 0 && AliveCount >= GameConfig.Spawning.InactiveGroupThreshold * OriginalSize;

    /// <summary>Initializes a group taken from the pool with all its members alive.</summary>
    public void Start(int groupId, int size, PhaseId phase)
    {
        GroupId = groupId;
        OriginalSize = size;
        AliveCount = size;
        Phase = phase;
    }

    /// <summary>Records the death of one member.</summary>
    public void RegisterDeath()
    {
        if (AliveCount > 0)
        {
            AliveCount--;
        }
    }
}
