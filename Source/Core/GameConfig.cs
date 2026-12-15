using System;
using AIGame.Core.Enums;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace AIGame.Core;

/// <summary>
/// Every tunable value of the game, grouped by topic. Distances are virtual-resolution pixels,
/// times are seconds, chances are 0..1. Logic code must read from here instead of hardcoding numbers.
/// </summary>
public static class GameConfig
{
    /// <summary>Global cap of simultaneously alive enemies (boss summons included).</summary>
    public const int MaxEnemies = 150;

    /// <summary>Frame timing.</summary>
    public static class Time
    {
        /// <summary>Upper bound of deltaTime so a lag spike or pause does not teleport entities.</summary>
        public const float MaxDeltaTime = 0.1f;

        /// <summary>False: one Update per frame with the real (clamped) delta. True would use MonoGame's fixed 60 Hz
        /// step, which runs several catch-up updates in one frame after a stall.</summary>
        public const bool UseFixedTimeStep = false;

        /// <summary>Wait for the monitor refresh, so the variable timestep does not spin at thousands of FPS.</summary>
        public const bool UseVSync = true;

        /// <summary>Menu animation clock wraps after this many seconds so it never loses float precision.</summary>
        public const float AnimationClockWrap = 3600f;
    }

    /// <summary>Virtual resolution and window.</summary>
    public static class Display
    {
        public const int VirtualWidth = 640;
        public const int VirtualHeight = 360;

        /// <summary>Initial window size as a multiple of the virtual resolution.</summary>
        public const int InitialWindowScale = 2;

        /// <summary>Smallest window client area as a multiple of the virtual resolution (1 = 640x360).</summary>
        public const int MinimumWindowScale = 1;
    }

    /// <summary>
    /// Sprite art, loaded at startup from files next to the executable and processed once (background removal,
    /// crop, area downscale). Sprites are VISUAL ONLY: colliders and every gameplay value are elsewhere and unchanged.
    /// </summary>
    public static class Sprites
    {
        /// <summary>Folder under the output directory.</summary>
        public const string Folder = "Assets/Sprites";

        /// <summary>Extensions tried in order for each file name, case-insensitively (the art comes as PNG and JPEG).</summary>
        public static readonly string[] Extensions = { ".png", ".jpg", ".jpeg" };

        /// <summary>File names (without extension) indexed by Element.</summary>
        public static readonly string[] PlayerFiles = { "mage_arcane", "mage_fire", "mage_lightning" };

        /// <summary>File names indexed by [EnemyType][Element] for the regular enemies.</summary>
        public static readonly string[][] EnemyFiles =
        {
            new[] { "orc_arcane", "orc_fire", "orc_lightning" },
            new[] { "demon_arcane", "demon_fire", "demon_lightning" },
            new[] { "dragon_arcane", "dragon_fire", "dragon_lightning" },
        };

        public const string BossFile = "lethora";

        public static readonly string[] GroundFiles = { "ground_01", "ground_02", "ground_03", "ground_04" };

        /// <summary>Every asset the game expects (17): mages, regular enemies, Lethora and the ground tiles. Used for the load summary.</summary>
        public static readonly string[] ExpectedAssets = BuildExpectedAssets();

        /// <summary>Debug overlay prefix for each sprite that is missing or failed to load.</summary>
        public const string MissingSpriteWarning = "MISSING SPRITE: ";

        private static string[] BuildExpectedAssets()
        {
            var names = new System.Collections.Generic.List<string>(PlayerFiles);
            foreach (string[] files in EnemyFiles)
            {
                names.AddRange(files);
            }

            names.Add(BossFile);
            names.AddRange(GroundFiles);
            return names.ToArray();
        }

        /// <summary>
        /// Height (virtual pixels), vertical draw offset and shadow of each character. The shadow is a soft ellipse
        /// drawn under the sprite, <c>ShadowOffsetY</c> pixels below the entity's position.
        /// </summary>
        public static readonly SpriteSettings Player = new(Height: 32, OffsetY: 0, ShadowWidth: 16, ShadowHeight: 5, ShadowOffsetY: 14, ShadowAlpha: 0.35f);

        /// <summary>Clones get their own smaller sprite (current clone/player size ratio), so nothing is scaled at draw time.</summary>
        public static readonly SpriteSettings Clone = new(Height: 21, OffsetY: 0, ShadowWidth: 10, ShadowHeight: 4, ShadowOffsetY: 9, ShadowAlpha: 0.2f);

        public static readonly SpriteSettings Orc = new(Height: 32, OffsetY: 0, ShadowWidth: 18, ShadowHeight: 5, ShadowOffsetY: 14, ShadowAlpha: 0.35f);

        public static readonly SpriteSettings Demon = new(Height: 40, OffsetY: 0, ShadowWidth: 22, ShadowHeight: 6, ShadowOffsetY: 18, ShadowAlpha: 0.35f);

        public static readonly SpriteSettings Dragon = new(Height: 56, OffsetY: 0, ShadowWidth: 34, ShadowHeight: 8, ShadowOffsetY: 25, ShadowAlpha: 0.35f);

        public static readonly SpriteSettings Lethora = new(Height: 72, OffsetY: 0, ShadowWidth: 40, ShadowHeight: 9, ShadowOffsetY: 33, ShadowAlpha: 0.4f);

        /// <summary>Draws the soft shadows. Static readonly so turning it off gives no unreachable-code warning.</summary>
        public static readonly bool ShadowsEnabled = true;

        /// <summary>Background key color of the character art (magenta).</summary>
        public static readonly Color KeyColor = new(255, 0, 255);

        /// <summary>Max per-channel difference from the key color for a border-connected pixel to be removed (JPEG noise).</summary>
        public const int KeyTolerance = 90;

        /// <summary>
        /// Background holes enclosed by the art (between an arm and the body) are removed only if they are a single
        /// region of at least <see cref="EnclosedKeyMinRegion"/> full-resolution pixels, all within this strict
        /// tolerance of the key color. Set the min region to 0 to keep every enclosed pixel.
        /// </summary>
        public const int EnclosedKeyTolerance = 60;

        public const int EnclosedKeyMinRegion = 150;

        /// <summary>Edge pixels whose red and blue are both at least this and exceed green by <see cref="FringeTintThreshold"/> are removed.</summary>
        public const int FringeMinRedBlue = 140;

        public const int FringeTintThreshold = 90;

        /// <summary>How far (0..1) the remaining edge pixels are blended toward their opaque neighbours.</summary>
        public const float EdgeCleanupStrength = 0.5f;

        /// <summary>Downscaled pixels with at least this average alpha become opaque; the rest transparent.</summary>
        public const float AlphaThreshold = 0.5f;

        /// <summary>Optional palette reduction of the character sprites to this many colors; 0 = off.</summary>
        public const int PaletteSize = 0;

