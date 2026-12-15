using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Rendering;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

/// <summary>
/// Headless worst case: the gameplay systems wired and updated in the same order as PlayingState, with the enemy
/// cap filled, 5 clones, extra projectiles and fire-rate stacks, with every animator and death effect running. After a warm-up, a long stretch of frames must not
/// allocate any managed memory.
/// </summary>
public class AllocationTests
{
    private const float Frame = 1f / 60f;

    [Fact]
    public void GameplayUpdate_AtFullLoad_AllocatesNothing_AfterWarmUp()
    {
        var world = new World();
        world.Run(seconds: 5f);

        long before = GC.GetAllocatedBytesForCurrentThread();
        world.Run(seconds: 10f);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(world.Enemies.AliveCount > 100, "The stress load must actually be on the field.");
        Assert.True(world.Kills > 0, "Enemies must be dying (drops, pickups and refills exercised).");
        Assert.Equal(0, allocated);
    }

    private sealed class World
    {
        private readonly Random _random = new(1234);
        private readonly Player _player = new();
        private readonly SpatialHashGrid _grid = new(
            GameConfig.Collision.GridCellSize,
            GameConfig.Collision.GridBucketCount,
            GameConfig.Collision.MaxColliders,
            GameConfig.Collision.MaxGridEntries);

        private readonly CollisionSystem _collision;
        private readonly ProjectileSystem _projectiles;
        private readonly CloneSystem _clones = new(GameConfig.PowerUps.MaxStacksPerType);
        private readonly PlayerAttackSystem _attack;
        private readonly EnemyProjectileSystem _enemyProjectiles;
        private readonly EnemyAttackContext _enemyAttacks;
        private readonly PhaseManager _phases;
        private readonly PowerUpSystem _powerUps;
        private readonly PickupSystem _pickups;
        private readonly ParticleSystem _particles = new(GameConfig.Effects.MaxParticles, new Random(99));
        private readonly ScreenShake _shake = new(new Random(98));
        private readonly CharacterAnimationSystem _animation;
        private readonly DeathEffectSystem _deathEffects;
        private readonly ActorDrawList _drawList = new(GameConfig.MaxEnemies + GameConfig.PowerUps.MaxStacksPerType + 2);
        private float _aimAngle;
        private long _groundChecksum;

        public World()
        {
            _collision = new CollisionSystem(_grid, GameConfig.Collision.MaxCandidatesPerQuery);
            _projectiles = new ProjectileSystem(_collision, GameConfig.Projectiles.PoolCapacity);
            _attack = new PlayerAttackSystem(_projectiles, _clones);
            _enemyProjectiles = new EnemyProjectileSystem(_collision, GameConfig.Enemies.ProjectilePoolCapacity);
            _enemyAttacks = new EnemyAttackContext(_enemyProjectiles);
            _animation = new CharacterAnimationSystem(_enemyAttacks);
            _deathEffects = new DeathEffectSystem(GameConfig.Animation.MaxDeathEffects, Enemies);
            _phases = new PhaseManager(_player);
            _powerUps = new PowerUpSystem(_player, _phases);
            _pickups = new PickupSystem(_powerUps, GameConfig.Pickups.MaxPickups);
            _ = new DropSystem(Enemies, _phases, _pickups, _random);
            Enemies.OnEnemyDied += args =>
            {
                Kills++;
                _particles.Emit(args.Position, Color.Orange, GameConfig.Effects.DeathParticleCount);
            };
            _collision.OnEnemyHit += (position, _) => _particles.Emit(position, Color.Purple, GameConfig.Effects.HitParticleCount);
            _player.OnDamaged += _ => _shake.Start(GameConfig.Effects.PlayerHitShakeStrength, GameConfig.Effects.PlayerHitShakeDuration);

            _player.IgnoresDamage = true;
            AddStacks(PowerUpType.Clone, 5);
            AddStacks(PowerUpType.ExtraProjectile, 4);
            AddStacks(PowerUpType.FireRate, 4);
        }

        public EnemySystem Enemies { get; } = new(GameConfig.MaxEnemies);

        public int Kills { get; private set; }

        public void Run(float seconds)
        {
            int frames = (int)(seconds / Frame);
            for (int i = 0; i < frames; i++)
            {
                Step();
            }
        }

        private void AddStacks(PowerUpType type, int count)
        {
            for (int i = 0; i < count; i++)
            {
                _powerUps.AddStack(type);
            }
        }

        private void Step()
        {
            FillEnemies();

            // Sweep the aim around, so shots and clones hit enemies on every side.
            _aimAngle += Frame;
            _player.UpdateTimers(Frame);
            _player.AimDirection = new Vector2(MathF.Cos(_aimAngle), MathF.Sin(_aimAngle));

            Enemies.Update(_player, _enemyAttacks, Frame);
            RebuildGrid();
            _collision.SeparateEnemies(Enemies, Frame);
            RebuildGrid();
            _clones.Update(_player, Frame);
            int volleys = _attack.Update(_player, Frame);
            _projectiles.Update(Frame);
            _enemyProjectiles.Update(_player, Frame);
            _pickups.Update(_player, Frame);
            Enemies.RemoveDead();
            _animation.Update(_player, Enemies, volleys, Frame);
            _deathEffects.Update(Frame);
            _particles.Update(Frame);
            _shake.Update(Frame);
            BuildDrawOrder();
        }

        // The draw-side work that runs every frame without a GraphicsDevice: the Y-sorted character list (as
        // CharacterRenderer builds it) and the ground variant of every visible tile.
        private void BuildDrawOrder()
        {
            _drawList.Clear();
            for (int i = 0; i < Enemies.ActiveCount; i++)
            {
                _drawList.Add(ActorKind.Enemy, i, Enemies.GetActive(i).Position.Y);
            }

            for (int i = 0; i < _clones.ActiveCount; i++)
            {
                _drawList.Add(ActorKind.Clone, i, _clones.GetActive(i).Position.Y);
            }

            _drawList.Add(ActorKind.Player, 0, _player.Position.Y);
            _drawList.Sort();

            for (int row = -2; row <= 2; row++)
            {
                for (int column = -3; column <= 3; column++)
                {
                    _groundChecksum += GroundTileHash.PickVariant(column, row, GameConfig.Sprites.GroundVariantWeights);
                }
            }
        }

        private void RebuildGrid()
        {
            _grid.Clear();
            Enemies.RegisterColliders(_grid);
        }

        // Keeps the field at the cap with a ring of random enemies at 150 px, like the P stress test.
        private void FillEnemies()
        {
            for (int free = Enemies.AvailableSlots; free > 0; free--)
            {
                float angle = (float)(_random.NextDouble() * MathHelper.TwoPi);
                var position = _player.Position + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 150f);
                Enemies.Spawn((EnemyType)_random.Next(GameConfig.Enemies.RegularTypeCount), ElementRules.RollRandom(_random), position);
            }
        }
    }
}
