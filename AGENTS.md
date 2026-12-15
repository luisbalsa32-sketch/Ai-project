AGENTS.md

Instructions for AI coding agents working on this repository. Read this file fully before every task. It is the single source of truth for the game design and the coding rules.

1. Project overview

2D pixel-art vampire survivors-style vertical slice. The player is a mage who auto-fires toward the mouse cursor, survives 3 timed phases and then defeats the boss Lethora.

Engine: MonoGame 3.8.x, C#, .NET 8
Platform project: AIGame.WindowsDX12 (Visual Studio). Keep platform-specific code out of game logic.
Input: keyboard + mouse. WASD moves, mouse aims (aim is relative to the world, not the screen).
Art: placeholders only for now. Generate colored 1x1 / simple-shape textures in code. Do NOT touch the Content project unless asked.
Placeholder colors: Arcane = purple, Fire = orange, Lightning = yellow.
2. Coding rules (mandatory)
Time and performance
Every movement, timer, cooldown, regeneration and animation uses deltaTime ((float)gameTime.ElapsedGameTime.TotalSeconds). Never assume a fixed frame rate.
Clamp deltaTime (max 0.1 s) so a pause/lag spike does not teleport entities.
Use object pooling for projectiles, enemies, pickups and floating effects. No new of gameplay objects inside Update.
Avoid per-frame allocations (no LINQ, no foreach over non-struct enumerators, no string concatenation in Update/Draw, no new lists each frame). Reuse buffers.
Cap simultaneous enemies at GameConfig.MaxEnemies (150).
Collisions
Use circle (or AABB) colliders defined in GameConfig, never hardcoded in logic.
Use a spatial hash grid for broad-phase. Do not do O(n²) checks between all entities.
Projectiles use a swept check (previous position -> current position) so they never tunnel through enemies.
A piercing projectile hits each enemy only once (track hit ids per projectile, pooled and cleared on reuse).
Resolve collisions in a dedicated CollisionSystem, not inside entity classes.
Architecture
Separate Update from Draw. Draw never changes game state.
Split into systems/managers: InputManager, Camera2D, CollisionSystem, ProjectileSystem, EnemySystem, SpawnDirector, PhaseManager, PowerUpSystem, PickupSystem, BossController, HudRenderer, ScreenManager/game state machine.
Game states: MainMenu, Playing, Paused, GameOver, Victory. Use an explicit state machine.
Prefer composition and small interfaces over deep inheritance. Enemy behaviors (chase melee, ranged keep-distance, melee+ranged) are strategy/behavior classes, not copy-pasted code.
Use enums for Element, EnemyType, PowerUpType, GameState. No magic strings or magic numbers.
Use events/callbacks (e.g. OnEnemyDied, OnPhaseChanged) to decouple systems (drops, UI, spawner).
Inject a Random instance (seedable) so the RNG can be tested.
Configuration
All tunable numbers live in GameConfig.cs (or data classes referenced by it). Zero hardcoded gameplay values in logic code.
Group config by topic: Player, Enemies, Boss, Phases, Elements, PowerUps, Spawning, Pickups, Camera, UI.
Rendering
Virtual resolution 640x360 drawn to a RenderTarget2D, then scaled to the window with integer/pixel-perfect scaling and SamplerState.PointClamp. Letterbox if the aspect ratio differs.
Mouse position: window -> virtual resolution -> world, using the inverse of the camera matrix. Aiming must stay correct when the camera moves and when the window is resized.
Camera follows the player smoothly. The map is infinite (no bounds). Draw a simple tiled/grid placeholder background based on camera position.
Cull: don't draw entities outside the camera view.
Code quality
Clear names, small methods, one responsibility per class. File name = class name.
Nullable reference types enabled. No empty catch. No commented-out dead code.
Short XML doc comments on public APIs only.
After each task: the project must build with zero errors and run. Do not leave half-finished features.
Do not refactor or rename unrelated code. Do not add NuGet packages without asking.
If something in the spec is ambiguous or conflicts, ask instead of guessing, and list the assumption you made.
3. Elements

Elements: Arcane, Fire, Lightning. Applies to player attacks vs enemy element (including Lethora, who is Arcane).

