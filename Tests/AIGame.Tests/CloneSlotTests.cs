using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class CloneSlotTests
{
    private const float Tolerance = 0.0001f;

    private static (PlayerAttackSystem Attack, ProjectileSystem Projectiles, CloneSystem Clones) Create()
    {
        var projectiles = new ProjectileSystem(TestFactory.CreateCollision().Collision, GameConfig.Projectiles.PoolCapacity);
        var clones = new CloneSystem(GameConfig.PowerUps.MaxStacksPerType);
        return (new PlayerAttackSystem(projectiles, clones), projectiles, clones);
    }

    private static void Settle(CloneSystem clones, Player player)
    {
        for (int i = 0; i < 240; i++)
        {
            clones.Update(player, 1f / 60f);
        }
    }

    // ---- Slot angles ----

    [Fact]
    public void SlotAngles_FollowTheFixedOrder()
    {
        float[] expected = { 180f, 90f, 270f, 135f, 225f, 45f, 315f, 157.5f, 202.5f, 112.5f, 247.5f, 67.5f, 292.5f, 22.5f, 337.5f };

        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i], CloneSlots.GetAngleDegrees(i), Tolerance);
        }
    }

    [Fact]
    public void SlotAngles_AreDistinct_InRange_AndDeterministic()
    {
        Assert.Equal(GameConfig.PowerUps.MaxStacksPerType, CloneSlots.Count);
        var again = new float[CloneSlots.Count];
        CloneSlots.ComputeSlotAngles(again);

        for (int i = 0; i < CloneSlots.Count; i++)
        {
            float angle = CloneSlots.GetAngleDegrees(i);
            Assert.InRange(angle, 0f, 359.9999f);
            Assert.True(angle > 0f, "slot 0° is the player's own aim");
            Assert.Equal(angle, again[i]);
            for (int j = 0; j < i; j++)
            {
                Assert.NotEqual(CloneSlots.GetAngleDegrees(j), angle);
            }
        }
    }

    // ---- Direction math (screen Y points down) ----

    public static IEnumerable<object[]> Aims()
    {
        // aim, behind, left (character's point of view), right
        yield return new object[] { new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, -1f), new Vector2(0f, 1f) };
        yield return new object[] { new Vector2(0f, 1f), new Vector2(0f, -1f), new Vector2(1f, 0f), new Vector2(-1f, 0f) };
        yield return new object[] { new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f) };
        float d = MathF.Sqrt(0.5f);
        yield return new object[] { new Vector2(d, d), new Vector2(-d, -d), new Vector2(d, -d), new Vector2(-d, d) };
    }

    [Theory]
    [MemberData(nameof(Aims))]
    public void Directions_RotateWithTheAim(Vector2 aim, Vector2 behind, Vector2 left, Vector2 right)
    {
        AssertDirection(behind, CloneSlots.GetDirection(aim, 0));
        AssertDirection(left, CloneSlots.GetDirection(aim, 1));
        AssertDirection(right, CloneSlots.GetDirection(aim, 2));

        for (int i = 0; i < CloneSlots.Count; i++)
        {
            Assert.Equal(1f, CloneSlots.GetDirection(aim, i).Length(), 0.0001f);
        }
    }

    private static void AssertDirection(Vector2 expected, Vector2 actual)
    {
        Assert.Equal(expected.X, actual.X, 0.0001f);
        Assert.Equal(expected.Y, actual.Y, 0.0001f);
    }

    // ---- Firing ----

    [Fact]
    public void ThreeClones_FireThreeDifferentDirections()
    {
        var (attack, projectiles, clones) = Create();
        var player = new Player { AimDirection = Vector2.UnitX };
        player.Modifiers.CloneCount = 3;
        clones.Update(player, 1f / 60f);

        attack.Update(player, 1f / 60f);

        Assert.Equal(4, projectiles.ActiveCount); // player + 3 clones, in order
        Vector2 first = projectiles.GetActive(1).Direction;
        Vector2 second = projectiles.GetActive(2).Direction;
        Vector2 third = projectiles.GetActive(3).Direction;
        Assert.True(Vector2.Distance(first, second) > 0.5f);
        Assert.True(Vector2.Distance(first, third) > 0.5f);
        Assert.True(Vector2.Distance(second, third) > 0.5f);
        AssertDirection(new Vector2(-1f, 0f), first);
        AssertDirection(new Vector2(0f, -1f), second);
        AssertDirection(new Vector2(0f, 1f), third);
    }

    [Fact]
    public void EveryClone_FiresOnce_InTheSameUpdate_WithItsOwnFan()
    {
        var (attack, projectiles, clones) = Create();
        var player = new Player { AimDirection = Vector2.UnitX, Element = Element.Lightning };
        player.Modifiers.CloneCount = 5;
        player.Modifiers.ExtraProjectiles = 2;
        player.Modifiers.DamageBonus = 0.25f;
        Settle(clones, player);

        int volleys = attack.Update(player, 1f / 60f);

        int fan = 1 + player.Modifiers.ExtraProjectiles;
        Assert.Equal(1, volleys);
        Assert.Equal(fan * (1 + 5), projectiles.ActiveCount);
        float spread = MathHelper.ToRadians(GameConfig.PowerUps.ExtraProjectileSpreadDegrees);
        float cloneDamage = player.Stats.BaseDamage * 1.25f * GameConfig.PowerUps.CloneDamageMultiplier;

        for (int clone = 0; clone < 5; clone++)
        {
            Vector2 center = CloneSlots.GetDirection(player.AimDirection, clone);
            for (int shot = 0; shot < fan; shot++)
            {
                Projectile projectile = projectiles.GetActive(fan * (clone + 1) + shot);
                Assert.Equal(Element.Lightning, projectile.Element);
                Assert.Equal(cloneDamage, projectile.Damage, 0.001f);
                AssertDirection(CollisionMath.Rotate(center, (shot - 1) * spread), projectile.Direction);
            }
        }

        Assert.Equal(0, attack.Update(player, 1f / 60f)); // nothing more until the next interval
        Assert.Equal(fan * 6, projectiles.ActiveCount);
    }

    [Fact]
    public void FireDirection_DoesNotDependOnTheSmoothedPosition()
    {
        var (attack, projectiles, clones) = Create();
        var player = new Player { AimDirection = Vector2.UnitY };
        player.Modifiers.CloneCount = 2;
        clones.Update(player, 1f / 60f);
        clones.GetActive(1).Position = player.Position + new Vector2(500f, -300f); // wildly wrong

        attack.Update(player, 1f / 60f);

        AssertDirection(CloneSlots.GetDirection(Vector2.UnitY, 1), projectiles.GetActive(2).Direction);
        AssertDirection(new Vector2(1f, 0f), projectiles.GetActive(2).Direction); // aim down: left is screen-right
    }

    // ---- Placement ----

    [Fact]
    public void Clones_StandInTheirFireDirection_InRings()
    {
        Vector2 aim = Vector2.UnitX;
        for (int i = 0; i < CloneSlots.Count; i++)
        {
            Vector2 slot = CloneSystem.GetSlotPosition(i, Vector2.Zero, aim);
            int ring = i / GameConfig.PowerUps.CloneRingSize;
            float distance = GameConfig.PowerUps.CloneOffsetDistance + (ring * GameConfig.PowerUps.CloneRingDistanceStep);
            Assert.Equal(distance, slot.Length(), 0.001f);
            AssertDirection(CloneSlots.GetDirection(aim, i), Vector2.Normalize(slot));
        }
    }

    [Fact]
    public void Clones_FaceTheirOwnFireDirection()
    {
        var (_, _, clones) = Create();
        var player = new Player { AimDirection = Vector2.UnitX };
        player.Modifiers.CloneCount = 6;
        Settle(clones, player);

        Assert.True(clones.GetActive(0).FacingLeft);  // behind = screen-left
        Assert.True(clones.GetActive(3).FacingLeft);  // left-back
        Assert.False(clones.GetActive(5).FacingLeft); // left-front
    }

    [Fact]
    public void AimFlip_SwingsClonesAround_NotThroughThePlayer()
    {
        var (_, _, clones) = Create();
        var player = new Player { AimDirection = Vector2.UnitX };
        player.Modifiers.CloneCount = 1;
        Settle(clones, player);

        player.AimDirection = -Vector2.UnitX;
        float closest = float.MaxValue;
        for (int i = 0; i < 240; i++)
        {
            clones.Update(player, 1f / 60f);
            closest = MathF.Min(closest, Vector2.Distance(player.Position, clones.GetActive(0).Position));
        }

        Assert.True(closest > GameConfig.PowerUps.CloneOffsetDistance * 0.5f, $"closest {closest}");
        Vector2 slot = CloneSystem.GetSlotPosition(0, player.Position, player.AimDirection);
        Assert.True(Vector2.Distance(slot, clones.GetActive(0).Position) < 0.5f);
    }

    [Fact]
    public void ExpiredStacks_LeaveTheFirstClonesOnTheirSlots()
    {
        var player = new Player { AimDirection = Vector2.UnitX };
        var phases = new PhaseManager(player);
        var powerUps = new PowerUpSystem(player, phases);
        var (_, _, clones) = Create();

        powerUps.AddStack(PowerUpType.Clone);
        powerUps.AddStack(PowerUpType.Clone);
        powerUps.Update(30f);
        powerUps.AddStack(PowerUpType.Clone);
        powerUps.AddStack(PowerUpType.Clone);
        powerUps.AddStack(PowerUpType.Clone);
        powerUps.Update(0f);
        Settle(clones, player);
        Assert.Equal(5, clones.ActiveCount);
        Clone[] firstThree = { clones.GetActive(0), clones.GetActive(1), clones.GetActive(2) };

        powerUps.Update(31f); // the two oldest stacks expire
        Settle(clones, player);

        Assert.Equal(3, player.Modifiers.CloneCount);
        Assert.Equal(3, clones.ActiveCount);
        for (int i = 0; i < 3; i++)
        {
            Assert.Same(firstThree[i], clones.GetActive(i));
            Vector2 slot = CloneSystem.GetSlotPosition(i, player.Position, player.AimDirection);
            Assert.True(Vector2.Distance(slot, clones.GetActive(i).Position) < 0.5f);
        }
    }
}