        /// <summary>Ground tiles are downscaled to this size (virtual pixels) and tiled with no gaps.</summary>
        public const int GroundTileSize = 128;

        /// <summary>Relative frequency of each ground variant (same order as <see cref="GroundFiles"/>).</summary>
        public static readonly int[] GroundVariantWeights = { 55, 20, 15, 10 };

        /// <summary>The player faces left when the aim's X is below minus this (normalized aim), right above it.</summary>
        public const float PlayerFacingDeadZone = 0.15f;

        /// <summary>An enemy faces the player once it is more than this many pixels to either side (hysteresis).</summary>
        public const float EnemyFacingDeadZone = 4f;

        /// <summary>Settings of an enemy type (Lethora included).</summary>
        public static SpriteSettings GetEnemy(EnemyType type) => type switch
        {
            EnemyType.Orc => Orc,
            EnemyType.Demon => Demon,
            EnemyType.Dragon => Dragon,
            EnemyType.Lethora => Lethora,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown enemy type."),
        };
    }

    /// <summary>
    /// Procedural animation, death dissolve, Lethora's aura and the Victory screen delay. Visual only: no gameplay value
    /// lives here. Frames are generated once at load from the processed sprites (whole-pixel deformations only).
    /// </summary>
    public static class Animation
    {
        /// <summary>False draws frame 0 of every character, like before animation existed.</summary>
        public static readonly bool EnableAnimations = true;

        /// <summary>Below this speed (px/s) a character plays Idle instead of Move.</summary>
        public const float StoppedSpeedThreshold = 8f;

        /// <summary>Hurt shake: seconds between the 1 px left / right steps.</summary>
        public const float HurtShakeInterval = 0.05f;

        /// <summary>Death dissolve: number of pre-generated stages (stage 0 is the full sprite).</summary>
        public const int DissolveStages = 6;

        /// <summary>Death dissolve: how much (0..1) the crumble order favours the top rows over pure noise.</summary>
        public const float DissolveTopBias = 0.35f;

        public const float DissolveDuration = 0.45f;

        public const float BossDissolveDuration = 1.2f;

        /// <summary>Death dissolve: the effect drifts up 1 px every this many stages.</summary>
        public const int DissolveStagesPerDriftPixel = 2;

        /// <summary>Most death effects alive at once; a new one recycles the oldest.</summary>
        public const int MaxDeathEffects = 64;

        /// <summary>Hover shadows: width lost (px, on each side) per pixel of hover height.</summary>
        public const int ShadowShrinkPerHeightPixel = 1;

        /// <summary>Hover shadows: fraction of the shadow alpha lost per pixel of hover height.</summary>
        public const float ShadowFadePerHeightPixel = 0.12f;

        /// <summary>Lethora's aura: diameter (px), alpha range of the pulse, pulse speed (rad/s), colour and centre offset.</summary>
        public const int AuraDiameter = 96;
        public const float AuraMinAlpha = 0.18f;
        public const float AuraMaxAlpha = 0.4f;
        public const float AuraPulseSpeed = 2.5f;
        public static readonly Color AuraColor = new(170, 80, 255);

        /// <summary>Aura centre above Lethora's position (px).</summary>
        public const int AuraOffsetY = 6;

        /// <summary>
        /// Seconds the game stays frozen between Lethora's last enemy dying (Victory condition) and the Victory screen,
        /// so her dissolve can be seen. 0 = the Victory screen appears immediately.
        /// </summary>
        public const float VictoryScreenDelay = 1.0f;

        /// <summary>Debug slow motion: the time scales cycled by the debug key.</summary>
        public static readonly float[] DebugTimeScales = { 1f, 0.5f, 0.25f, 0.1f };

        public static readonly AnimationProfile Mage = new()
        {
            Archetype = AnimationArchetype.Walker,
            StrideLength = 48f,
            MoveBobHeight = 1,
            MoveLean = 1,
            MoveSquashRows = 1,
            IdlePeriod = 1.6f,
            IdleAmplitude = 1,
            AttackDuration = 0.25f,
            AttackWindUpShare = 0.35f,
            AttackStrikeShare = 0.35f,
            AttackLean = 1,
            AttackSquashRows = 1,
            AttackStretchRows = 1,
            CastDuration = 0.12f,
            CastStretchRows = 1,
            HurtDuration = 0.3f,
            HurtAmplitude = 1,
        };

        public static readonly AnimationProfile Orc = new()
        {
            Archetype = AnimationArchetype.Heavy,
            StrideLength = 40f,
            MoveBobHeight = 2,
            MoveLean = 1,
            MoveSquashRows = 2,
            IdlePeriod = 1.2f,
            IdleAmplitude = 1,
            AttackDuration = 0.24f,
            AttackWindUpShare = 0.35f,
            AttackStrikeShare = 0.35f,
            AttackLean = 2,
            AttackSquashRows = 2,
            AttackStretchRows = 1,
            HurtDuration = 0.1f,
            HurtAmplitude = 1,
        };

        public static readonly AnimationProfile Demon = new()
        {
            Archetype = AnimationArchetype.Hover,
            StrideLength = 60f,
            MoveLean = 1,
            MoveSquashRows = 1,
            IdlePeriod = 1.4f,
            IdleAmplitude = 1,
            HoverAmplitude = 2,
            HoverPeriod = 1.2f,
            AttackDuration = 0.35f,
            AttackWindUpShare = 0.35f,
            AttackStrikeShare = 0.35f,
            AttackLean = 2,
            AttackSquashRows = 1,
            AttackStretchRows = 2,
            HurtDuration = 0.1f,
            HurtAmplitude = 1,
        };

        public static readonly AnimationProfile Dragon = new()
        {
            Archetype = AnimationArchetype.Hover,
            StrideLength = 50f,
            MoveLean = 1,
            MoveSquashRows = 1,
            IdlePeriod = 1.6f,
            IdleAmplitude = 1,
            HoverAmplitude = 3,
            HoverPeriod = 1.6f,
            AttackDuration = 0.4f,
            AttackWindUpShare = 0.35f,
            AttackStrikeShare = 0.35f,
            AttackLean = 2,
            AttackSquashRows = 2,
            AttackStretchRows = 2,
            HurtDuration = 0.1f,
            HurtAmplitude = 1,
        };

        public static readonly AnimationProfile Lethora = new()
        {
            Archetype = AnimationArchetype.Hover,
            StrideLength = 50f,
            MoveLean = 1,
            MoveSquashRows = 1,
            IdlePeriod = 2f,
            IdleAmplitude = 1,
            HoverAmplitude = 3,
            HoverPeriod = 2f,
            AttackDuration = 0.45f,
            AttackWindUpShare = 0.35f,
            AttackStrikeShare = 0.35f,
            AttackLean = 2,
            AttackSquashRows = 2,
            AttackStretchRows = 3,
            HurtDuration = 0.1f,
            HurtAmplitude = 1,
        };

