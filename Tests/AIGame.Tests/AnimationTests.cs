using AIGame.Core;
using AIGame.Core.Enums;
using AIGame.Entities;
using AIGame.Rendering.Animation;
using AIGame.Rendering.ImageProcessing;
using AIGame.Systems;
using Microsoft.Xna.Framework;

namespace AIGame.Tests;

public class AnimationTests
{
    private static readonly Color Body = new(40, 90, 200);

    /// <summary>A premultiplied test sprite: a filled body with a one-pixel notch, like a processed character.</summary>
    private static PixelImage TestSprite(int width = 14, int height = 24)
    {
        var image = new PixelImage(width, height);
        for (int y = 0; y < height; y++)
        {
            for (int x = 2; x < width - 2; x++)
            {
                image[x, y] = Body;
            }
        }

        image[2, 0] = Color.Transparent;
        return image;
    }

    private static int LowestOpaqueRow(PixelImage image)
    {
        for (int y = image.Height - 1; y >= 0; y--)
        {
            for (int x = 0; x < image.Width; x++)
            {
                if (image[x, y].A != 0)
                {
                    return y;
                }
            }
        }

        return -1;
    }

    private static int OpaqueHeight(PixelImage image)
    {
        Rectangle? bounds = SpriteProcessor.FindOpaqueBounds(image);
        return bounds?.Height ?? 0;
    }

    private static int OpaqueCount(PixelImage image)
    {
        int count = 0;
        foreach (Color c in image.Pixels)
        {
            if (c.A != 0)
            {
                count++;
            }
        }

        return count;
    }

    private static IEnumerable<PixelImage> AllFrames(FrameImageSet set)
    {
        IEnumerable<PixelImage> frames = set.Idle.Concat(set.Move).Concat(set.Attack);
        return set.Cast is null ? frames : frames.Concat(set.Cast);
    }

    // ---- ProceduralFrameGenerator ----

    [Theory]
    [InlineData(nameof(GameConfig.Animation.Mage))]
    [InlineData(nameof(GameConfig.Animation.Orc))]
    [InlineData(nameof(GameConfig.Animation.Dragon))]
    public void Frames_ShareOneCanvas_AndOnlyHardAlpha(string profileName)
    {
        AnimationProfile profile = ProfileByName(profileName);
        FrameImageSet set = ProceduralFrameGenerator.Generate(TestSprite(), profile, offsetY: 0);

        foreach (PixelImage frame in AllFrames(set))
        {
            Assert.Equal(set.CanvasWidth, frame.Width);
            Assert.Equal(set.CanvasHeight, frame.Height);
            Assert.All(frame.Pixels, c => Assert.True(c.A == 0 || c.A == 255));
        }

        Assert.Equal(AnimationClipSet.IdleFrameCount, set.Idle.Length);
        Assert.Equal(AnimationClipSet.MoveFrameCount, set.Move.Length);
        Assert.Equal(AnimationClipSet.AttackFrameCount, set.Attack.Length);
        Assert.Equal(profile.CastDuration > 0f, set.Cast is not null);
    }

    [Fact]
    public void Frames_AreBottomAnchored_ExceptTheWalkBob()
    {
        AnimationProfile walker = GameConfig.Animation.Orc;
        FrameImageSet set = ProceduralFrameGenerator.Generate(TestSprite(), walker, offsetY: 0);
        int ground = set.CanvasHeight - 1;

        foreach (PixelImage frame in set.Idle.Concat(set.Attack))
        {
            Assert.Equal(ground, LowestOpaqueRow(frame));
        }

        // Walk cycle: contact frames stand on the ground, passing frames are lifted by exactly the bob.
        Assert.Equal(ground, LowestOpaqueRow(set.Move[0]));
        Assert.Equal(ground - walker.MoveBobHeight, LowestOpaqueRow(set.Move[1]));
        Assert.Equal(ground, LowestOpaqueRow(set.Move[2]));
        Assert.Equal(ground - walker.MoveBobHeight, LowestOpaqueRow(set.Move[3]));

        FrameImageSet hover = ProceduralFrameGenerator.Generate(TestSprite(), GameConfig.Animation.Dragon, offsetY: 0);
        foreach (PixelImage frame in AllFrames(hover))
        {
            Assert.Equal(hover.CanvasHeight - 1, LowestOpaqueRow(frame));
        }
    }

