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
        public const Keys DebugForceGameOver = Keys.F1;

        /// <summary>Debug builds only: forces Victory from Playing.</summary>
        public const Keys DebugForceVictory = Keys.F2;

        /// <summary>Returns to the main menu from the pause screen.</summary>
        public const Keys ReturnToMenu = Keys.M;

        /// <summary>Debug builds only: set the player's element (until type-change pickups exist).</summary>
        public const Keys DebugSetArcane = Keys.D1;
        public const Keys DebugSetFire = Keys.D2;
        public const Keys DebugSetLightning = Keys.D3;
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
        public const float ProjectileSpeed = 220f;

        /// <summary>How far an enemy projectile travels before it disappears.</summary>
        public const float ProjectileRange = 320f;

        public const float ProjectileColliderRadius = 3f;

        /// <summary>How far a ranged enemy may drift from its keep-distance before it moves again.</summary>
        public const float KeepDistanceTolerance = 16f;

        // Indexed by EnemyType.
        private static readonly EnemyStats[] StatsByType =
        {
            // Orc: chases, melee only.
            new(MaxHp: 300, Damage: 40f, AttacksPerSecond: 3f, MoveSpeed: 90f,
                MeleeRange: 20f, RangedAttackRange: 0f, RangedAttackCooldown: 0f,
                KeepDistance: 0f, ColliderRadius: 7f),

            // Demon: chases, melee + long-range attack that is prioritized when off cooldown.
            new(MaxHp: 800, Damage: 100f, AttacksPerSecond: 1f, MoveSpeed: 110f,
                MeleeRange: 28f, RangedAttackRange: 180f, RangedAttackCooldown: 3f,
                KeepDistance: 0f, ColliderRadius: 9f),

            // Dragon: ranged only, keeps its distance.
            new(MaxHp: 2500, Damage: 200f, AttacksPerSecond: 1f, MoveSpeed: 60f,
                MeleeRange: 0f, RangedAttackRange: 260f, RangedAttackCooldown: 0f,
                KeepDistance: 200f, ColliderRadius: 12f),
        };

        /// <summary>Stats of the given enemy type.</summary>
        public static EnemyStats GetStats(EnemyType type) => StatsByType[(int)type];
    }

    /// <summary>The boss Lethora.</summary>
    public static class Boss
    {
        public const Element Element = Enums.Element.Arcane;

        public static readonly EnemyStats Stats = new(
            MaxHp: 7000, Damage: 300f, AttacksPerSecond: 1f, MoveSpeed: 50f,
            MeleeRange: 0f, RangedAttackRange: 300f, RangedAttackCooldown: 0f,
            KeepDistance: 240f, ColliderRadius: 16f);

        /// <summary>Delay between the death of the last summoned group and the next summon.</summary>
        public const float SummonDelay = 5f;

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

        // Indexed by PhaseId.
        private static readonly float[] IntensityByPhase = { 0.4f, 0.6f, 0.8f, 1.0f };

        /// <summary>Enemy intensity of the phase, used to size spawn groups.</summary>
        public static float GetIntensity(PhaseId phase) => IntensityByPhase[(int)phase];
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

        /// <summary>Distance between the player and each clone.</summary>
        public const float CloneOffsetDistance = 18f;

        /// <summary>
        /// Clone slots, in degrees relative to the player's aim direction. The first clone uses the first slot,
        /// and so on. Each clone fires opposite to the player's aim relative to its own slot.
        /// </summary>
        private static readonly float[] CloneSlotAnglesDegrees = { 180f, 90f, 270f };

        public static int CloneSlotCount => CloneSlotAnglesDegrees.Length;

        /// <summary>Angle in degrees of the given clone slot.</summary>
        public static float GetCloneSlotAngleDegrees(int slot) => CloneSlotAnglesDegrees[slot];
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

        // Indexed by PhaseId.
        private static readonly PhaseSpawnTable[] TableByPhase =
        {
            new(OrcChance: 0.85f, DemonChance: 0.15f, DragonChance: 0.00f, DropChance: 0.20f),
            new(OrcChance: 0.50f, DemonChance: 0.40f, DragonChance: 0.10f, DropChance: 0.30f),
            new(OrcChance: 0.20f, DemonChance: 0.50f, DragonChance: 0.30f, DropChance: 0.40f),
            new(OrcChance: 0.20f, DemonChance: 0.50f, DragonChance: 0.30f, DropChance: 0.40f),
        };

        /// <summary>Spawn probabilities and drop chance of the phase.</summary>
        public static PhaseSpawnTable GetTable(PhaseId phase) => TableByPhase[(int)phase];

        /// <summary>round(BaseGroupSize * intensity): 5 / 7 / 10 / 12.</summary>
        public static int GetGroupSize(PhaseId phase) =>
            (int)MathF.Round(BaseGroupSize * Phases.GetIntensity(phase), MidpointRounding.AwayFromZero);
    }

    /// <summary>Items dropped by enemies.</summary>
    public static class Pickups
    {
        public const float Lifetime = 15f;
        public const float MagnetRadius = 48f;
        public const float MagnetSpeed = 200f;
        public const float ColliderRadius = 5f;

        /// <summary>Share of successful drops that are timed power-ups (14% per type, 5 types).</summary>
        public const float TimedPowerUpShare = 0.70f;

        /// <summary>Share of successful drops that are element changes (10% per element, 3 elements).</summary>
        public const float ElementChangeShare = 0.30f;

        public const float ChancePerPowerUpType = 0.14f;
        public const float ChancePerElement = 0.10f;
    }

    /// <summary>Broad-phase spatial hash grid, rebuilt every frame.</summary>
    public static class Collision
    {
        /// <summary>Cell side in world pixels (larger than the biggest collider diameter).</summary>
        public const float GridCellSize = 64f;

        /// <summary>Hash table size; must be a power of two.</summary>
        public const int GridBucketCount = 1024;

        /// <summary>Colliders per frame: enemy cap plus room for the boss and debug targets.</summary>
        public const int MaxColliders = 256;

        /// <summary>(collider, cell) pairs per frame. A collider smaller than a cell touches at most 4 cells.</summary>
        public const int MaxGridEntries = MaxColliders * 4;

        /// <summary>Candidates returned by one broad-phase query.</summary>
        public const int MaxCandidatesPerQuery = 128;
    }

    /// <summary>Projectile pooling and drawing.</summary>
    public static class Projectiles
    {
        public const int PoolCapacity = 256;

        /// <summary>Side of the placeholder square drawn for a projectile.</summary>
        public const int DrawSize = 4;
    }

    /// <summary>Debug-build test targets (dummies). Unused in Release.</summary>
    public static class DebugTargets
    {
        public const float Hp = 2000f;
        public const float RespawnDelay = 1f;
        public const float FlashDuration = 0.1f;
        public const float ColliderRadius = 6f;
        public const int DrawSize = 12;

        /// <summary>Distance from the start of the three element dummies (Arcane up, Fire left, Lightning down).</summary>
        public const float ElementRingDistance = 90f;

        /// <summary>Row of dummies to the right of the start, to test pierce.</summary>
        public const int PierceRowCount = 12;
        public const float PierceRowStartDistance = 60f;
        public const float PierceRowSpacing = 14f;
        public const Element PierceRowElement = Element.Arcane;

        public const int HpBarWidth = 14;
        public const int HpBarHeight = 2;

        /// <summary>Gap between the top of the dummy and its HP bar.</summary>
        public const int HpBarGap = 2;

        public static readonly Color HpBarBackColor = new(20, 20, 20);
        public static readonly Color HpBarFillColor = new(80, 220, 90);
        public static readonly Color FlashColor = Color.White;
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
        public static readonly Color VictoryBackground = new(16, 50, 28);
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
    }
}