Attacker -> Target	Multiplier
Lightning -> Fire	x1.5
Fire -> Arcane	x1.5
Arcane -> Lightning	x1.5
Lightning -> Arcane	x0.5
Arcane -> Fire	x0.5
Fire -> Lightning	x0.5
Same element	x1.0

Enemy and boss attacks have no elemental modifier against the player (flat damage).

4. Player
Starts as Arcane. The element only changes through type-change pickups. It never resets (not on phase change, not on timer).
Move speed: 140 px/s (virtual resolution pixels).
Fires automatically toward the mouse at the attack rate. 0.3 s of invulnerability after taking damage (was 0.5 s; changed after the balance review, see BALANCE.md).
Projectile: speed 400 px/s, range 400 px, pierces up to 10 enemies, hits each enemy once.
Phase	Max HP	Base damage	Attack rate (Phase 1 damage was 100; changed after the balance review)
1	500	150	1/s
2	700	400	1/s
3 (and boss fight)	1500	700	1/s

On phase change: HP is fully restored to the new max, and the 5 timed power-ups are reset (removed). Element is kept.

5. Enemies

Each enemy type exists in 3 elemental variants (Arcane / Fire / Lightning), e.g. "Fire Orc". Variants only change element and color; stats are identical. Element is rolled 33% each at spawn. Enemy projectile speed: 220 px/s.

Type	HP	Damage	Attack rate	Move speed	Behavior
Orc	300	60	2/s	90	Chases the player and attacks in melee (range 20). Originally 40 dmg at 3/s; changed because the player's 0.5 s invulnerability caps landed hits at 2/s, so the third hit's damage is split over the two. With the current 0.3 s invulnerability every Orc attack lands (still 2 hits/s)
Demon	800	100	1/s	110	Chases. Melee range 28 (no cooldown) + long-range attack (range 180, 3 s cooldown). The long-range attack is always prioritized when off cooldown
Dragon	2500	200	1/s	60	Ranged only. Keeps ~200 px from the player and shoots
Lethora (boss, Arcane)	30000 (was 7000; changed after the balance review)	300	1/s	50	Ranged only. Keeps ~240 px from the player and shoots
6. Phases, spawning and enemy intensity
Phases: Phase 1, Phase 2, Phase 3 (120 s each, same map) then the Boss phase.
Spawn probabilities per phase (enemy type chosen per enemy, individually):
Phase	Orc	Demon	Dragon	Drop chance
1	85%	15%	0%	20%
2	50%	40%	10%	30%
3	20%	50%	30%	40%
Boss	20%	50%	30%	40%
Enemy intensity (GameConfig): Phase 1 = 0.4, Phase 2 = 0.6, Phase 3 = 0.8, Boss = 1.0.
Group size = round(BaseGroupSize * intensity) with BaseGroupSize = 12 -> 5 / 7 / 10 / 12 enemies.
Groups spawn in a cluster just outside the camera view, around the player.
Normal phases: a new group spawns every 8 s, but only if fewer than 3 active groups exist. A group stops counting as active when less than 10% of its original members are alive. Global cap: 150 enemies.
Phase flow: when a phase's 120 s end, spawning stops. The next phase starts only when all enemies are dead, and its 120 s timer starts at that moment.
7. Boss phase (Lethora)
Normal spawning is disabled. Only Lethora summons enemies.
Lethora enters just outside the view; every group she summons (including the first one, intensity 100% -> 12 enemies) appears in a ring around her current position (SummonRingMinRadius to SummonRingMaxRadius), with a summon effect, a short emerge fade-in and a grace window (SummonGraceTime) during which the summoned enemies neither move nor attack. Normal phases still spawn groups outside the camera view.
She has one active group at a time. When the current group is completely dead, a 5 s timer starts, then the next group spawns. Repeat until she or the player dies.
Lethora drops 1 power-up with 100% chance on death (same split as other drops, see section 8). Summoned enemies drop normally (40%).
Victory: Lethora is dead and all enemies on the field are dead. When she dies, summoning stops. Player death before that = Game Over.
Show the boss HP bar while she is alive.
8. Drops and power-ups
On enemy death, roll the phase drop chance. If it succeeds: 70% timed power-up (14% each of 5 types) and 30% type-change (10% each element).
Drops stay on the ground 15 s, are collected on touch, with a small magnet/attraction radius. Both values in GameConfig.

