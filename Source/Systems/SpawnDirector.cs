using System;
using System.Diagnostics;
using AIGame.Core;
using AIGame.Core.Enums;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>
/// Spawns enemy groups during the normal phases: the first group as soon as a phase starts, then one every group
/// interval while fewer than the maximum number of groups are active. Groups appear as clusters just outside the view.
/// </summary>
public sealed class SpawnDirector
{
    private readonly PhaseManager _phases;
    private readonly EnemySystem _enemies;
    private readonly EnemyGroupTracker _groups;
    private readonly Random _random;
    private readonly int[,] _composition = new int[GameConfig.Enemies.TypeCount, GameConfig.Elements.Count];

    private float _timeSinceLastGroup;
    private bool _firstGroupPending;

    /// <summary>Creates the director. It restarts its interval whenever the phase changes.</summary>
    public SpawnDirector(PhaseManager phases, EnemySystem enemies, EnemyGroupTracker groups, Random random)
    {
        ArgumentNullException.ThrowIfNull(phases);
        ArgumentNullException.ThrowIfNull(enemies);
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(random);

        _phases = phases;
        _enemies = enemies;
        _groups = groups;
        _random = random;
        _phases.OnPhaseChanged += HandlePhaseChanged;
        Reset();
    }

    /// <summary>Size of the next group before the enemy cap is applied: round(BaseGroupSize * intensity).</summary>
    public int CurrentGroupSize => GameConfig.Spawning.GetGroupSize(_phases.CurrentIntensity);

    /// <summary>Seconds since the last group spawned in this phase.</summary>
    public float TimeSinceLastGroup => _timeSinceLastGroup;

    /// <summary>Makes the next group spawn immediately (start of a run).</summary>
    public void Reset()
    {
        _timeSinceLastGroup = 0f;
        _firstGroupPending = true;
    }

    /// <summary>Spawns a group if one is due and allowed. Returns true if a group spawned.</summary>
    /// <param name="deltaTime">Frame time in seconds.</param>
    /// <param name="visibleWorld">World rectangle currently on screen; groups spawn outside it.</param>
    public bool Update(float deltaTime, Rectangle visibleWorld)
    {
        if (!_phases.IsSpawningAllowed)
        {
            return false;
        }

        _timeSinceLastGroup += deltaTime;
        bool intervalElapsed = _firstGroupPending || _timeSinceLastGroup >= _phases.CurrentDefinition.GroupInterval;

        // If the limit blocks a due group, keep waiting and spawn as soon as a slot frees up.
        if (!intervalElapsed || _groups.ActiveCount >= GameConfig.Spawning.MaxActiveGroups)
        {
            return false;
        }

        if (!TrySpawnGroup(visibleWorld))
        {
            return false;
        }

        _timeSinceLastGroup = 0f;
        _firstGroupPending = false;
        return true;
    }

    private void HandlePhaseChanged(PhaseId oldPhase, PhaseId newPhase) => Reset();

    private bool TrySpawnGroup(Rectangle visibleWorld)
    {
        // The enemy cap may leave room for fewer members; the group's size is what actually fits.
        int size = Math.Min(CurrentGroupSize, _enemies.AvailableSlots);
        EnemyGroup? group = _groups.CreateGroup(size, _phases.CurrentPhase);
        if (group is null)
        {
            return false;
        }

        PhaseDefinition definition = _phases.CurrentDefinition;
        Vector2 center = PickClusterCenter(visibleWorld);
        Array.Clear(_composition);

        for (int i = 0; i < size; i++)
        {
            EnemyType type = RollEnemyType(definition, _random);
            Element element = ElementRules.RollRandom(_random);
            _enemies.Spawn(type, element, center + PickScatterOffset(), group.GroupId);
            _composition[(int)type, (int)element]++;
        }

        LogGroupSpawned(group);
        return true;
    }

    /// <summary>Rolls an enemy type with a cumulative-weight lookup. A type with weight 0 can never be chosen.</summary>
    public static EnemyType RollEnemyType(PhaseDefinition definition, Random random)
    {
        int total = definition.TotalSpawnWeight;
        if (total <= 0)
        {
            throw new InvalidOperationException("The phase has no spawn weights.");
        }

        int roll = random.Next(total);
        int cumulative = 0;
        for (int i = 0; i < GameConfig.Enemies.TypeCount; i++)
        {
            cumulative += definition.GetSpawnWeight((EnemyType)i);
            if (roll < cumulative)
            {
                return (EnemyType)i;
            }
        }

        throw new InvalidOperationException("Spawn weights do not cover the roll.");
    }

    /// <summary>
    /// Picks a cluster centre on a random ray from the view centre, on the edge of the view grown by the spawn
    /// margin plus the cluster radius. Every member is then at least the margin outside the view on one axis.
    /// </summary>
    public static Vector2 PickClusterCenter(Rectangle visibleWorld, float angle)
    {
        float halfWidth = (visibleWorld.Width * 0.5f) + GameConfig.Spawning.SpawnMarginOutsideView + GameConfig.Spawning.GroupClusterRadius;
        float halfHeight = (visibleWorld.Height * 0.5f) + GameConfig.Spawning.SpawnMarginOutsideView + GameConfig.Spawning.GroupClusterRadius;
        var direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));

        float toSide = MathF.Abs(direction.X) > float.Epsilon ? halfWidth / MathF.Abs(direction.X) : float.PositiveInfinity;
        float toTopOrBottom = MathF.Abs(direction.Y) > float.Epsilon ? halfHeight / MathF.Abs(direction.Y) : float.PositiveInfinity;

        var viewCenter = new Vector2(visibleWorld.X + (visibleWorld.Width * 0.5f), visibleWorld.Y + (visibleWorld.Height * 0.5f));
        return viewCenter + (direction * MathF.Min(toSide, toTopOrBottom));
    }

    private Vector2 PickClusterCenter(Rectangle visibleWorld) =>
        PickClusterCenter(visibleWorld, _random.NextSingle() * MathHelper.TwoPi);

    // Uniform point inside the cluster disc.
    private Vector2 PickScatterOffset()
    {
        float angle = _random.NextSingle() * MathHelper.TwoPi;
        float distance = GameConfig.Spawning.GroupClusterRadius * MathF.Sqrt(_random.NextSingle());
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance;
    }

    [Conditional("DEBUG")]
    private void LogGroupSpawned(EnemyGroup group)
    {
        var text = new System.Text.StringBuilder();
        text.Append($"[Group] #{group.GroupId} spawned in {group.Phase}: {group.OriginalSize} enemies ");
        for (int type = 0; type < GameConfig.Enemies.TypeCount; type++)
        {
            int typeTotal = 0;
            for (int element = 0; element < GameConfig.Elements.Count; element++)
            {
                typeTotal += _composition[type, element];
            }

            text.Append($"| {(EnemyType)type} {typeTotal} (");
            for (int element = 0; element < GameConfig.Elements.Count; element++)
            {
                text.Append($"{(Element)element} {_composition[type, element]}{(element < GameConfig.Elements.Count - 1 ? ", " : ") ")}");
            }
        }

        Debug.WriteLine(text.ToString());
    }
}
