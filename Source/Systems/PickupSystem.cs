using System;
using System.Diagnostics;
using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using Microsoft.Xna.Framework;

namespace AIGame.Systems;

/// <summary>
/// Owns the pickups on the ground: lifetime, magnet pull toward the player and collection on touch.
/// Collected pickups are applied through the power-up system. When full, the oldest pickup is recycled.
/// </summary>
public sealed class PickupSystem
{
    private readonly ObjectPool<Pickup> _pool;
    private readonly Pickup?[] _active;
    private readonly PowerUpSystem _powerUps;
    private int _activeCount;
    private long _nextSpawnOrder;

    /// <summary>Creates the system with a pre-warmed pool of <paramref name="capacity"/> pickups.</summary>
    public PickupSystem(PowerUpSystem powerUps, int capacity)
    {
        ArgumentNullException.ThrowIfNull(powerUps);

        _powerUps = powerUps;
        _pool = new ObjectPool<Pickup>(capacity, () => new Pickup(), pickup => pickup.Reset());
        _active = new Pickup?[capacity];
    }

    /// <summary>Pickups currently on the ground.</summary>
    public int ActiveCount => _activeCount;

    /// <summary>Active pickup at <paramref name="index"/> (0..ActiveCount-1), for drawing.</summary>
    public Pickup GetActive(int index) => _active[index]!;

    /// <summary>Places a pickup on the ground. If every slot is used, the oldest pickup is removed first.</summary>
    public Pickup Spawn(PickupContent content, Vector2 position)
    {
        Pickup? pickup = _pool.Get();
        if (pickup is null)
        {
            RemoveAt(IndexOfOldest());
            pickup = _pool.Get()!;
        }

        pickup.Spawn(content, position, GameConfig.Pickups.Lifetime, GameConfig.Pickups.ColliderRadius, _nextSpawnOrder);
        _nextSpawnOrder++;
        _active[_activeCount] = pickup;
        _activeCount++;
        LogSpawned(content);
        return pickup;
    }

    /// <summary>Ages pickups, removes expired ones, pulls nearby ones toward the player and collects those touching it.</summary>
    public void Update(Player player, float deltaTime)
    {
        for (int i = _activeCount - 1; i >= 0; i--)
        {
            Pickup pickup = _active[i]!;
            pickup.Age(deltaTime);
            if (pickup.IsExpired)
            {
                RemoveAt(i);
                continue;
            }

            if (!player.IsAlive)
            {
                continue;
            }

            ApplyMagnet(pickup, player, deltaTime);

            if (CollisionSystem.IsPickupTouchingPlayer(pickup, player))
            {
                PickupContent content = pickup.Content;
                RemoveAt(i);
                _powerUps.ApplyPickup(content);
            }
        }
    }

    /// <summary>Returns every pickup to the pool.</summary>
    public void Clear()
    {
        for (int i = _activeCount - 1; i >= 0; i--)
        {
            RemoveAt(i);
        }

        _nextSpawnOrder = 0;
    }

    private static void ApplyMagnet(Pickup pickup, Player player, float deltaTime)
    {
        Vector2 offset = player.Position - pickup.Position;
        float distance = offset.Length();
        if (distance > GameConfig.Pickups.MagnetRadius || distance <= float.Epsilon)
        {
            return;
        }

        float step = MathF.Min(GameConfig.Pickups.MagnetSpeed * deltaTime, distance);
        pickup.Position += offset / distance * step;
    }

    private int IndexOfOldest()
    {
        int oldest = 0;
        for (int i = 1; i < _activeCount; i++)
        {
            if (_active[i]!.SpawnOrder < _active[oldest]!.SpawnOrder)
            {
                oldest = i;
            }
        }

        return oldest;
    }

    private void RemoveAt(int index)
    {
        Pickup pickup = _active[index]!;
        _activeCount--;
        _active[index] = _active[_activeCount];
        _active[_activeCount] = null;
        _pool.Return(pickup);
    }

    // Frequent (a share of all kills), so only formatted in verbose mode.
    [Conditional("DEBUG")]
    private static void LogSpawned(PickupContent content)
    {
        if (DebugLog.VerboseEnabled)
        {
            DebugLog.Write(content.Kind == PickupKind.TimedPowerUp
                ? $"[Pickup] spawned power-up {content.PowerUp}"
                : $"[Pickup] spawned type-change {content.Element}");
        }
    }
}