        /// <summary>Profile of an enemy type (Lethora included).</summary>
        public static AnimationProfile GetEnemy(EnemyType type) => type switch
        {
            EnemyType.Orc => Orc,
            EnemyType.Demon => Demon,
            EnemyType.Dragon => Dragon,
            EnemyType.Lethora => Lethora,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown enemy type."),
        };
    }

    /// <summary>
    /// Visual feedback only (no gameplay effect). Each effect can be switched off here. The switches are static
    /// readonly rather than const so turning one off does not produce unreachable-code warnings.
    /// </summary>
    public static class Effects
    {
        public static readonly bool ScreenShakeEnabled = true;

        public static readonly bool ParticlesEnabled = true;

        public static readonly bool EnemyPopEnabled = true;

        /// <summary>Shake when the player takes damage: peak offset in virtual pixels and duration in seconds.</summary>
        public const float PlayerHitShakeStrength = 2f;

        public const float PlayerHitShakeDuration = 0.2f;

        /// <summary>Stronger shake when Lethora dies.</summary>
        public const float BossDeathShakeStrength = 6f;

        public const float BossDeathShakeDuration = 0.9f;

        /// <summary>Hard cap on live particles; new particles are skipped while it is reached.</summary>
        public const int MaxParticles = 600;

        /// <summary>Particles per projectile hit (projectile element color) and per enemy death (enemy element color).</summary>
        public const int HitParticleCount = 3;

        public const int DeathParticleCount = 10;

        /// <summary>Lethora's death burst.</summary>
        public const int BossDeathParticleCount = 60;

        public const float ParticleMinSpeed = 30f;

        public const float ParticleMaxSpeed = 110f;

        public const float ParticleMinLifetime = 0.25f;

        public const float ParticleMaxLifetime = 0.5f;

        /// <summary>Exponential slow-down per second.</summary>
        public const float ParticleDrag = 4f;

        /// <summary>Particle square size in virtual pixels.</summary>
        public const int ParticleSize = 2;

        /// <summary>Extra size (fraction of the body) an enemy shows at the start of its hit flash, shrinking to 0.</summary>
        public const float EnemyPopScale = 0.25f;
    }

    /// <summary>Key bindings.</summary>
    public static class Controls
    {
        public const Keys MoveUp = Keys.W;
        public const Keys MoveLeft = Keys.A;
        public const Keys MoveDown = Keys.S;
        public const Keys MoveRight = Keys.D;
        public const Keys Start = Keys.Enter;
        public const Keys Pause = Keys.Escape;
        public const Keys Restart = Keys.R;

        /// <summary>Alt (either) + this key toggles borderless fullscreen / windowed.</summary>
        public const Keys ToggleFullscreen = Keys.Enter;

        public const Keys FullscreenModifierLeft = Keys.LeftAlt;

        public const Keys FullscreenModifierRight = Keys.RightAlt;

        /// <summary>Quits the game from the main menu.</summary>
        public const Keys Quit = Keys.Escape;

        /// <summary>Debug builds only: forces Game Over from Playing.</summary>
        public const Keys DebugForceGameOver = Keys.PageDown;

        /// <summary>Debug builds only: forces Victory from Playing.</summary>
        public const Keys DebugForceVictory = Keys.PageUp;

        /// <summary>Debug builds only: toggles the whole HUD.</summary>
        public const Keys DebugToggleHud = Keys.F11;

        /// <summary>Debug builds only: toggles the debug text overlay (FPS, counts, intensity).</summary>
        public const Keys DebugToggleOverlay = Keys.F12;

        /// <summary>Returns to the main menu from the pause, Game Over and Victory screens.</summary>
        public const Keys ReturnToMenu = Keys.Q;

        /// <summary>Debug builds only: add one stack of FireRate / Damage / ExtraProjectile / Clone / Regeneration.</summary>
        public const Keys DebugAddFireRate = Keys.F1;
        public const Keys DebugAddDamage = Keys.F2;
        public const Keys DebugAddExtraProjectile = Keys.F3;
        public const Keys DebugAddClone = Keys.F4;
        public const Keys DebugAddRegeneration = Keys.F5;

        /// <summary>Debug builds only: spawn an Arcane / Fire / Lightning type-change pickup at the mouse.</summary>
        public const Keys DebugSpawnArcanePickup = Keys.F6;
        public const Keys DebugSpawnFirePickup = Keys.F7;
        public const Keys DebugSpawnLightningPickup = Keys.F8;

        /// <summary>Debug builds only: spawn a guaranteed drop (70/30 split) at the mouse.</summary>
        public const Keys DebugSpawnGuaranteedDrop = Keys.F9;

        /// <summary>Debug builds only: toggle a 100% drop chance.</summary>
        public const Keys DebugToggleAlwaysDrop = Keys.F10;

        /// <summary>Debug builds only: switch the frequent log lines (hits, deaths) on or off.</summary>
        public const Keys DebugToggleVerboseLog = Keys.L;

        /// <summary>Debug builds only: worst-case stress test (enemy cap, clones, extra projectiles, god mode).</summary>
        public const Keys DebugStressTest = Keys.P;

        /// <summary>Debug builds only: go to the boss phase through the normal phase flow.</summary>
        public const Keys DebugJumpToBoss = Keys.M;

        /// <summary>Debug builds only: deal damage to Lethora / set her HP to a fraction (values in GameConfig.Boss).</summary>
        public const Keys DebugDamageBoss = Keys.J;
        public const Keys DebugSetBossLowHp = Keys.H;

        /// <summary>Debug builds only: spawn an Orc / Demon / Dragon at the mouse with a random element.</summary>
        public const Keys DebugSpawnOrc = Keys.Z;
        public const Keys DebugSpawnDemon = Keys.X;
        public const Keys DebugSpawnDragon = Keys.C;

        /// <summary>Debug builds only: spawn a ring of Orcs around the player.</summary>
        public const Keys DebugSpawnOrcRing = Keys.V;

        /// <summary>Debug builds only: toggle player invulnerability (god mode).</summary>
        public const Keys DebugToggleGodMode = Keys.B;

        /// <summary>Debug builds only: end the current phase's timer now (go to WaitingForClear).</summary>
        public const Keys DebugSkipPhase = Keys.N;

        /// <summary>Debug builds only: kill every enemy through the normal death path.</summary>
        public const Keys DebugKillAllEnemies = Keys.K;

        /// <summary>Debug builds only: switch between the sprite art and the placeholders (characters and ground).</summary>
        public const Keys DebugToggleSprites = Keys.G;

        /// <summary>Debug builds only: draw the collider circles, each clone's fire direction and number, and Lethora's summon rings and spawn markers.</summary>
        public const Keys DebugToggleColliders = Keys.O;