    [Fact]
    public void Squash_ReducesTheHeight_AndStretch_IncreasesIt()
    {
        PixelImage sprite = TestSprite();

        PixelImage squashed = ProceduralFrameGenerator.SquashStretch(sprite, -2);
        PixelImage stretched = ProceduralFrameGenerator.SquashStretch(sprite, 2);

        Assert.Equal(sprite.Height - 2, OpaqueHeight(squashed));
        Assert.Equal(sprite.Width + 1, squashed.Width);
        Assert.Equal(sprite.Height + 2, OpaqueHeight(stretched));
        Assert.Equal(sprite.Width - 1, stretched.Width);
        Assert.Equal(sprite.Pixels[^1], squashed.Pixels[^1]); // the feet row is kept
    }

    [Fact]
    public void Lean_MovesTheTopMoreThanTheBottom()
    {
        Assert.Equal(0, ProceduralFrameGenerator.LeanShift(lean: 2, row: 23, height: 24));
        Assert.Equal(2, ProceduralFrameGenerator.LeanShift(lean: 2, row: 0, height: 24));

        // The passing frame leans right: its top row starts further right than its feet.
        FrameImageSet set = ProceduralFrameGenerator.Generate(TestSprite(), GameConfig.Animation.Orc, offsetY: 0);
        PixelImage leaning = set.Move[1];
        int top = FirstOpaqueRow(leaning);
        int bottom = LowestOpaqueRow(leaning);
        Assert.True(FirstOpaqueColumn(leaning, top + 1) > FirstOpaqueColumn(leaning, bottom));
    }

    [Fact]
    public void Generation_IsDeterministic()
    {
        FrameImageSet a = ProceduralFrameGenerator.Generate(TestSprite(), GameConfig.Animation.Lethora, offsetY: 0);
        FrameImageSet b = ProceduralFrameGenerator.Generate(TestSprite(), GameConfig.Animation.Lethora, offsetY: 0);

        Assert.Equal(a.Origin, b.Origin);
        using IEnumerator<PixelImage> other = AllFrames(b).GetEnumerator();
        foreach (PixelImage frame in AllFrames(a))
        {
            Assert.True(other.MoveNext());
            Assert.Equal(frame.Pixels, other.Current.Pixels);
        }
    }

    [Fact]
    public void Origin_KeepsTheCharacterWhereTheStaticSpriteWas()
    {
        PixelImage sprite = TestSprite();
        FrameImageSet set = ProceduralFrameGenerator.Generate(sprite, GameConfig.Animation.Mage, offsetY: 3);

        // Static sprite: origin (W/2, H/2 + offsetY), so its feet were (H - 1) - (H/2 + offsetY) rows below the position.
        int feetBelowOrigin = (sprite.Height - 1) - ((sprite.Height / 2) + 3);
        Assert.Equal(set.CanvasHeight - 1 - set.Origin.Y, feetBelowOrigin);
        Assert.Equal(set.CanvasWidth / 2, set.Origin.X);
        Assert.Equal(1, set.CanvasWidth % 2); // odd: flipping mirrors around the anchor column
    }

    // ---- Dissolve ----

    [Fact]
    public void Dissolve_StageZeroIsTheOriginal_AndEachStageKeepsFewerPixels()
    {
        PixelImage sprite = TestSprite();
        PixelImage[] stages = DissolveGenerator.Generate(sprite, 6, topBias: 0.35f);

        Assert.Equal(6, stages.Length);
        Assert.Equal(sprite.Pixels, stages[0].Pixels);
        for (int k = 1; k < stages.Length; k++)
        {
            Assert.True(OpaqueCount(stages[k]) < OpaqueCount(stages[k - 1]), $"stage {k}");
        }

        PixelImage[] again = DissolveGenerator.Generate(sprite, 6, topBias: 0.35f);
        Assert.Equal(stages[3].Pixels, again[3].Pixels);
    }