Timed power-ups (60 s each). Stacks of the same or different types are allowed. Each stack has its own independent 60 s timer.

Power-up	Effect per stack
Fire rate	+25% attack rate (additive)
Damage	+25% damage (additive)
Extra projectile	+1 projectile, fan spread with 10° between shots
Clone	A clone of the mage stands beside the player and fires at the same moment as the player, with the same element, damage bonus (times the clone damage multiplier) and extra-projectile fan, centred on its OWN direction. Each clone has a fixed slot; angles are relative to the player's current aim, seen from the character: 0 = front, 90 = left, 180 = behind, 270 = right (screen Y points down: for aim (1, 0), left is screen-up). Clone 1 = 180 (behind), clone 2 = 90 (left), clone 3 = 270 (right), clone 4 = 135, clone 5 = 225, clone 6 = 45, clone 7 = 315. Clone 8 and beyond take the midpoint of the largest remaining gap between the occupied directions (the aim, 0, is always occupied); ties go to the gap closest to behind (180), then to the left side (smaller angle): 8 = 157.5, 9 = 202.5, 10 = 112.5, 11 = 247.5, 12 = 67.5, 13 = 292.5, 14 = 22.5, 15 = 337.5, and so on. Clone k always keeps slot k; the highest-numbered clones disappear first. The fire direction is the exact slot direction from the current aim (never the clone's smoothed position). Each clone stands at the clone offset distance from the player in its slot direction (the formation rotates with the aim), CloneRingSize (8) clones per ring, each extra ring CloneRingDistanceStep (10 px) further out, and faces along its own fire direction (configurable)
Regeneration	+10 HP/s, never above max HP

Type-change power-ups (Arcane / Fire / Lightning): set the player's element immediately. No duration. The element stays until another type-change pickup is collected.

9. HUD and screens
HUD: HP bar, phase name + phase timer, active timed power-ups with remaining time (and stack counts), boss HP bar, current element indicator.
Screens: Main Menu (Enter to start), Pause (Esc), Game Over and Victory (R to restart). Restart must fully reset all systems and pools.
10. Workflow for the agent
Read this file, then inspect the existing code before changing anything.
Implement only the requested step. Keep it testable and playable.
Put new constants in GameConfig. Reuse existing systems.
Build, fix all warnings you introduced, and run.
End each task with a short summary: files created/changed, how to test it manually, and any assumptions or open questions.
11. Current status

All of sections 1-9 are implemented and playable from the main menu to Victory / Game Over. The design values above include the three approved balance changes from BALANCE.md (Lethora HP 30000, Phase 1 damage 150, invulnerability 0.3 s).

Note: the projects target net10.0-windows (MonoGame 3.8.6, WindowsDX12), not .NET 8 as section 1 says.