        /// <summary>Debug builds only: turn the character animations on / off (off = frame 0).</summary>
        public const Keys DebugToggleAnimations = Keys.T;

        /// <summary>Debug builds only: cycle the slow-motion time scale (GameConfig.Animation.DebugTimeScales).</summary>
        public const Keys DebugCycleTimeScale = Keys.Y;

        /// <summary>Debug builds only: show each enemy's animator state and frame index.</summary>
        public const Keys DebugToggleAnimatorLabels = Keys.U;

        /// <summary>Debug builds only: go to the next phase now (clears the field, then the normal phase change).</summary>
        public const Keys DebugAdvancePhase = Keys.I;
    }

    /// <summary>Random number generation. One seedable Random is created at startup and injected.</summary>
    public static class Rng
    {
        /// <summary>When true the game always uses <see cref="FixedSeed"/>, so runs are reproducible.</summary>
        public static readonly bool UseFixedSeed = false;

        public static readonly int FixedSeed = 12345;
    }

    /// <summary>The mage controlled by the player.</summary>
    public static class Player
    {
        public const Element StartingElement = Element.Arcane;
        public const float MoveSpeed = 140f;
        public const float InvulnerabilityDuration = 0.3f;
        public const float ColliderRadius = 6f;

        public const float ProjectileSpeed = 400f;
        public const float ProjectileRange = 400f;

        /// <summary>Maximum number of enemies one projectile can hit; each enemy is hit once.</summary>
        public const int ProjectileMaxPierce = 10;

        public const float ProjectileColliderRadius = 3f;

        /// <summary>World position where every run starts.</summary>
        public static readonly Vector2 SpawnPosition = Vector2.Zero;

        /// <summary>Aim direction (normalized) before the mouse first moves.</summary>
        public static readonly Vector2 InitialAimDirection = Vector2.UnitX;

        /// <summary>Below this mouse-to-player distance the previous aim direction is kept.</summary>
        public const float MinAimDistance = 0.5f;

        /// <summary>Side of the placeholder square drawn for the player.</summary>
        public const int DrawSize = 12;

        /// <summary>While invulnerable the player is hidden and shown alternately for this long.</summary>
        public const float InvulnerabilityBlinkInterval = 0.08f;

        // Indexed by PhaseId. The boss fight uses the Phase 3 stats.
        private static readonly PlayerPhaseStats[] StatsByPhase =
        {
            new(MaxHp: 500, BaseDamage: 150f, AttacksPerSecond: 1f),
            new(MaxHp: 700, BaseDamage: 400f, AttacksPerSecond: 1f),
            new(MaxHp: 1500, BaseDamage: 700f, AttacksPerSecond: 1f),
            new(MaxHp: 1500, BaseDamage: 700f, AttacksPerSecond: 1f),
        };

        /// <summary>Player stats for the given phase.</summary>
        public static PlayerPhaseStats GetStats(PhaseId phase) => StatsByPhase[(int)phase];
    }

    /// <summary>Regular enemies. Elemental variants share these stats.</summary>
    public static class Enemies
    {
        /// <summary>Number of regular enemy types (Orc, Demon, Dragon); the first values of EnemyType. Lethora is not rolled.</summary>
        public const int RegularTypeCount = 3;

        /// <summary>Enemy slots kept free for Lethora, so she can always spawn. Regular enemies use the rest of the cap.</summary>
        public const int ReservedBossSlots = 1;

        public const float ProjectileSpeed = 220f;

        /// <summary>How far an enemy projectile travels before it disappears.</summary>
        public const float ProjectileRange = 400f;

        public const float ProjectileColliderRadius = 3f;

        /// <summary>How far a ranged enemy may drift from its keep-distance before it moves again.</summary>
        public const float KeepDistanceTolerance = 20f;

        /// <summary>A repositioning ranged enemy stops once it is this close to its exact keep-distance.</summary>
        public const float KeepDistanceArrivalTolerance = 1f;

        /// <summary>
        /// Melee enemies stop approaching when the gap between the colliders is this fraction of their melee range,
        /// so a small player step does not take them out of range at once.
        /// </summary>
        public const float MeleeApproachFraction = 0.5f;

        /// <summary>Fraction of the overlap between two enemies removed per second by the soft separation.</summary>
        public const float SeparationStrength = 12f;

        /// <summary>Largest enemy collider radius (Lethora); pads the separation query.</summary>
        public const float MaxColliderRadius = 20f;

        /// <summary>Angle step in radians (golden angle) used to push apart enemies standing on the exact same point.</summary>
        public const float CoincidentSeparationAngleStep = 2.39996f;

        public const float HitFlashDuration = 0.1f;

        /// <summary>Seconds of float rounding tolerated when checking whether a cooldown has ended.</summary>
        public const float TimerEpsilon = 0.001f;

        // Indexed by EnemyType.
        private static readonly EnemyStats[] StatsByType =
        {
            // Orc: chases, melee only. The design value was 40 dmg at 3/s, but the player's 0.5 s invulnerability
            // capped landed hits at 2/s, so it attacks 2/s and the third hit's damage is split over the two (60 each).
            // The invulnerability is now 0.3 s (approved balance change), so every Orc attack lands: still 2 hits/s.
            new(MaxHp: 300, Damage: 60f, AttacksPerSecond: 2f, MoveSpeed: 90f,
                MeleeRange: 20f, RangedAttackRange: 0f, RangedAttackCooldown: 0f,
                KeepDistance: 0f, KeepDistanceTolerance: 0f, ColliderRadius: 6f),

            // Demon: chases, melee + long-range attack that is prioritized when off cooldown.
            new(MaxHp: 800, Damage: 100f, AttacksPerSecond: 1f, MoveSpeed: 110f,
                MeleeRange: 28f, RangedAttackRange: 180f, RangedAttackCooldown: 3f,
                KeepDistance: 0f, KeepDistanceTolerance: 0f, ColliderRadius: 8f),

            // Dragon: ranged only, keeps its distance.
            new(MaxHp: 2500, Damage: 200f, AttacksPerSecond: 1f, MoveSpeed: 60f,
                MeleeRange: 0f, RangedAttackRange: 260f, RangedAttackCooldown: 0f,
                KeepDistance: 200f, KeepDistanceTolerance: KeepDistanceTolerance, ColliderRadius: 14f),
        };

        // Indexed by EnemyType (regular types): side of the placeholder square.
        private static readonly int[] DrawSizeByType = { 12, 16, 28 };

        /// <summary>Stats of the given enemy type; Lethora uses <see cref="Boss.Stats"/>.</summary>
        public static EnemyStats GetStats(EnemyType type) =>
            type == EnemyType.Lethora ? Boss.Stats : StatsByType[(int)type];

