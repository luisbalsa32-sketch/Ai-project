# AGENTS.md

Instructions for AI coding agents working on this repository. Read this file fully before every task. It is the
single source of truth for the game design and the coding rules. It has three parts: the game (sections 1 and 4 to
10), the files (section 2) and the rules for the agent (section 3).

## 1. The game

**Mage Survivors** is a 2D pixel-art survivors-style vertical slice. The player is a mage who auto-fires toward the
mouse cursor, survives 3 timed phases and then defeats the boss Lethora.

- **Engine:** MonoGame 3.8.6, C#, .NET 10 (`net10.0-windows`), WindowsDX12.
- **Platform project:** `AIGame.WindowsDX12` (Visual Studio solution `AIGame.sln`). Keep platform-specific code out of
  game logic.
- **Input:** keyboard + mouse. WASD moves, the mouse aims (aim is relative to the world, not the screen).
- **Slice scope:** one survive loop from the main menu through Phase 1, 2, 3 and the boss fight to a Victory or Game
  Over screen, with R to restart.
- **Art:** the player, the enemies, Lethora and the ground use AI-made sprites in
  `Platforms/WindowsDX12/Assets/Sprites`. Everything else is a placeholder generated in code (see section 11). Do
  NOT touch the Content project unless asked.
- **Placeholder colors:** Arcane = purple, Fire = orange, Lightning = yellow.

The game rules are in sections 4 to 10.

## 2. The files

| Path | Contents |
|---|---|
| `AIGame.sln` | The solution: game, content builder and tests. |
| `Source/AI/` | Enemy behaviors: `IEnemyBehavior`, `MeleeChaseBehavior` (Orc), `MeleeRangedBehavior` (Demon), `RangedKeepDistanceBehavior` (Dragon, Lethora), shared helpers and the attack context interface. |
| `Source/Core/` | `GameConfig.cs` (every tunable value), enums (`Core/Enums`), the state machine and its states (`Core/States`), pure rules (`ElementRules`, `CloneSlots`, `SummonPlacement`, `RunOutcome`), `ObjectPool`, `CollisionMath`, `DebugLog`. |
| `Source/Entities/` | `Player`, `Clone`, `Enemy`, `Projectile`, `EnemyProjectile`, `Pickup`, `PlayerModifiers`. |
| `Source/Input/` | `InputManager`. |
| `Source/Systems/` | Gameplay systems: collision, projectiles, enemies, spawning, phases, boss, drops, pickups, power-ups, clones, particles, death and summon effects, animation. `Systems/DevTools` holds the Debug-only tools. |
| `Source/Rendering/` | Camera, virtual resolution, all renderers, screen shake, sprite loading (`SpriteLibrary`), image processing and the procedural animation (`Rendering/Animation`). |
| `Source/UI/` | Code-generated bitmap font, HUD, announcements, power-up icons. `UI/DevTools` holds the Debug-only overlay. |
| `Platforms/WindowsDX12/` | Entry point (`Program.cs`), window setup, the GDI image decoder and `Assets/Sprites`. |
| `Tests/AIGame.Tests/` | xUnit tests. `EnemyBehaviorTests.cs` tests the enemy AI. |
| `Content/`, `Resources/` | MonoGame content builder and app icons (not used by the sprite art). |
| `README.md` | Run steps, starting point, agent type, the test that can fail, placeholders. |
| `BALANCE.md` | Computed balance review and the approved value changes. |

## 3. Rules for the agent

### Time and performance

- Every movement, timer, cooldown, regeneration and animation uses deltaTime
  (`(float)gameTime.ElapsedGameTime.TotalSeconds`). Never assume a fixed frame rate.
- Clamp deltaTime (max 0.1 s) so a pause or lag spike does not teleport entities.
- Use object pooling for projectiles, enemies, pickups and floating effects. No `new` of gameplay objects inside
  Update.
- Avoid per-frame allocations: no LINQ, no foreach over non-struct enumerators, no string concatenation in Update or
  Draw, no new lists each frame. Reuse buffers.
- Cap simultaneous enemies at `GameConfig.MaxEnemies` (150).

### Collisions

- Use circle (or AABB) colliders defined in GameConfig, never hardcoded in logic.
- Use a spatial hash grid for the broad phase. No O(n²) checks between all entities.
- Projectiles use a swept check (previous position to current position) so they never tunnel through enemies.
- A piercing projectile hits each enemy only once (track hit ids per projectile, pooled and cleared on reuse).
- Resolve collisions in a dedicated `CollisionSystem`, not inside entity classes.