Implemented systems:
Core: GameConfig, enums, GameStateMachine (MainMenu, Playing, Paused, GameOver, Victory), RunOutcome, ElementRules, ObjectPool, CollisionMath, DebugLog.
Rendering: VirtualResolutionRenderer (640x360, integer scaling, letterbox), Camera2D, ScreenShake, world/entity/particle renderers.
Sprites: SpriteLibrary loads the art in Platforms/WindowsDX12/Assets/Sprites at startup (no Content Pipeline), decoded on the CPU by the platform IImageDecoder (GdiImageDecoder), located by SpriteAssetLocator under AppContext.BaseDirectory and reported in one SpriteLoadReport summary line (missing names also show as MISSING SPRITE in Debug builds); Rendering/ImageProcessing removes the magenta background, crops and area-downscales it (GameConfig.Sprites). CharacterRenderer draws the player, clones, enemies and Lethora Y-sorted with shadows, flips and the white hit-flash silhouette; GroundRenderer tiles 4 ground variants by a hashed tile coordinate. Sprites are visual only: colliders are unchanged. A missing file falls back to the placeholder.
Animation: Rendering/Animation generates Idle / Move / Attack (and the mage's Cast) frames and the death dissolve from each static sprite at load (whole-pixel squash, stretch, lean and offsets on one shared canvas). A SpriteAnimator struct inside Player and Enemy is driven by CharacterAnimationSystem (distance-driven Move, attacks observed through EnemyAttackContext.OnAttackPerformed); clones copy the player's. DeathEffectSystem plays pooled dissolves (cap in GameConfig.Animation). Lethora has a pulsing aura. RunEndSequence freezes the game for VictoryScreenDelay (1.0 s, 0 = off) before the Victory screen. All values in GameConfig.Animation; visual only.
Player: movement, aiming, auto-fire, phase stats, invulnerability, clones.
Enemies: EnemySystem with pooled enemies, behaviors (chase melee, melee + ranged, ranged keep-distance), enemy projectiles.
Collision: SpatialHashGrid broad-phase, swept projectile hits with pierce tracking, enemy separation, pickup touch, all in CollisionSystem.
Flow: PhaseManager, SpawnDirector, GroupSpawner, EnemyGroupTracker, BossController (Lethora, summoning, guaranteed drop).
Rewards: DropSystem, PickupSystem (magnet, lifetime), PowerUpSystem (independent 60 s stacks, type change).
UI: code-generated BitmapFont, HudRenderer, AnnouncementQueue, power-up icons, RunStats, all screens.
Effects: screen shake, pooled particles, enemy hit pop (toggles in GameConfig.Effects). Alt+Enter borderless fullscreen, minimum window size 640x360.

Folder structure:
Source/AI - enemy behaviors.
Source/Core - config, enums, state machine and states (Core/States), pure rules and helpers.
Source/Entities - Player, Enemy, Projectile, EnemyProjectile, Pickup.
Source/Input - InputManager.
Source/Rendering - camera, virtual resolution, renderers, screen shake.
Source/Systems - gameplay systems; Systems/DevTools holds the Debug-only tools.
Source/UI - font, HUD, announcements, icons; UI/DevTools holds the Debug-only overlay.
Platforms/WindowsDX12 - entry point and platform-specific window setup.
Tests/AIGame.Tests - xUnit tests.

Tests: dotnet test Tests/AIGame.Tests (add -c Release for the Release build). They cover the rules of sections 3-8, frame-rate independence, the large-sample roll distributions, the run outcome and a zero-allocation check of the gameplay update at full load.

Debug keys (Debug builds only; a Release build contains none of them):
F1-F5 add a Fire Rate / Damage / Extra Projectile / Clone / Regeneration stack. F6-F8 drop an Arcane / Fire / Lightning type-change pickup at the mouse. F9 drops a guaranteed pickup at the mouse. F10 toggles a 100% drop chance.
Z / X / C spawn an Orc / Demon / Dragon at the mouse. V spawns a ring of Orcs. B toggles god mode. K kills all enemies (not Lethora).
G toggles sprites / placeholders. O draws the collider circles of the player and the enemies, plus a line along each clone's fire direction (element color) with its clone number, and Lethora's minimum and maximum summon rings with a marker on each summoned member's spawn position for a few seconds. F4 adds a Clone stack.
T toggles the character animations (off = frame 0). Y cycles slow motion (1x, 0.5x, 0.25x, 0.1x; gameplay deltaTime only). U shows each enemy's animator state and frame index.
I advances to the next phase now (clears the field, then the normal phase change; not in the boss phase).
Free letters for future debug keys: E, F. Game keys (never reuse): W, A, S, D, R, Q, Esc, Enter (Alt+Enter = fullscreen).
N ends the current phase timer. M jumps to the boss phase. J damages Lethora. H sets Lethora to low HP.
PageDown forces Game Over, PageUp forces Victory. F11 hides the HUD. F12 shows the debug overlay (frame time, FPS, GC counts, KB allocated per second, counts).
L toggles the verbose log (every hit and death). P toggles the stress test (enemy cap, 5 clones, extra projectiles, fire-rate and damage stacks, god mode).
The window title shows phase and spawn info in Debug builds.

Known limitations:
Characters and ground use sprite art, animated procedurally from one image per character (no real spritesheets yet); projectiles, pickups, effects and text are code-generated placeholders; there is no sound.
The sprites are 2-3x larger than their colliders (colliders were kept on purpose; see the sprite step's suggested radii).
Only the WindowsDX12 platform project is set up and tested.
Extra projectiles and clones add no damage against Dragons and Lethora at their keep distance (see BALANCE.md).
The approved balance values (BALANCE.md section 6) are computed, not yet play-tested.