        /// <summary>Side of the placeholder square drawn for the given enemy type.</summary>
        public static int GetDrawSize(EnemyType type) =>
            type == EnemyType.Lethora ? Boss.DrawSize : DrawSizeByType[(int)type];

        /// <summary>Demon marker: dark square in the centre.</summary>
        public const int DemonMarkerSize = 6;

        /// <summary>Dragon marker: dark frame inside the square.</summary>
        public const int DragonMarkerThickness = 3;

        public static readonly Color MarkerColor = new(25, 20, 30);
        public static readonly Color HitFlashColor = Color.White;

        public const int HpBarHeight = 2;

        /// <summary>Gap between the top of the enemy and its HP bar.</summary>
        public const int HpBarGap = 2;

        public static readonly Color HpBarBackColor = new(20, 20, 20);
        public static readonly Color HpBarFillColor = new(220, 60, 60);

        /// <summary>Enemy projectiles in flight at once.</summary>
        public const int ProjectilePoolCapacity = 256;

        /// <summary>Side of the colored core of an enemy projectile.</summary>
        public const int ProjectileDrawSize = 6;

        /// <summary>Outline that tells enemy projectiles apart from the player's.</summary>
        public const int ProjectileOutlineThickness = 1;

        public static readonly Color ProjectileOutlineColor = new(150, 0, 0);
    }

    /// <summary>The boss Lethora.</summary>
    public static class Boss
    {
        public const Element Element = Enums.Element.Arcane;

        public static readonly EnemyStats Stats = new(
            MaxHp: 30000, Damage: 300f, AttacksPerSecond: 1f, MoveSpeed: 50f,
            MeleeRange: 0f, RangedAttackRange: 300f, RangedAttackCooldown: 0f,
            KeepDistance: 240f, KeepDistanceTolerance: Enemies.KeepDistanceTolerance, ColliderRadius: 20f);

        /// <summary>
        /// Delay between the death of the last member of the current summoned group and the next summon.
        /// Summoned groups use the Boss phase definition (intensity 1.0 -> 12 enemies, Orc 20 / Demon 50 / Dragon 30).
        /// </summary>
        public const float SummonDelay = 5f;

        /// <summary>Side of the placeholder square (bigger than the Dragon).</summary>
        public const int DrawSize = 36;

        /// <summary>Darker square drawn inside her body.</summary>
        public const int InnerSquareSize = 18;
        public static readonly Color InnerSquareColor = new(80, 30, 120);

        /// <summary>Crown on top of her body: a base band and three spikes.</summary>
        public const int CrownBaseHeight = 3;
        public const int CrownSpikeWidth = 4;
        public const int CrownSpikeHeight = 4;
        public static readonly Color CrownColor = new(255, 210, 60);

        /// <summary>Debug builds only: damage dealt by the J key and the HP fraction set by the H key.</summary>
        public const float DebugDamage = 1000f;
        public const float DebugHpFraction = 0.10f;

        /// <summary>Lethora keeps exactly one summoned group alive at a time.</summary>
        public const int MaxActiveSummonGroups = 1;

        /// <summary>Lethora always drops one power-up (same split as regular drops).</summary>
        public const float DropChance = 1f;

        // ---- Summons: every group (the first included) appears in a ring around her current position ----

        /// <summary>
        /// Ring around Lethora's centre where summoned members appear (pixels). The minimum is raised in code to at
        /// least her collider radius plus the largest regular enemy collider radius.
        /// </summary>
        public const float SummonRingMinRadius = 40f;
        public const float SummonRingMaxRadius = 90f;

        /// <summary>Members are not placed closer than this to the player when a valid candidate exists.</summary>
        public const float SummonMinPlayerDistance = 60f;

        /// <summary>Preferred minimum distance between members of the same summoned group.</summary>
        public const float SummonMemberSpacing = 12f;

        /// <summary>Candidate positions tried per member before keeping the best one found.</summary>
        public const int SummonMaxAttempts = 8;

        /// <summary>Summoned enemies neither move nor attack for this long (they can be hit and die). 0 = off.</summary>
        public const float SummonGraceTime = 0.5f;

        /// <summary>Summoned enemies fade in from transparent to opaque over this time. 0 = off.</summary>
        public const float SummonEmergeDuration = 0.35f;

        /// <summary>Summon effect: an expanding ring on the ground at each member's position, plus a few particles.</summary>
        public const float SummonEffectDuration = 0.6f;
        public const int SummonEffectCap = 48;
        public const int SummonEffectMaxRadius = 14;
        public const float SummonEffectStartAlpha = 0.9f;
        public static readonly Color SummonEffectColor = new(170, 80, 255);
        public const int SummonParticleCount = 4;
        public static readonly Color SummonParticleColor = new(200, 130, 255);

        /// <summary>Lethora's aura pulses stronger for this long after a summon, adding this much alpha at the start.</summary>
        public const float SummonAuraBoostDuration = 0.6f;
        public const float SummonAuraBoostStrength = 0.4f;
    }

    /// <summary>Phase timing and enemy intensity.</summary>
    public static class Phases
    {
        /// <summary>Length of each normal phase. Starts when the previous phase's field is cleared.</summary>
        public const float NormalPhaseDuration = 120f;

        /// <summary>The boss phase has no timer; it ends when Lethora and her summons are dead.</summary>
        public const float UntimedDuration = 0f;

        /// <summary>Spawn weights of a phase are whole percentages and must add up to this.</summary>
        public const int SpawnWeightTotal = 100;

        /// <summary>
        /// Debug builds only: when set, every timed phase lasts this many seconds instead of its configured duration.
        /// Ignored in Release.
        /// </summary>
        public static readonly float? DebugPhaseDurationOverride = null;

        // Indexed by PhaseId.
        private static readonly PhaseDefinition[] DefinitionByPhase =
        {
            new(Duration: NormalPhaseDuration, Intensity: 0.4f, OrcWeight: 85, DemonWeight: 15, DragonWeight: 0,
                DropChance: 0.20f, GroupInterval: Spawning.GroupInterval),
            new(Duration: NormalPhaseDuration, Intensity: 0.6f, OrcWeight: 50, DemonWeight: 40, DragonWeight: 10,
                DropChance: 0.30f, GroupInterval: Spawning.GroupInterval),
            new(Duration: NormalPhaseDuration, Intensity: 0.8f, OrcWeight: 20, DemonWeight: 50, DragonWeight: 30,
                DropChance: 0.40f, GroupInterval: Spawning.GroupInterval),
            new(Duration: UntimedDuration, Intensity: 1.0f, OrcWeight: 20, DemonWeight: 50, DragonWeight: 30,
                DropChance: 0.40f, GroupInterval: Spawning.GroupInterval),
        };

        /// <summary>Duration, intensity, spawn weights, drop chance and group interval of the phase.</summary>
        public static PhaseDefinition GetDefinition(PhaseId phase) => DefinitionByPhase[(int)phase];