### Architecture

- Separate Update from Draw. Draw never changes game state.
- Split into systems/managers: InputManager, Camera2D, CollisionSystem, ProjectileSystem, EnemySystem, SpawnDirector,
  PhaseManager, PowerUpSystem, PickupSystem, BossController, HudRenderer, ScreenManager/game state machine.
- Game states: MainMenu, Playing, Paused, GameOver, Victory. Use an explicit state machine.
- Prefer composition and small interfaces over deep inheritance. Enemy behaviors (chase melee, ranged keep-distance,
  melee + ranged) are strategy/behavior classes, not copy-pasted code.
- Use enums for Element, EnemyType, PowerUpType, GameState. No magic strings or magic numbers.
- Use events/callbacks (e.g. `OnEnemyDied`, `OnPhaseChanged`) to decouple systems (drops, UI, spawner).
- Inject a seedable `Random` instance so the RNG can be tested.

### Configuration

- All tunable numbers live in `GameConfig.cs` (or data classes referenced by it). Zero hardcoded gameplay values in
  logic code.
- Group config by topic: Player, Enemies, Boss, Phases, Elements, PowerUps, Spawning, Pickups, Camera, UI.

### Rendering

- Virtual resolution 640x360 drawn to a RenderTarget2D, then scaled to the window with integer, pixel-perfect scaling
  and `SamplerState.PointClamp`. Letterbox if the aspect ratio differs.
- Mouse position: window to virtual resolution to world, using the inverse of the camera matrix. Aiming must stay
  correct when the camera moves and when the window is resized.
- The camera follows the player smoothly. The map is infinite (no bounds). The ground is tiled based on the camera
  position.
- Cull: don't draw entities outside the camera view.
- Sprites are visual only. Never change a collider to match a sprite unless asked.

### Code quality

- Clear names, small methods, one responsibility per class. File name = class name.
- Nullable reference types enabled. No empty catch. No commented-out dead code.
- Short XML doc comments on public APIs only.
- After each task the project must build with zero errors and run. Do not leave half-finished features.
- Do not refactor or rename unrelated code. Do not add NuGet packages without asking.
- If something in the spec is ambiguous or conflicts, ask instead of guessing, and list the assumption you made.

### Tests

- Every rule in sections 4 to 10 must have at least one automated test in `Tests/AIGame.Tests`.
- A test must be able to fail: it drives the real class (not a copy of its arithmetic) and reads the value from
  GameConfig. Check it by breaking one number and seeing the test go red.
- Run `dotnet test Tests/AIGame.Tests` (and `-c Release`) before every commit.

### Workflow

1. Read this file, then inspect the existing code before changing anything.
2. Implement only the requested step. Keep it testable and playable.
3. Put new constants in GameConfig. Reuse existing systems.
4. Build, fix all warnings you introduced, run the tests and run the game.
5. End each task with a short summary: files created or changed, how to test it manually, and any assumptions or
   open questions.

### Commits and the prompt log

This is a class project: every prompt sent to the agent must be in the git history.

- The user makes the commits. Do not commit or push unless the user asks for it in that task.
- One commit per coding prompt, in the order the prompts were sent, on `main`.
- Summary line: what was added or fixed.
- Body, in English: the user's prompt copied in full (not summarized), then the agent's answer or plan, then any
  follow-up prompt and the final answer, in order.
- Never commit build output, exported chat logs, PDFs or other generated files.

### Placeholders and art

- Every placeholder is listed in `README.md` (section "Placeholders") and in section 11 here. When you add,
  replace or remove a placeholder, update both lists in the same commit. Never hide a placeholder.
- Generated placeholder art is made in code (simple shapes and colors in the element colors). Do not add image files
  unless asked.

## 4. Elements

Elements: Arcane, Fire, Lightning. They apply to player attacks against the enemy element (including Lethora, who is
Arcane).

| Attacker -> Target | Multiplier |
|---|---|
| Lightning -> Fire | x1.5 |
| Fire -> Arcane | x1.5 |
| Arcane -> Lightning | x1.5 |
| Lightning -> Arcane | x0.5 |
| Arcane -> Fire | x0.5 |
| Fire -> Lightning | x0.5 |
| Same element | x1.0 |

Enemy and boss attacks have no elemental modifier against the player (flat damage).

## 5. Player