    // ---- SpriteAnimator ----

    private static readonly AnimationProfile Walker = GameConfig.Animation.Orc;
    private static readonly AnimationClipSet WalkerClips = AnimationClips.Orc;
    private static readonly Vector2 Walking = new(90f, 0f);

    private static SpriteAnimator NewAnimator()
    {
        var animator = default(SpriteAnimator);
        animator.Reset(Vector2.Zero, facingLeft: false);
        return animator;
    }

    [Fact]
    public void State_FollowsThePriority_AttackHurtMoveIdle()
    {
        SpriteAnimator animator = NewAnimator();
        Assert.Equal(AnimationState.Idle, animator.State);

        animator.Update(WalkerClips, Walker, 0.01f, Walking);
        Assert.Equal(AnimationState.Move, animator.State);

        animator.TriggerHurt(Walker);
        Assert.Equal(AnimationState.Hurt, animator.State);
        Assert.Equal(AnimationState.Move, animator.FrameState); // Hurt keeps the walk frames

        animator.Trigger(WalkerClips, AttackKind.Melee);
        Assert.Equal(AnimationState.Attack, animator.State);

        animator.Update(WalkerClips, Walker, Walker.AttackDuration + 0.001f, Walking);
        Assert.Equal(AnimationState.Move, animator.State); // the hurt ended too (0.1 s < attack)
    }

    [Fact]
    public void Attack_PlaysOnce_ThenReturnsToIdleOrMove()
    {
        SpriteAnimator idle = NewAnimator();
        idle.Trigger(WalkerClips, AttackKind.Melee);
        Step(ref idle, Vector2.Zero, Walker.AttackDuration * 0.5f, 1f / 60f);
        Assert.Equal(AnimationState.Attack, idle.State);
        Step(ref idle, Vector2.Zero, Walker.AttackDuration, 1f / 60f);
        Assert.Equal(AnimationState.Idle, idle.State);

        SpriteAnimator moving = NewAnimator();
        moving.Trigger(WalkerClips, AttackKind.Ranged);
        Step(ref moving, Walking, Walker.AttackDuration * 1.5f, 1f / 60f);
        Assert.Equal(AnimationState.Move, moving.State);
    }

    [Fact]
    public void Attack_TriggeredAgain_RestartsInsteadOfQueueing()
    {
        SpriteAnimator animator = NewAnimator();
        animator.Trigger(WalkerClips, AttackKind.Melee);
        Step(ref animator, Vector2.Zero, Walker.AttackDuration * 0.8f, 1f / 60f);
        animator.Trigger(WalkerClips, AttackKind.Melee);

        Assert.Equal(0, animator.FrameIndex);
        Step(ref animator, Vector2.Zero, Walker.AttackDuration + 0.01f, 1f / 60f);
        Assert.Equal(AnimationState.Idle, animator.State); // one clip, not two queued
    }

    [Fact]
    public void Cast_IsIgnored_ByCharactersWithoutACastClip()
    {
        SpriteAnimator animator = NewAnimator();
        animator.Trigger(WalkerClips, AttackKind.Cast);
        Assert.Equal(AnimationState.Idle, animator.State);

        SpriteAnimator mage = NewAnimator();
        mage.Trigger(AnimationClips.Mage, AttackKind.Cast);
        Assert.Equal(AnimationState.Cast, mage.State);
    }

