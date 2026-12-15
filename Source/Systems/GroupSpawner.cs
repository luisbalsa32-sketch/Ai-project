using System;
using System.Diagnostics;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>
/// Shared group creation for SpawnDirector and BossController: types rolled from a phase's weights, elements 33%
/// each. Phase groups spawn as clusters just outside the view at a random angle; Lethora's summons spawn in a ring
/// around her (<see cref="SummonPlacement"/>) and emerge with a grace window. Groups get their ids from the shared
/// <see cref="EnemyGroupTracker"/>, so ids never collide.
/// </summary>
public sealed class GroupSpawner
{
    private readonly EnemySystem _enemies;
    private readonly EnemyGroupTracker _groups;
    private readonly Random _random;
    private readonly int[,] _composition = new int[GameConfig.Enemies.RegularTypeCount, GameConfig.Elements.Count];
    private readonly Vector2[] _summonPositions;

    /// <summary>Creates the spawner.</summary>
    public GroupSpawner(EnemySystem enemies, EnemyGroupTracker groups, Random random)
    {
        ArgumentNullException.ThrowIfNull(enemies);
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(random);

        _enemies = enemies;
        _groups = groups;
        _random = random;
        _summonPositions = new Vector2[enemies.Capacity];
    }

    /// <summary>
    /// Spawns a cluster of up to <paramref name="desiredSize"/> enemies just outside <paramref name="visibleWorld"/>.
    /// The enemy cap may leave room for fewer; the group's size is what actually fits. Returns null (and spawns
    /// nothing) if not even one fits or no group slot is free.
    /// </summary>
    public EnemyGroup? SpawnGroup(PhaseDefinition definition, PhaseId phase, int desiredSize, Rectangle visibleWorld, string logTag)
    {
        int size = Math.Min(desiredSize, _enemies.AvailableSlots);
        EnemyGroup? group = _groups.CreateGroup(size, phase);
        if (group is null)
        {
            return null;
        }

        Vector2 center = PickClusterCenter(visibleWorld);
        Array.Clear(_composition);

        for (int i = 0; i < size; i++)
        {
            EnemyType type = RollEnemyType(definition, _random);
            Element element = ElementRules.RollRandom(_random);
            _enemies.Spawn(type, element, center + PickScatterOffset(), group.GroupId);
            _composition[(int)type, (int)element]++;
        }

        LogGroupSpawned(group, logTag);
        return group;
    }

    /// <summary>
    /// Spawns a group of up to <paramref name="desiredSize"/> summoned enemies in a ring around
    /// <paramref name="center"/> (Lethora's current position), away from <paramref name="playerPosition"/>. Each member
    /// fades in and waits out the summon grace window. Same cap rule as <see cref="SpawnGroup"/>; returns null (and
    /// spawns nothing) if not even one fits or no group slot is free. The positions are in <see cref="LastSummonPositions"/>.
    /// </summary>
    public EnemyGroup? SpawnSummonedGroup(
        PhaseDefinition definition, PhaseId phase, int desiredSize, Vector2 center, Vector2 playerPosition, string logTag)
    {
        int size = Math.Min(desiredSize, _enemies.AvailableSlots);
        EnemyGroup? group = _groups.CreateGroup(size, phase);
        if (group is null)
        {
            return null;
        }

        int rejected = SummonPlacement.GetPositions(
            center,
            size,
            SummonPlacement.EffectiveMinRadius,
            SummonPlacement.EffectiveMaxRadius,
            playerPosition,
            GameConfig.Boss.SummonMinPlayerDistance,
            GameConfig.Boss.SummonMemberSpacing,
            GameConfig.Boss.SummonMaxAttempts,
            _random,
            _summonPositions);
        LastSummonCount = size;
        Array.Clear(_composition);

        for (int i = 0; i < size; i++)
        {
            EnemyType type = RollEnemyType(definition, _random);
            Element element = ElementRules.RollRandom(_random);
            Enemy? enemy = _enemies.Spawn(type, element, _summonPositions[i], group.GroupId);
            enemy?.StartSummonEmergence(GameConfig.Boss.SummonGraceTime, GameConfig.Boss.SummonEmergeDuration);
            _composition[(int)type, (int)element]++;
        }

        LogGroupSpawned(group, logTag);
        LogSummonPlacement(group, center, rejected);
        return group;
    }

    /// <summary>Positions of the members of the last summoned group (valid until the next summon).</summary>
    public ReadOnlySpan<Vector2> LastSummonPositions => _summonPositions.AsSpan(0, LastSummonCount);

    /// <summary>Members of the last summoned group.</summary>
    public int LastSummonCount { get; private set; }

    /// <summary>A point just outside <paramref name="visibleWorld"/> on a random ray (used for Lethora herself).</summary>
    public Vector2 PickClusterCenter(Rectangle visibleWorld) =>
        PickClusterCenter(visibleWorld, _random.NextSingle() * MathHelper.TwoPi);

    /// <summary>Rolls a regular enemy type with a cumulative-weight lookup. A type with weight 0 can never be chosen.</summary>
    public static EnemyType RollEnemyType(PhaseDefinition definition, Random random)
    {
        int total = definition.TotalSpawnWeight;
        if (total <= 0)
        {
            throw new InvalidOperationException("The phase has no spawn weights.");
        }

        int roll = random.Next(total);
        int cumulative = 0;
        for (int i = 0; i < GameConfig.Enemies.RegularTypeCount; i++)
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
    /// Picks a cluster centre on a ray from the view centre at <paramref name="angle"/>, on the edge of the view grown
    /// by the spawn margin plus the cluster radius. Every member is then at least the margin outside the view on one axis.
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

    // Uniform point inside the cluster disc.
    private Vector2 PickScatterOffset()
    {
        float angle = _random.NextSingle() * MathHelper.TwoPi;
        float distance = GameConfig.Spawning.GroupClusterRadius * MathF.Sqrt(_random.NextSingle());
        return new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * distance;
    }

    [Conditional("DEBUG")]
    private void LogSummonPlacement(EnemyGroup group, Vector2 center, int rejected)
    {
        float min = float.MaxValue;
        float max = 0f;
        float sum = 0f;
        for (int i = 0; i < LastSummonCount; i++)
        {
            float distance = Vector2.Distance(center, _summonPositions[i]);
            min = MathF.Min(min, distance);
            max = MathF.Max(max, distance);
            sum += distance;
        }

        float average = LastSummonCount > 0 ? sum / LastSummonCount : 0f;
        Debug.WriteLine(
            $"[Summon] group #{group.GroupId}: {LastSummonCount} members around Lethora at {center}, distance min {min:0.0} " +
            $"max {max:0.0} avg {average:0.0} px, {rejected} candidates rejected");
    }

    [Conditional("DEBUG")]
    private void LogGroupSpawned(EnemyGroup group, string logTag)
    {
        var text = new System.Text.StringBuilder();
        text.Append($"[{logTag}] #{group.GroupId} spawned in {group.Phase}: {group.OriginalSize} enemies ");
        for (int type = 0; type < GameConfig.Enemies.RegularTypeCount; type++)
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

        DebugLog.Write(text.ToString());
    }
}