- Starts as Arcane. The element only changes through type-change pickups. It never resets (not on phase change, not
  on timer).
- Move speed: 140 px/s (virtual resolution pixels).
- Fires automatically toward the mouse at the attack rate.
- 0.3 s of invulnerability after taking damage (was 0.5 s; changed after the balance review, see BALANCE.md).
- Projectile: speed 400 px/s, range 400 px, pierces up to 10 enemies, hits each enemy once.

| Phase | Max HP | Base damage | Attack rate |
|---|---|---|---|
| 1 | 500 | 150 | 1/s |
| 2 | 700 | 400 | 1/s |
| 3 (and boss fight) | 1500 | 700 | 1/s |

Phase 1 damage was 100; it was changed after the balance review.

On phase change: HP is fully restored to the new max, and the 5 timed power-ups are reset (removed). The element is
kept.

## 6. Enemies

Each enemy type exists in 3 elemental variants (Arcane / Fire / Lightning), e.g. "Fire Orc". Variants only change
element and color; stats are identical. The element is rolled 33% each at spawn. Enemy projectile speed: 220 px/s.

| Type | HP | Damage | Attack rate | Move speed | Behavior |
|---|---|---|---|---|---|
| Orc | 300 | 60 | 2/s | 90 | Chases the player and attacks in melee (range 20). |
| Demon | 800 | 100 | 1/s | 110 | Chases. Melee range 28 (no cooldown) + long-range attack (range 180, 3 s cooldown). The long-range attack is always prioritized when off cooldown. |
| Dragon | 2500 | 200 | 1/s | 60 | Ranged only. Keeps ~200 px from the player and shoots. |
| Lethora (boss, Arcane) | 30000 | 300 | 1/s | 50 | Ranged only. Keeps ~240 px from the player and shoots. |

- Orc: originally 40 damage at 3/s. Changed because the player's 0.5 s invulnerability capped landed hits at 2/s, so
  the third hit's damage is split over the two. With the current 0.3 s invulnerability every Orc attack lands (still
  2 hits/s).
- Lethora: HP was 7000; changed to 30000 after the balance review.
- Agent type of the enemy behaviors: model-based reflex (fixed condition-action rules on the player's position, plus
  internal state: attack timer, ranged cooldown, repositioning flag).

## 7. Phases, spawning and enemy intensity

Phases: Phase 1, Phase 2, Phase 3 (120 s each, same map), then the Boss phase.

Spawn probabilities per phase (the enemy type is chosen per enemy, individually):

| Phase | Orc | Demon | Dragon | Drop chance |
|---|---|---|---|---|
| 1 | 85% | 15% | 0% | 20% |
| 2 | 50% | 40% | 10% | 30% |
| 3 | 20% | 50% | 30% | 40% |
| Boss | 20% | 50% | 30% | 40% |

- Enemy intensity (GameConfig): Phase 1 = 0.4, Phase 2 = 0.6, Phase 3 = 0.8, Boss = 1.0.
- Group size = round(BaseGroupSize * intensity) with BaseGroupSize = 12, so 5 / 7 / 10 / 12 enemies.
- Groups spawn in a cluster just outside the camera view, around the player.
- Normal phases: a new group spawns every 8 s, but only if fewer than 3 active groups exist. A group stops counting
  as active when less than 10% of its original members are alive. Global cap: 150 enemies.
- Phase flow: when a phase's 120 s end, spawning stops. The next phase starts only when all enemies are dead, and its
  120 s timer starts at that moment.

## 8. Boss phase (Lethora)

- Normal spawning is disabled. Only Lethora summons enemies.
- Lethora enters just outside the view. Every group she summons (including the first one, intensity 100%, so 12
  enemies) appears in a ring around her current position (`SummonRingMinRadius` to `SummonRingMaxRadius`), with a
  summon effect, a short emerge fade-in and a grace window (`SummonGraceTime`) during which the summoned enemies
  neither move nor attack. Normal phases still spawn groups outside the camera view.
- She has one active group at a time. When the current group is completely dead, a 5 s timer starts, then the next
  group spawns. Repeat until she or the player dies.
- Lethora drops 1 power-up with 100% chance on death (same split as other drops, see section 9). Summoned enemies
  drop normally (40%).
- Victory: Lethora is dead and all enemies on the field are dead. When she dies, summoning stops. Player death
  before that = Game Over.
- Show the boss HP bar while she is alive.

## 9. Drops and power-ups

