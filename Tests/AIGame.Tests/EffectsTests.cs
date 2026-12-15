using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Rendering;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class EffectsTests
{
    [Theory]
    [InlineData(30)]
    [InlineData(144)]
    public void Shake_FadesOut_OverItsDuration_AtAnyFrameRate(int framesPerSecond)
    {
        var shake = new ScreenShake(new Random(1));
        shake.Start(strength: 6f, duration: 0.5f);
        float frame = 1f / framesPerSecond;

        for (float t = 0f; t < 0.45f; t += frame)
        {
            shake.Update(frame);
            Assert.InRange(MathF.Abs(shake.Offset.X), 0f, 6f);
            Assert.InRange(MathF.Abs(shake.Offset.Y), 0f, 6f);
        }

        Assert.True(shake.CurrentStrength > 0f);

        for (float t = 0f; t < 0.1f; t += frame)
        {
            shake.Update(frame);
        }

        Assert.Equal(0f, shake.CurrentStrength);
        Assert.Equal(Vector2.Zero, shake.Offset);
    }

    [Fact]
    public void Shake_WeakerShake_DoesNotCutAStrongerOneShort_AndResetStopsIt()
    {
        var shake = new ScreenShake(new Random(1));
        shake.Start(strength: 6f, duration: 1f);
        shake.Start(strength: 2f, duration: 0.1f);
        Assert.Equal(6f, shake.CurrentStrength);

        shake.Reset();
        Assert.Equal(0f, shake.CurrentStrength);
        Assert.Equal(Vector2.Zero, shake.Offset);
    }

    [Fact]
    public void Particles_RespectTheCap_FadeOut_AndExpire()
    {
        var particles = new ParticleSystem(capacity: 10, new Random(3));

        particles.Emit(Vector2.Zero, Color.Orange, 25);
        Assert.Equal(10, particles.ActiveCount);

        particles.Update(GameConfig.Effects.ParticleMinLifetime / 2f);
        for (int i = 0; i < particles.ActiveCount; i++)
        {
            Assert.InRange(particles.GetActive(i).Alpha, 0f, 0.999f);
            Assert.NotEqual(Vector2.Zero, particles.GetActive(i).Position);
        }

        particles.Update(GameConfig.Effects.ParticleMaxLifetime);
        Assert.Equal(0, particles.ActiveCount);
    }

    [Fact]
    public void Particles_Clear_RemovesEverything()
    {
        var particles = new ParticleSystem(capacity: 10, new Random(3));
        particles.Emit(Vector2.Zero, Color.Orange, 5);

        particles.Clear();

        Assert.Equal(0, particles.ActiveCount);
    }

    [Fact]
    public void Player_OnDamaged_OnlyFiresWhenTheHitLands()
    {
        var player = new Player();
        int hits = 0;
        player.OnDamaged += _ => hits++;

        player.TakeDamage(10f);
        player.TakeDamage(10f); // Inside the invulnerability window.
        player.UpdateTimers(GameConfig.Player.InvulnerabilityDuration);
        player.TakeDamage(10f);

        Assert.Equal(2, hits);
    }

    [Fact]
    public void Collision_OnEnemyHit_FiresOncePerHit_WithTheProjectileElement()
    {
        var grid = new SpatialHashGrid(64f, 256, 32, 128);
        var collision = new CollisionSystem(grid, 32);
        var projectiles = new ProjectileSystem(collision, 8);
        int hits = 0;
        Element element = Element.Arcane;
        collision.OnEnemyHit += (_, e) => { hits++; element = e; };

        grid.Insert(new FakeTarget(new Vector2(50f, 0f)));
        grid.Insert(new FakeTarget(new Vector2(100f, 0f)));
        projectiles.SpawnPlayerProjectile(Vector2.Zero, Vector2.UnitX, 1f, Element.Fire);
        for (int i = 0; i < 32; i++)
        {
            projectiles.Update(1f / 64f);
        }

        Assert.Equal(2, hits);
        Assert.Equal(Element.Fire, element);
    }
}