        /// <summary>Debug builds only: asserts that every phase's spawn weights add up to <see cref="SpawnWeightTotal"/>.</summary>
        [System.Diagnostics.Conditional("DEBUG")]
        public static void ValidateDefinitions()
        {
            for (int i = 0; i < DefinitionByPhase.Length; i++)
            {
                System.Diagnostics.Debug.Assert(
                    DefinitionByPhase[i].TotalSpawnWeight == SpawnWeightTotal,
                    $"Spawn weights of {(PhaseId)i} must add up to {SpawnWeightTotal}.");
            }
        }
    }

    /// <summary>Element multiplier table and placeholder colors.</summary>
    public static class Elements
    {
        public const float StrongMultiplier = 1.5f;
        public const float WeakMultiplier = 0.5f;
        public const float NeutralMultiplier = 1.0f;

        public const int Count = 3;

        // Row = attacker, column = target, both in Element order (Arcane, Fire, Lightning).
        private static readonly float[] MultiplierTable =
        {
            //            vs Arcane          vs Fire            vs Lightning
            /* Arcane */    NeutralMultiplier, WeakMultiplier,    StrongMultiplier,
            /* Fire */      StrongMultiplier,  NeutralMultiplier, WeakMultiplier,
            /* Lightning */ WeakMultiplier,    StrongMultiplier,  NeutralMultiplier,
        };

        /// <summary>Raw multiplier table lookup. Use ElementRules.GetMultiplier in game code.</summary>
        public static float GetTableValue(Element attacker, Element target) =>
            MultiplierTable[((int)attacker * Count) + (int)target];

        public static readonly Color ArcaneColor = new(155, 75, 220);
        public static readonly Color FireColor = new(255, 140, 30);
        public static readonly Color LightningColor = new(255, 225, 50);
    }

    /// <summary>Timed power-ups. Every stack has its own independent timer.</summary>
    public static class PowerUps
    {
        public const float Duration = 60f;

        /// <summary>Additive attack-rate bonus per stack (0.25 = +25%).</summary>
        public const float FireRateBonusPerStack = 0.25f;

        /// <summary>Additive damage bonus per stack (0.25 = +25%).</summary>
        public const float DamageBonusPerStack = 0.25f;

        public const int ExtraProjectilesPerStack = 1;
        public const float ExtraProjectileSpreadDegrees = 10f;

        public const float RegenerationPerSecondPerStack = 10f;

        public const int ClonesPerStack = 1;

        /// <summary>
        /// Technical safety cap of stacks per power-up type so a very long run cannot hurt performance.
        /// Not a design limit: at the cap, a new stack replaces the oldest one.
        /// </summary>
        public const int MaxStacksPerType = 20;

        /// <summary>
        /// Distance from the player to a clone of the first ring. Each clone stands in the direction of its own slot
        /// (see CloneSlots: clone 1 behind, 2 left, 3 right, 4 left-back, ...) and fires that way.
        /// </summary>
        public const float CloneOffsetDistance = 24f;

        /// <summary>Clones per ring around the player; clone k is in ring (k - 1) / CloneRingSize.</summary>
        public const int CloneRingSize = 8;

        /// <summary>Extra distance from the player for each ring after the first, in pixels.</summary>
        public const float CloneRingDistanceStep = 10f;

        /// <summary>Clone damage as a fraction of the player's effective damage.</summary>
        public const float CloneDamageMultiplier = 1.0f;

        /// <summary>Exponential follow speed of clones toward their slots (higher is snappier).</summary>
        public const float CloneFollowSharpness = 14f;

        /// <summary>Clone placeholder: side in pixels and opacity.</summary>
        public const int CloneDrawSize = 8;
        public const float CloneAlpha = 0.55f;

        /// <summary>Placeholder colors per PowerUpType (FireRate, Damage, ExtraProjectile, Clone, Regeneration).</summary>
        private static readonly Color[] ColorByType =
        {
            new(60, 200, 255),
            new(230, 40, 40),
            new(60, 220, 90),
            new(235, 235, 245),
            new(255, 120, 200),
        };

        /// <summary>Placeholder color of a power-up type.</summary>
        public static Color GetColor(PowerUpType type) => ColorByType[(int)type];

        public const int TypeCount = 5;
    }

    /// <summary>Enemy group spawning for the normal phases.</summary>
    public static class Spawning
    {
        public const int BaseGroupSize = 12;
        public const float GroupInterval = 8f;
        public const int MaxActiveGroups = 3;

        /// <summary>A group stops counting as active when fewer than this fraction of its members are alive.</summary>
        public const float InactiveGroupThreshold = 0.10f;

        /// <summary>Distance outside the camera view where groups appear.</summary>
        public const float SpawnMarginOutsideView = 32f;

        /// <summary>Radius of the cluster a group spawns in.</summary>
        public const float GroupClusterRadius = 40f;

        /// <summary>Most groups tracked at once. Every tracked group has a living member, so the enemy cap bounds it.</summary>
        public const int MaxTrackedGroups = MaxEnemies;

        /// <summary>GroupId of enemies that belong to no group (debug spawns).</summary>
        public const int NoGroup = -1;

        /// <summary>round(BaseGroupSize * intensity), halves rounded up: 5 / 7 / 10 / 12 for 0.4 / 0.6 / 0.8 / 1.0.</summary>
        public static int GetGroupSize(float intensity) =>
            (int)MathF.Round(BaseGroupSize * intensity, MidpointRounding.AwayFromZero);
    }

    /// <summary>Items dropped by enemies.</summary>
    public static class Pickups
    {
        public const float Lifetime = 15f;

        /// <summary>Within this distance (centre to centre) the pickup moves toward the player.</summary>
        public const float MagnetRadius = 48f;
        public const float MagnetSpeed = 200f;

        /// <summary>Collected when the pickup circle overlaps the player circle.</summary>
        public const float ColliderRadius = 5f;

        /// <summary>Pickups blink during the last seconds of their lifetime.</summary>
        public const float BlinkWarningTime = 3f;
        public const float BlinkInterval = 0.12f;

        /// <summary>Pickups on the ground at once; when full, the oldest one is recycled.</summary>
        public const int MaxPickups = 64;

        /// <summary>Drop split weights, out of <see cref="DropWeightTotal"/>: 14 per power-up type (70) and 10 per element (30).</summary>
        public const int WeightPerPowerUpType = 14;
        public const int WeightPerElement = 10;
        public const int DropWeightTotal = 100;

        /// <summary>Timed power-up pickup: the shared power-up icon frame (same as the HUD), drawn at this scale.</summary>
        public const int PowerUpIconScale = 1;

        /// <summary>Type-change pickup: diamond in the element color with a black centre.</summary>
        public const int ElementDrawSize = 9;
        public const int ElementCenterSize = 3;
        public static readonly Color ElementCenterColor = Color.Black;
    }