- On enemy death, roll the phase drop chance. If it succeeds: 70% timed power-up (14% each of 5 types) and 30%
  type-change (10% each element).
- Drops stay on the ground 15 s, are collected on touch, and have a small magnet/attraction radius. Both values are in
  GameConfig.

Timed power-ups last 60 s each. Stacks of the same or different types are allowed. Each stack has its own
independent 60 s timer.

| Power-up | Effect per stack |
|---|---|
| Fire rate | +25% attack rate (additive) |
| Damage | +25% damage (additive) |
| Extra projectile | +1 projectile, fan spread with 10° between shots |
| Clone | A clone of the mage beside the player (see below) |
| Regeneration | +10 HP/s, never above max HP |

**Clone.** A clone of the mage stands beside the player and fires at the same moment as the player, with the same
element, damage bonus (times the clone damage multiplier) and extra-projectile fan, centred on its OWN direction.

- Each clone has a fixed slot. Angles are relative to the player's current aim, seen from the character: 0 = front,
  90 = left, 180 = behind, 270 = right (screen Y points down: for aim (1, 0), left is screen-up).
- Clone 1 = 180 (behind), clone 2 = 90 (left), clone 3 = 270 (right), clone 4 = 135, clone 5 = 225, clone 6 = 45,
  clone 7 = 315.
- Clone 8 and beyond take the midpoint of the largest remaining gap between the occupied directions (the aim, 0, is
  always occupied). Ties go to the gap closest to behind (180), then to the left side (smaller angle): 8 = 157.5,
  9 = 202.5, 10 = 112.5, 11 = 247.5, 12 = 67.5, 13 = 292.5, 14 = 22.5, 15 = 337.5, and so on.