    [Fact]
    public void Move_Progress_IsProportionalToDistance()
    {
        SpriteAnimator near = NewAnimator();
        SpriteAnimator far = NewAnimator();
        float distance = WalkerClips.StrideLength * 0.2f;

        near.Update(WalkerClips, Walker, 0.1f, new Vector2(distance / 0.1f, 0f));
        far.Update(WalkerClips, Walker, 0.1f, new Vector2(2f * distance / 0.1f, 0f));

        Assert.Equal(0.2f, near.MoveProgress, 4);
        Assert.Equal(2f * near.MoveProgress, far.MoveProgress, 4);
        Assert.Equal(0, near.FrameIndex);
        Assert.Equal(1, far.FrameIndex); // 0.4 of a 4-frame cycle
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void Move_IsFrameRateIndependent_ForTheSameDistance(int fps)
    {
        SpriteAnimator animator = NewAnimator();
        Step(ref animator, Walking, 1f, 1f / fps);

        float expected = (Walking.X * 1f / WalkerClips.StrideLength) % 1f;
        Assert.Equal(expected, animator.MoveProgress, 2);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void Idle_CarriesTheRemainder_AtAnyFrameRate(int fps)
    {
        SpriteAnimator animator = NewAnimator();
        float idleFrame = Walker.IdlePeriod / AnimationClipSet.IdleFrameCount;
        Step(ref animator, Vector2.Zero, (idleFrame * 3f) + (idleFrame * 0.5f), 1f / fps);

        Assert.Equal(1, animator.FrameIndex); // 3.5 frames in: frame 3 of the 2-frame loop
        Assert.Equal(idleFrame * 0.5f, animator.StateTime, 1);
    }

    [Fact]
    public void Idle_SwitchesIn_BelowTheSpeedThreshold()
    {
        SpriteAnimator animator = NewAnimator();
        animator.Update(WalkerClips, Walker, 0.1f, Walking);
        Assert.Equal(AnimationState.Move, animator.State);

        animator.Update(WalkerClips, Walker, 0.1f, new Vector2(GameConfig.Animation.StoppedSpeedThreshold * 0.5f, 0f));
        Assert.Equal(AnimationState.Idle, animator.State);
    }

    [Fact]
    public void Update_IgnoresNegativeAndNaNInput()
    {
        SpriteAnimator animator = NewAnimator();
        animator.Update(WalkerClips, Walker, -1f, Walking);
        animator.Update(WalkerClips, Walker, float.NaN, Walking);
        animator.Update(WalkerClips, Walker, 0.1f, new Vector2(float.NaN, 0f));
        animator.UpdateFromPosition(WalkerClips, Walker, 0f, new Vector2(50f, 0f));

        Assert.Equal(AnimationState.Idle, animator.State);
        Assert.True(float.IsFinite(animator.StateTime) && animator.StateTime >= 0f);
        Assert.True(float.IsFinite(animator.MoveProgress) && animator.MoveProgress >= 0f);
        Assert.True(float.IsFinite(animator.Clock) && animator.Clock >= 0f);
    }

    [Fact]
    public void Hover_RaisesTheSprite_WithinItsAmplitude_AndHurtShakesByWholePixels()
    {
        AnimationProfile hover = GameConfig.Animation.Dragon;
        SpriteAnimator animator = NewAnimator();
        int highest = 0;
        for (int i = 0; i < 200; i++)
        {
            animator.Update(AnimationClips.Dragon, hover, 1f / 60f, Vector2.Zero);
            Point offset = animator.GetDrawOffset(hover);
            Assert.Equal(-animator.GetHoverHeight(hover), offset.Y);
            highest = Math.Max(highest, animator.GetHoverHeight(hover));
        }

        Assert.Equal(hover.HoverAmplitude, highest);

        animator.TriggerHurt(hover);
        Assert.Equal(hover.HurtAmplitude, Math.Abs(animator.GetDrawOffset(hover).X));
        Assert.Equal(0, NewAnimator().GetHoverHeight(GameConfig.Animation.Orc));
    }

    [Fact]
    public void PooledEnemy_ResetsItsAnimator_OnReuse()
    {
        var enemies = new EnemySystem(2); // one regular slot plus the slot reserved for Lethora
        Enemy? first = enemies.Spawn(EnemyType.Orc, Element.Fire, Vector2.Zero);
        Assert.NotNull(first);
        first.Animator.Trigger(AnimationClips.Orc, AttackKind.Melee);
        first.Animator.TriggerHurt(GameConfig.Animation.Orc);
        first.TakeDamage(first.MaxHp);
        enemies.RemoveDead();

        Enemy? second = enemies.Spawn(EnemyType.Demon, Element.Arcane, new Vector2(10f, 0f));
        Assert.Same(first, second);
        Assert.Equal(AnimationState.Idle, second!.Animator.State);
        Assert.Equal(0, second.Animator.FrameIndex);
        Assert.False(second.FacingLeft);
    }

    [Fact]
    public void Player_TakingDamage_StartsTheHurtShake()
    {
        var player = new Player();
        Assert.Equal(AnimationState.Idle, player.Animator.State);

        player.TakeDamage(1f);

        Assert.Equal(AnimationState.Hurt, player.Animator.State);
    }

    [Fact]
    public void AnimationSystem_ObservesAttacks_WithoutChangingThem()
    {
        var player = new Player();
        var enemies = new EnemySystem(GameConfig.MaxEnemies);
        var projectiles = new EnemyProjectileSystem(TestFactory.CreateCollision().Collision, 16);
        var attacks = new EnemyAttackContext(projectiles);
        var animation = new CharacterAnimationSystem(attacks);
        Enemy orc = enemies.Spawn(EnemyType.Orc, Element.Fire, player.Position)!;

        bool landed = attacks.MeleeHit(orc, player);

        Assert.True(landed);
        Assert.Equal(GameConfig.Player.GetStats(PhaseId.Phase1).MaxHp - orc.Stats.Damage, player.Hp);
        Assert.Equal(AnimationState.Attack, orc.Animator.State);

        animation.Update(player, enemies, volleysFired: 1, deltaTime: 1f / 60f);
        Assert.Equal(AnimationState.Cast, player.Animator.State);
    }

    // ---- Death effects ----

    [Fact]
    public void DeathEffects_RespectTheCap_AndRecycleTheOldest()
    {
        var effects = new DeathEffectSystem(3);
        DeathEffect first = effects.Spawn(new EnemyDiedArgs(EnemyType.Orc, Element.Fire, new Vector2(1f, 0f), -1));
        effects.Spawn(new EnemyDiedArgs(EnemyType.Orc, Element.Fire, new Vector2(2f, 0f), -1));
        effects.Spawn(new EnemyDiedArgs(EnemyType.Orc, Element.Fire, new Vector2(3f, 0f), -1));
        Assert.Equal(3, effects.ActiveCount);

        DeathEffect fourth = effects.Spawn(new EnemyDiedArgs(EnemyType.Demon, Element.Arcane, new Vector2(4f, 0f), -1));

        Assert.Same(first, fourth);
        Assert.Equal(new Vector2(4f, 0f), fourth.Position);
        Assert.Equal(3, effects.ActiveCount);
        Assert.Equal(3, effects.Capacity);
    }

    [Fact]
    public void DeathEffects_PlayTheirStages_AndEnd()
    {
        var effects = new DeathEffectSystem(4);
        DeathEffect effect = effects.Spawn(new EnemyDiedArgs(EnemyType.Orc, Element.Fire, Vector2.Zero, -1));
        DeathEffect boss = effects.Spawn(new EnemyDiedArgs(EnemyType.Lethora, Element.Arcane, Vector2.Zero, -1));
        Assert.Equal(0, effect.Stage);
        Assert.Equal(GameConfig.Animation.BossDissolveDuration, boss.Duration);

        int lastStage = 0;
        for (float t = 0f; t < GameConfig.Animation.DissolveDuration * 0.99f; t += 1f / 60f)
        {
            effects.Update(1f / 60f);
            Assert.True(effect.Stage >= lastStage);
            lastStage = effect.Stage;
        }

        Assert.Equal(GameConfig.Animation.DissolveStages - 1, lastStage);
        effects.Update(0.1f);
        Assert.False(effect.IsActive);
        Assert.True(boss.IsActive);
        Assert.Equal(1, effects.ActiveCount);
    }

    [Fact]
    public void DeathEffects_StartOnEveryDeath_WithoutGrowing()
    {
        var enemies = new EnemySystem(GameConfig.MaxEnemies);
        var effects = new DeathEffectSystem(GameConfig.Animation.MaxDeathEffects, enemies);

        for (int round = 0; round < 3; round++)
        {
            for (int i = 0; i < GameConfig.MaxEnemies; i++)
            {
                enemies.Spawn(EnemyType.Orc, Element.Fire, new Vector2(i, 0f));
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            enemies.KillAll();
            enemies.RemoveDead();
            effects.Update(1f / 60f);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.Equal(GameConfig.Animation.MaxDeathEffects, effects.ActiveCount);
            if (round > 0)
            {
                Assert.Equal(0, allocated);
            }
        }
    }

    // ---- Victory delay ----

    [Fact]
    public void VictoryDelay_DoesNotChangeTheVictoryCondition()
    {
        var sequence = new RunEndSequence(victoryDelay: 1f);

        Assert.Equal(GameState.Playing, sequence.Evaluate(playerAlive: true, bossDefeated: false, enemiesAlive: 0));
        Assert.Equal(GameState.Playing, sequence.Evaluate(playerAlive: true, bossDefeated: true, enemiesAlive: 1));
        Assert.False(sequence.IsVictoryPending);

        Assert.Equal(GameState.Playing, sequence.Evaluate(playerAlive: true, bossDefeated: true, enemiesAlive: 0));
        Assert.True(sequence.IsVictoryPending); // decided the same frame the condition became true

        Assert.Equal(GameState.Playing, sequence.UpdatePending(0.6f));
        Assert.Equal(GameState.Victory, sequence.UpdatePending(0.6f));
        Assert.False(sequence.IsVictoryPending);
    }

    [Fact]
    public void VictoryDelay_LeavesGameOverImmediate_AndZeroDelayIsImmediate()
    {
        var delayed = new RunEndSequence(victoryDelay: 1f);
        Assert.Equal(GameState.GameOver, delayed.Evaluate(playerAlive: false, bossDefeated: true, enemiesAlive: 0));
        Assert.False(delayed.IsVictoryPending);

        var immediate = new RunEndSequence(victoryDelay: 0f);
        Assert.Equal(GameState.Victory, immediate.Evaluate(playerAlive: true, bossDefeated: true, enemiesAlive: 0));

        delayed.Evaluate(playerAlive: true, bossDefeated: true, enemiesAlive: 0);
        delayed.Reset();
        Assert.False(delayed.IsVictoryPending);
        Assert.Equal(GameState.Playing, delayed.UpdatePending(5f));
    }

    private static void Step(ref SpriteAnimator animator, Vector2 velocity, float seconds, float frame)
    {
        int frames = (int)MathF.Round(seconds / frame);
        for (int i = 0; i < frames; i++)
        {
            animator.Update(WalkerClips, Walker, frame, velocity);
        }
    }

    private static AnimationProfile ProfileByName(string name) => name switch
    {
        nameof(GameConfig.Animation.Mage) => GameConfig.Animation.Mage,
        nameof(GameConfig.Animation.Orc) => GameConfig.Animation.Orc,
        _ => GameConfig.Animation.Dragon,
    };

    private static int FirstOpaqueRow(PixelImage image)
    {
        for (int y = 0; y < image.Height; y++)
        {
            if (FirstOpaqueColumn(image, y) >= 0)
            {
                return y;
            }
        }

        return -1;
    }

    private static int FirstOpaqueColumn(PixelImage image, int row)
    {
        for (int x = 0; x < image.Width; x++)
        {
            if (image[x, row].A != 0)
            {
                return x;
            }
        }

        return -1;
    }
}