    /// <summary>Broad-phase spatial hash grid, rebuilt every frame.</summary>
    public static class Collision
    {
        /// <summary>Cell side in world pixels (larger than the biggest collider diameter).</summary>
        public const float GridCellSize = 64f;

        /// <summary>Hash table size; must be a power of two.</summary>
        public const int GridBucketCount = 1024;

        /// <summary>Colliders per frame: enemy cap plus room for the boss.</summary>
        public const int MaxColliders = 256;

        /// <summary>(collider, cell) pairs per frame. A collider smaller than a cell touches at most 4 cells.</summary>
        public const int MaxGridEntries = MaxColliders * 4;

        /// <summary>Candidates returned by one broad-phase query.</summary>
        public const int MaxCandidatesPerQuery = 128;
    }

    /// <summary>Projectile pooling and drawing.</summary>
    public static class Projectiles
    {
        /// <summary>Player and clone projectiles in flight. Large stacks of ExtraProjectile and Clone need room; shots past it are skipped.</summary>
        public const int PoolCapacity = 1024;

        /// <summary>Side of the placeholder square drawn for a projectile.</summary>
        public const int DrawSize = 4;
    }

    /// <summary>Debug-build enemy spawning keys. Unused in Release.</summary>
    public static class DebugSpawning
    {
        public const int OrcRingCount = 10;
        public const float OrcRingRadius = 200f;
    }

    /// <summary>Debug-build tools: logging, overlay and stress test. Unused in Release.</summary>
    public static class DebugTools
    {
        /// <summary>The frequent log lines (every hit, every death) start switched off.</summary>
        public const bool VerboseLogByDefault = false;

        /// <summary>Collider outline colors of the player and the enemies.</summary>
        public static readonly Color PlayerColliderColor = new(80, 255, 120);
        public static readonly Color EnemyColliderColor = new(255, 70, 70);

        /// <summary>Animator labels: gap (px) above the sprite's half height, and colour.</summary>
        public const int AnimatorLabelGap = 12;
        public static readonly Color AnimatorLabelColor = new(255, 255, 160);

        /// <summary>Clone direction lines (shown with the collider overlay): length in pixels and opacity.</summary>
        public const float CloneDirectionLineLength = 28f;
        public const float CloneDirectionLineAlpha = 0.8f;

        /// <summary>Summon overlay (shown with the collider overlay): spawn-marker lifetime, size and colors.</summary>
        /// <summary>Color of the MISSING SPRITE warnings (Debug builds, bottom-right).</summary>
        public static readonly Color MissingSpriteColor = new(255, 90, 90);

        public const float SummonMarkerDuration = 3f;
        public const int SummonMarkerSize = 3;
        public static readonly Color SummonRingColor = new(200, 120, 255);
        public static readonly Color SummonMarkerColor = new(255, 255, 255);

        /// <summary>Seconds over which the overlay averages frame time, FPS and allocated bytes.</summary>
        public const float MeasureWindow = 1f;

        /// <summary>Stress test: distance from the player at which the replacement enemies appear.</summary>
        public const float StressSpawnRadius = 220f;

        /// <summary>Stress test: power-up stacks kept active.</summary>
        public const int StressCloneStacks = 5;

        public const int StressExtraProjectileStacks = 4;

        public const int StressFireRateStacks = 4;

        public const int StressDamageStacks = 4;
    }

    /// <summary>Debug-build phase info in the window title. Unused in Release.</summary>
    public static class DebugPhaseInfo
    {
        /// <summary>Seconds between window title refreshes (at most 4 per second).</summary>
        public const float TitleRefreshInterval = 0.25f;
    }

    /// <summary>Camera behaviour and background grid.</summary>
    public static class Camera
    {
        /// <summary>Exponential follow speed (higher is snappier).</summary>
        public const float FollowSharpness = 8f;

        public const int BackgroundTileSize = 32;

        /// <summary>Checkerboard colors of the placeholder world background.</summary>
        public static readonly Color BackgroundTileColorA = new(34, 40, 52);
        public static readonly Color BackgroundTileColorB = new(40, 47, 61);
    }

    /// <summary>Bitmap font, HUD layout and screens. Everything is laid out in the 640x360 virtual resolution.</summary>
    public static class UI
    {
        // ---- General ----
        public static readonly Color LetterboxColor = Color.Black;
        public static readonly Color TextColor = new(235, 235, 245);
        public static readonly Color DimTextColor = new(160, 160, 180);
        public static readonly Color WarningColor = new(255, 90, 60);
        public static readonly Color PanelColor = new(0, 0, 0, 150);
        public static readonly Color BarBackColor = new(25, 20, 32);
        public static readonly Color BarBorderColor = new(235, 235, 245);

        /// <summary>Distance between the HUD and the edges of the virtual screen.</summary>
        public const int Margin = 6;

        /// <summary>Border of every HUD bar.</summary>
        public const int BarBorder = 1;

        /// <summary>Padding inside the semi-transparent HUD panels.</summary>
        public const int PanelPadding = 3;

        // ---- Bitmap font (5x7 glyphs) ----
        public const int GlyphWidth = 5;
        public const int GlyphHeight = 7;

        /// <summary>Empty columns between two glyphs and empty rows between two lines, before scaling.</summary>
        public const int GlyphSpacing = 1;
        public const int LineSpacing = 3;

        /// <summary>Drop shadow offset in virtual pixels (not scaled).</summary>
        public const int ShadowOffset = 1;
        public static readonly Color ShadowColor = Color.Black;

        /// <summary>Longest text a reusable HUD text buffer can hold.</summary>
        public const int TextBufferCapacity = 64;

        public const int TextScale = 1;
        public const int LargeTextScale = 2;
        public const int HeadingScale = 3;
        public const int TitleScale = 4;

        // ---- Icons (7x7 patterns shared by the HUD and the pickups) ----
        public const int IconPatternSize = 7;

        /// <summary>Frame around a power-up icon: border and dark padding, in pattern pixels.</summary>
        public const int IconFrameBorder = 1;
        public const int IconFramePadding = 1;
        public static readonly Color IconFrameBorderColor = Color.White;
        public static readonly Color IconFrameBackColor = new(20, 18, 28);

        // ---- Player HP (top-left) ----
        public const int HpBarWidth = 120;
        public const int HpBarHeight = 11;

        /// <summary>HP bar color goes from low to mid to high as the HP ratio rises.</summary>
        public static readonly Color HpLowColor = new(220, 50, 50);
        public static readonly Color HpMidColor = new(240, 200, 60);
        public static readonly Color HpHighColor = new(80, 220, 90);

        /// <summary>HP ratio at which the bar is exactly the mid color.</summary>
        public const float HpColorMidpoint = 0.5f;
        public static readonly Color HpFlashColor = Color.White;