- Clone k always keeps slot k; the highest-numbered clones disappear first.
- The fire direction is the exact slot direction from the current aim (never the clone's smoothed position).
- Each clone stands at the clone offset distance from the player in its slot direction (the formation rotates with
  the aim), `CloneRingSize` (8) clones per ring, each extra ring `CloneRingDistanceStep` (10 px) further out, and
  faces along its own fire direction (configurable).

**Type-change power-ups** (Arcane / Fire / Lightning) set the player's element immediately. No duration. The element
stays until another type-change pickup is collected.

## 10. HUD and screens

- HUD: HP bar, phase name + phase timer, active timed power-ups with remaining time (and stack counts), boss HP bar,
  current element indicator.
- Screens: Main Menu (Enter to start), Pause (Esc), Game Over and Victory (R to restart, Q to the main menu).
- Restart must fully reset all systems and pools.

## 11. Current status and placeholders

All of sections 1 to 10 are implemented and playable from the main menu to Victory / Game Over. The design values
above include the three approved balance changes from BALANCE.md (Lethora HP 30000, Phase 1 damage 150,
invulnerability 0.3 s).

Implemented systems:

- **Core:** GameConfig, enums, GameStateMachine (MainMenu, Playing, Paused, GameOver, Victory), RunOutcome,
  ElementRules, ObjectPool, CollisionMath, DebugLog.
- **Rendering:** VirtualResolutionRenderer (640x360, integer scaling, letterbox), Camera2D, ScreenShake,
  world/entity/particle renderers.
- **Sprites:** SpriteLibrary loads the art in `Platforms/WindowsDX12/Assets/Sprites` at startup (no Content
  Pipeline), decoded on the CPU by the platform `IImageDecoder` (GdiImageDecoder), located by SpriteAssetLocator under
  `AppContext.BaseDirectory` and reported in one SpriteLoadReport summary line (missing names also show as MISSING
  SPRITE in Debug builds). `Rendering/ImageProcessing` removes the magenta background, crops and area-downscales it
  (`GameConfig.Sprites`). CharacterRenderer draws the player, clones, enemies and Lethora Y-sorted with shadows, flips
  and the white hit-flash silhouette. GroundRenderer tiles 4 ground variants by a hashed tile coordinate. Sprites are
  visual only: colliders are unchanged. A missing file falls back to the placeholder.
- **Animation:** `Rendering/Animation` generates Idle / Move / Attack (and the mage's Cast) frames and the death
  dissolve from each static sprite at load (whole-pixel squash, stretch, lean and offsets on one shared canvas). A
  SpriteAnimator struct inside Player and Enemy is driven by CharacterAnimationSystem (distance-driven Move, attacks
  observed through `EnemyAttackContext.OnAttackPerformed`); clones copy the player's. DeathEffectSystem plays pooled
  dissolves (cap in `GameConfig.Animation`). Lethora has a pulsing aura. RunEndSequence freezes the game for
  `VictoryScreenDelay` (1.0 s, 0 = off) before the Victory screen. All values are in `GameConfig.Animation`; visual
  only.
- **Player:** movement, aiming, auto-fire, phase stats, invulnerability, clones.
- **Enemies:** EnemySystem with pooled enemies, behaviors (chase melee, melee + ranged, ranged keep-distance), enemy
  projectiles.
- **Collision:** SpatialHashGrid broad phase, swept projectile hits with pierce tracking, enemy separation, pickup
  touch, all in CollisionSystem.
- **Flow:** PhaseManager, SpawnDirector, GroupSpawner, EnemyGroupTracker, BossController (Lethora, summoning,
  guaranteed drop).
- **Rewards:** DropSystem, PickupSystem (magnet, lifetime), PowerUpSystem (independent 60 s stacks, type change).
- **UI:** code-generated BitmapFont, HudRenderer, AnnouncementQueue, power-up icons, RunStats, all screens.
- **Effects:** screen shake, pooled particles, enemy hit pop (toggles in `GameConfig.Effects`). Alt+Enter borderless
  fullscreen, minimum window size 640x360.

Tests: `dotnet test Tests/AIGame.Tests` (add `-c Release` for the Release build). They cover the rules of sections 4
to 9, frame-rate independence, the large-sample roll distributions, the run outcome and a zero-allocation check of
the gameplay update at full load.

Placeholders (keep this list in sync with README.md):

- **Power-up images:** pickups on the ground and HUD icons are code-drawn shapes and colors.
- **Character attacks:** the player's, clones' and enemies' projectiles are code-drawn shapes; melee hits have no
  swing or slash effect.
- **Spawn effects:** Lethora's summon ring and fade-in are code-drawn; normal enemies have no spawn effect.
- **Death effects:** the dissolve and the hit particles are generated in code from the sprites.
- **Sound:** none.
- Also generated in code: the animation frames (no real sprite sheets), the font, HUD and screens, and the fallback
  shapes for missing sprites.

Known limitations:

- The sprites are 2 to 3 times larger than their colliders (colliders were kept on purpose; see the sprite step's
  suggested radii).
- Only the WindowsDX12 platform project is set up and tested.
- Extra projectiles and clones add no damage against Dragons and Lethora at their keep distance (see BALANCE.md).
- The approved balance values (BALANCE.md section 6) are computed, not yet play-tested.

## 12. Debug keys

Debug builds only; a Release build contains none of them. The window title shows phase and spawn info in Debug
builds.

| Key | Action |
|---|---|
| F1 to F5 | Add a Fire Rate / Damage / Extra Projectile / Clone / Regeneration stack. |
| F6 to F8 | Drop an Arcane / Fire / Lightning type-change pickup at the mouse. |
| F9 | Drop a guaranteed pickup at the mouse. |
| F10 | Toggle a 100% drop chance. |
| F11 | Hide the HUD. |
| F12 | Debug overlay (frame time, FPS, GC counts, KB allocated per second, counts). |
| Z / X / C | Spawn an Orc / Demon / Dragon at the mouse. |
| V | Spawn a ring of Orcs. |
| B | Toggle god mode. |
| K | Kill all enemies (not Lethora). |
| G | Toggle sprites / placeholders. |
| O | Draw the collider circles of the player and the enemies, a line along each clone's fire direction (element color) with its clone number, and Lethora's minimum and maximum summon rings with a marker on each summoned member's spawn position for a few seconds. |
| T | Toggle the character animations (off = frame 0). |
| Y | Cycle slow motion (1x, 0.5x, 0.25x, 0.1x; gameplay deltaTime only). |
| U | Show each enemy's animator state and frame index. |
| I | Advance to the next phase now (clears the field, then the normal phase change; not in the boss phase). |
| N | End the current phase timer. |
| M | Jump to the boss phase. |
| J | Damage Lethora. |
| H | Set Lethora to low HP. |
| L | Toggle the verbose log (every hit and death). |
| P | Toggle the stress test (enemy cap, 5 clones, extra projectiles, fire-rate and damage stacks, god mode). |
| Page Down / Page Up | Force Game Over / Victory. |

Free letters for future debug keys: E, F. Game keys (never reuse): W, A, S, D, R, Q, Esc, Enter (Alt+Enter =
fullscreen).
