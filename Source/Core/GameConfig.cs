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
    }

    /// <summary>Virtual resolution and window.</summary>
    public static class Display
    {
        public const int VirtualWidth = 640;
        public const int VirtualHeight = 360;

        /// <summary>Initial window size as a multiple of the virtual resolution.</summary>
        public const int InitialWindowScale = 2;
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

        /// <summary>Quits the game from the main menu.</summary>
        public const Keys Quit = Keys.Escape;

        /// <summary>Debug builds only: forces Game Over from Playing.</summary>
        public const Keys DebugForceGameOver = Keys.F11;

        /// <summary>Debug builds only: forces Victory from Playing.</summary>
        public const Keys DebugForceVictory = Keys.F12;

        /// <summary>Returns to the main menu from the pause screen.</summary>
        public const Keys ReturnToMenu = Keys.M;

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
        public const float InvulnerabilityDuration = 0.5f;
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
            new(MaxHp: 500, BaseDamage: 100f, AttacksPerSecond: 1f),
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
            // caps landed hits at 2/s, so it attacks 2/s and the third hit's damage is split over the two (60 each).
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
            MaxHp: 7000, Damage: 300f, AttacksPerSecond: 1f, MoveSpeed: 50f,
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
        /// Distance from the player to the first pair of clones. Clone 1 sits at aim + 90°, clone 2 at aim - 90°,
        /// clone 3 at aim + 90° at twice the distance, clone 4 at aim - 90° at twice the distance, and so on.
        /// </summary>
        public const float CloneOffsetDistance = 24f;

        /// <summary>Angle between the player's aim and a clone's slot side, in degrees.</summary>
        public const float CloneSideAngleDegrees = 90f;

        /// <summary>Clones fire at the player's aim rotated by this many degrees (opposite direction).</summary>
        public const float CloneFireAngleDegrees = 180f;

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

        /// <summary>Temporary power-up panel (bottom-left, screen space) until the real HUD exists.</summary>
        public const int PanelX = 8;
        public const int PanelBottomMargin = 8;
        public const int PanelRowHeight = 10;
        public const int PanelIconSize = 7;
        public const int PanelPipSize = 2;
        public const int PanelPipGap = 1;

        /// <summary>Gap between the icon and the pips, and between the pips and the timer bar.</summary>
        public const int PanelGap = 4;

        public const int PanelTimerBarWidth = 40;
        public const int PanelTimerBarHeight = 2;
        public static readonly Color PanelTimerBackColor = new(30, 30, 40);
        public static readonly Color PanelTimerFillColor = new(230, 230, 240);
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

        /// <summary>Timed power-up pickup: colored square with a white border.</summary>
        public const int PowerUpDrawSize = 8;
        public const int PowerUpBorder = 1;
        public static readonly Color PowerUpBorderColor = Color.White;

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

    /// <summary>Debug-build phase info (window title and progress bar). Unused in Release.</summary>
    public static class DebugPhaseInfo
    {
        /// <summary>Seconds between window title refreshes (at most 4 per second).</summary>
        public const float TitleRefreshInterval = 0.25f;

        public const int ProgressBarWidth = 160;
        public const int ProgressBarHeight = 2;

        /// <summary>Distance from the top of the virtual screen.</summary>
        public const int ProgressBarTop = 2;

        public static readonly Color ProgressBarBackColor = new(20, 20, 28);
        public static readonly Color ProgressBarRunningColor = new(120, 200, 255);
        public static readonly Color ProgressBarWaitingColor = new(255, 90, 60);
        public static readonly Color ProgressBarBossColor = new(200, 60, 220);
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

    /// <summary>Placeholder screens and HUD.</summary>
    public static class UI
    {
        public static readonly Color LetterboxColor = Color.Black;
        public static readonly Color MainMenuBackground = new(20, 14, 32);
        public static readonly Color PauseOverlay = new(0, 0, 0, 160);
        public static readonly Color GameOverBackground = new(60, 12, 16);
        public static readonly Color VictoryBackground = new(40, 70, 24);
        public static readonly Color VictoryTitleColor = new(255, 215, 80);
        public static readonly Color TextColor = new(230, 230, 240);

        public const string TitleText = "LETHORA";
        public const string StartHintText = "PRESS ENTER";
        public const string PausedText = "PAUSED";
        public const string GameOverText = "GAME OVER";
        public const string VictoryText = "VICTORY";
        public const string RestartHintText = "PRESS R";
        public const string PauseHintText = "ESC RESUME   M MENU";

        /// <summary>Size in virtual pixels of one cell of the block font.</summary>
        public const int TitleCellSize = 8;
        public const int HeadingCellSize = 5;
        public const int HintCellSize = 2;

        /// <summary>Vertical gap between a heading and its hint, in virtual pixels.</summary>
        public const int HintGap = 24;

        /// <summary>Cross drawn at the mouse world position (odd size keeps it centred).</summary>
        public const int CrosshairSize = 7;
        public const int CrosshairThickness = 1;
        public static readonly Color CrosshairColor = new(240, 240, 250);

        /// <summary>Temporary player HP bar (top-left, screen space) until the real HUD exists.</summary>
        public const int PlayerHpBarX = 8;
        public const int PlayerHpBarY = 8;
        public const int PlayerHpBarWidth = 120;
        public const int PlayerHpBarHeight = 8;
        public const int PlayerHpBarBorder = 1;
        public static readonly Color PlayerHpBarBorderColor = new(230, 230, 240);
        public static readonly Color PlayerHpBarBackColor = new(40, 16, 20);
        public static readonly Color PlayerHpBarFillColor = new(80, 220, 90);

        /// <summary>Square in the player's element color, right of the HP bar.</summary>
        public const int ElementIndicatorSize = 8;
        public const int ElementIndicatorGap = 4;

        /// <summary>Temporary boss HP bar (top centre, screen space, below the debug phase bar) while Lethora is alive.</summary>
        public const int BossHpBarWidth = 200;
        public const int BossHpBarHeight = 6;
        public const int BossHpBarY = 8;
        public const int BossHpBarBorder = 1;
        public static readonly Color BossHpBarBorderColor = new(230, 230, 240);
        public static readonly Color BossHpBarBackColor = new(30, 10, 40);
        public static readonly Color BossHpBarFillColor = new(170, 60, 230);
    }
}