        /// <summary>The bar alternates with the flash color at this interval while the post-hit invulnerability lasts.</summary>
        public const float HpFlashInterval = 0.06f;

        /// <summary>Gap between the HP bar and the element row below it.</summary>
        public const int ElementRowGap = 3;
        public const int ElementIconGap = 4;

        // ---- Phase (top-centre) ----
        public const int PhaseBarWidth = 160;
        public const int PhaseBarHeight = 5;
        public const int PhaseRowGap = 3;
        public const int PhaseTimeGap = 5;
        public static readonly Color PhaseBarColor = new(120, 200, 255);
        public const float WaitingBlinkInterval = 0.4f;

        // ---- Boss (below the phase area, only while Lethora is alive) ----
        public const int BossAreaTop = 40;
        public const int BossBarWidth = 220;
        public const int BossBarHeight = 9;
        public const int BossRowGap = 3;

        // ---- Power-up panel (bottom-left) ----
        public const int PowerUpRowHeight = 13;

        /// <summary>Columns of a power-up row, measured from the left of the row.</summary>
        public const int PowerUpNameColumn = 15;
        public const int PowerUpStackColumn = 79;
        public const int PowerUpTimeColumn = 101;
        public const int PowerUpBarColumn = 128;
        public const int PowerUpBarWidth = 30;
        public const int PowerUpBarHeight = 3;
        public static readonly Color PowerUpBarColor = new(235, 235, 245);

        /// <summary>A row blinks while its oldest stack has less than this many seconds left.</summary>
        public const float PowerUpWarningTime = 5f;
        public const float PowerUpBlinkInterval = 0.25f;

        /// <summary>Opacity of a blinking HUD row in its dim half.</summary>
        public const float DimmedAlpha = 0.35f;

        // ---- Announcements (centre) and pickup labels (left) ----
        public const int AnnouncementY = 116;
        public const int AnnouncementScale = 3;
        public const float AnnouncementDuration = 2.5f;
        public const float AnnouncementFadeIn = 0.3f;
        public const float AnnouncementFadeOut = 0.6f;

        /// <summary>Big announcements waiting to be shown; when full the oldest waiting one is dropped.</summary>
        public const int AnnouncementQueueCapacity = 4;
        public static readonly Color AnnouncementColor = new(255, 230, 140);

        public const int PickupLabelTop = 40;
        public const int PickupLabelRowHeight = 10;
        public const int PickupLabelCapacity = 3;
        public const float PickupLabelDuration = 2f;
        public const float PickupLabelFadeOut = 0.5f;

        // ---- Screens ----
        public const string GameTitle = "MAGE SURVIVORS";
        public const int TitleY = 80;
        public const float TitleBobAmplitude = 3f;
        public const float TitleBobSpeed = 2f;

        /// <summary>Seconds for the title color to pulse through the three element colors.</summary>
        public const float TitleColorCycle = 4.5f;
        public const float PromptBlinkInterval = 0.5f;
        public const int MenuPromptY = 170;
        public const int MenuControlsY = 220;
        public const int MenuLineHeight = 12;
        public static readonly Vector2 MenuScrollSpeed = new(14f, 7f);
        public static readonly Color MenuOverlay = new(10, 6, 20, 120);

        public const string StartPromptText = "PRESS ENTER TO START";
        public static readonly string[] ControlLines = { "WASD - MOVE", "MOUSE - AIM (AUTO FIRE)", "ESC - PAUSE" };

        public static readonly Color PauseOverlay = new(0, 0, 0, 170);
        public const int ScreenTitleY = 90;
        public const int ScreenOptionsY = 150;
        public const string PausedText = "PAUSED";
        public const string ResumeOptionText = "ESC - RESUME";
        public const string MenuOptionText = "Q - MAIN MENU";
        public const string RestartOptionText = "PRESS R TO RESTART";

        public static readonly Color GameOverOverlay = new(70, 8, 12, 215);
        public static readonly Color GameOverTitleColor = new(255, 80, 80);
        public const string GameOverText = "GAME OVER";

        public static readonly Color VictoryOverlay = new(45, 70, 20, 215);
        public static readonly Color VictoryTitleColor = new(255, 215, 80);
        public const string VictoryText = "LETHORA DEFEATED";

        public const int StatsY = 140;
        public const int StatsLineHeight = 12;
        public const int StatsOptionsGap = 14;

        /// <summary>Game Over and Victory ignore input for this long, so a held key does not skip them.</summary>
        public const float EndScreenInputDelay = 0.5f;

        // ---- Texts ----
        /// <summary>Indexed by PhaseId.</summary>
        public static readonly string[] PhaseNames = { "PHASE 1", "PHASE 2", "PHASE 3", "BOSS" };
        public static readonly string[] PhaseClearedTexts = { "PHASE 1 CLEARED", "PHASE 2 CLEARED", "PHASE 3 CLEARED", "BOSS CLEARED" };

        /// <summary>Indexed by Element.</summary>
        public static readonly string[] ElementNames = { "ARCANE", "FIRE", "LIGHTNING" };
        public static readonly string[] ElementPickupLabels = { "ELEMENT: ARCANE", "ELEMENT: FIRE", "ELEMENT: LIGHTNING" };

        /// <summary>Indexed by PowerUpType.</summary>
        public static readonly string[] PowerUpNames = { "FIRE RATE", "DAMAGE", "EXTRA SHOT", "CLONE", "REGEN" };
        public static readonly string[] PowerUpPickupLabels = { "+ FIRE RATE", "+ DAMAGE", "+ EXTRA SHOT", "+ CLONE", "+ REGEN" };

        public const string BossName = "LETHORA";
        public const string BossStartText = "LETHORA APPROACHES";
        public const string BossDefeatedText = "LETHORA DEFEATED";
        public const string DefeatAllText = "DEFEAT ALL ENEMIES";
        public const string EnemiesLeftText = "ENEMIES LEFT ";
        public const string NextWaveText = "NEXT WAVE IN ";
        public const string WaveText = "WAVE: ";
        public const string HpSeparatorText = " / ";
        public const string StackPrefixText = "x";

        public const string StatTimeText = "TIME SURVIVED  ";
        public const string StatPhaseText = "PHASE REACHED  ";
        public const string StatKillsText = "ENEMIES KILLED  ";
        public const string StatWavesText = "BOSS WAVES  ";
        public const string StatStackText = "HIGHEST STACK  x";

        // ---- World markers ----
        /// <summary>Cross drawn at the mouse world position (odd size keeps it centred).</summary>
        public const int CrosshairSize = 7;
        public const int CrosshairThickness = 1;
        public static readonly Color CrosshairColor = new(240, 240, 250);

        // ---- Debug overlay (Debug builds only) ----
        public const int DebugOverlayLineHeight = 10;
        public static readonly Color DebugOverlayColor = new(140, 255, 140);
    }
}
