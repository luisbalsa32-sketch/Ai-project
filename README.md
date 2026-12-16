# Mage Survivors

A 2D pixel-art survivors-style game made with [MonoGame](https://monogame.net/) 3.8 and C#. You play a mage who
fires automatically toward the mouse. Survive three timed phases of growing enemy waves, then defeat the boss,
Lethora.

This repository is my W14 final delivery for the Artificial Intelligence class: a playable vertical slice built
prompt by prompt with a coding agent (Claude Code). Every coding prompt is in the commit history, one commit per
prompt, with the prompt text in the commit message.

## Starting point

**My own game.** I did not use the class game (Pip, platforms and the guard) or its prompts. I built a small slice
of my own game, a survivors-like with a mage, and wrote my own prompts in the class format (goal, context,
constraints, done, not now). The design of the slice is in [AGENTS.md](AGENTS.md), sections 4 to 10.

**Scope of the slice:** a survive loop that ends with a result screen. One run goes from the main menu through
Phase 1, Phase 2, Phase 3 and the boss fight to a Victory or Game Over screen, and R starts a new run.

## Run it

### Option A: packaged build (no SDK needed)

Open the `Build/` folder of the delivery, unzip it and run `AIGame.exe`. It is a self-contained Windows x64 build,
so .NET does not need to be installed.

### Option B: from a clean clone

Requirements: Windows 10 or 11 (x64) and the [.NET 10 SDK](https://dotnet.microsoft.com/download). Visual Studio is
optional.

```sh
git clone https://github.com/luisbalsa32-sketch/Ai-project.git
cd Ai-project
dotnet build AIGame.sln -c Release
dotnet run --project Platforms/WindowsDX12 -c Release
```

The first build downloads the NuGet packages, so it needs internet access. Always build the whole solution
(`AIGame.sln`) once before building or running a single project. The MonoGame Content Builder is a separate project
that needs one solution-wide restore first.

You can also open `AIGame.sln` in Visual Studio, set `AIGame.WindowsDX12` as the startup project and press F5. That
runs a Debug build, which has extra developer keys (see [AGENTS.md](AGENTS.md), section 12).

To make the packaged build yourself:

```sh
dotnet publish Platforms/WindowsDX12/AIGame.WindowsDX12.csproj -c Release -r win-x64 --self-contained true -o Build
```

## How to play

| Key | Action |
|---|---|
| W A S D | Move |
| Mouse | Aim (firing is automatic) |
| Enter | Start (main menu) |
| Esc | Pause / resume; quit from the main menu |
| R | Restart (Game Over / Victory) |
| Q | Back to the main menu (Pause / Game Over / Victory) |
| Alt + Enter | Toggle borderless fullscreen |

- **Goal.** Survive Phase 1, Phase 2 and Phase 3 (120 s each), then kill the boss Lethora and every enemy left on
  the field. That shows the **Victory** screen.
- **Lose.** Your HP reaches 0. That shows the **Game Over** screen.
- **Restart.** Press R on either screen. It fully resets the run.
- **Elements.** Every attack and every enemy is Arcane (purple), Fire (orange) or Lightning (yellow). Lightning beats
  Fire, Fire beats Arcane, Arcane beats Lightning: x1.5 damage on a strong match, x0.5 on a weak one. You start as
  Arcane and change element only by picking up a type-change drop.
- **Phases.** When a phase timer ends, spawning stops and the next phase starts once every enemy is dead. Each phase
  raises your HP and damage and refills your HP.
- **Enemies.** Orcs chase you and hit in melee. Demons chase you and also shoot from range. Dragons keep their
  distance and shoot. Each comes in all three elements.
- **Boss.** Lethora (Arcane) keeps her distance, shoots, and summons a new group of 12 enemies around herself 5 s
  after her current group is wiped out.
- **Drops.** Killed enemies may drop a timed power-up (60 s each, stackable): Fire Rate, Damage, Extra Projectile,
  Clone and Regeneration. They may also drop a type-change pickup. All timed power-ups end when a phase changes.

The game pauses by itself when its window loses focus. A full run to Victory takes at least 6 minutes (three 120 s phases), plus the time to clear each phase and to kill
Lethora.

## The system built with the coding agent: enemy AI

The enemy behaviors in `Source/AI/` were built with the coding agent. Each enemy type has its own behavior class
behind the `IEnemyBehavior` interface:

| Class | Used by | What it does |
|---|---|---|
| `MeleeChaseBehavior` | Orc | Runs straight at the player and attacks in melee while in range. |
| `MeleeRangedBehavior` | Demon | Chases the player. Fires its long-range attack whenever it is off cooldown, otherwise hits in melee. |
| `RangedKeepDistanceBehavior` | Dragon, Lethora | Moves to a fixed distance from the player, backs away if the player comes closer, and shoots. |

**Agent type: model-based reflex.** Each enemy reacts to what it perceives each frame (where the player is) with fixed
condition-action rules, but it also keeps internal state that the current percept does not show: its attack timer,
the Demon's ranged cooldown and the Dragon's "repositioning" flag.

The boss (`Source/Systems/BossController.cs`) adds summoning on top of the ranged behavior: Lethora summons one group at
a time, waits until it is wiped out and then waits 5 s before the next one.

## A test that can fail

The tests are in `Tests/AIGame.Tests` (xUnit, 357 tests). Run them with:

```sh
dotnet test Tests/AIGame.Tests
```

The enemy AI tests are in `Tests/AIGame.Tests/EnemyBehaviorTests.cs`. They drive the real behavior classes frame by
frame, at 30, 60 and 144 FPS, and count the attacks.

**How to make it fail on purpose:** in `Source/Core/GameConfig.cs`, change the Orc's `AttacksPerSecond: 2f` to `3f`
and run the tests again. Four tests go red:

```
Failed Orc_InMelee_AttacksTwicePerSecond_AtAnyFrameRate(fps: 30)
Failed Orc_InMelee_AttacksTwicePerSecond_AtAnyFrameRate(fps: 60)
Failed Orc_InMelee_AttacksTwicePerSecond_AtAnyFrameRate(fps: 144)
Failed Orc_WithRealPlayer_LandsTwoHitsPerSecond_ForSixtyDamageEach
```

Put the value back to `2f` and all tests pass again. I checked this on 2026-12-16.

## Placeholders

Everything in this list is not final. Each item is either generated in code or missing.

| Placeholder | What is there now |
|---|---|
| Power-up images | The power-up and type-change pickups on the ground and their HUD icons are simple shapes and colors drawn in code (`Source/Rendering/PickupRenderer.cs`, `Source/UI/PowerUpIcons.cs`). |
| Character attacks | All attacks are placeholders. This includes the player's and the clones' projectiles, the Demon, Dragon and Lethora projectiles, and the melee hits, which have no swing or slash effect. Projectiles are colored shapes made in code (`ProjectileRenderer.cs`, `EnemyProjectileRenderer.cs`). |
| Spawn effects | When Lethora summons a group, each enemy gets a one-pixel purple ring drawn in code (`SummonEffectRenderer.cs`) and a short fade-in. Enemies in the normal phases appear with no spawn effect. |
| Death effects | The death "dissolve" and the hit particles are generated in code from the character sprite (`DeathEffectRenderer.cs`, `ParticleRenderer.cs`). |
| Sound | There is no sound or music. |

Also generated in code (rough, but not missing):

- **Animation.** There are no real sprite sheets. The Idle, Move and Attack frames are made at load time by squashing,
  stretching and leaning one static image per character (`Source/Rendering/Animation/`).
- **UI.** The font, HUD bars, menus and screens are drawn in code (`Source/UI/BitmapFont.cs`, `HudRenderer.cs`).
- **Fallback shapes.** If a sprite file is missing, that character is drawn as a colored shape instead.

The AI-made images used in the game are the mage (3 elements), the Orc, Demon and Dragon (3 elements each), Lethora
and 4 ground tiles. They are in `Platforms/WindowsDX12/Assets/Sprites/`, and their prompts are in the image prompt log.

## Project layout

| Folder | Contents |
|---|---|
| `Source/` | All game code. Every tunable value is in `Source/Core/GameConfig.cs`. |
| `Source/AI/` | The enemy behaviors (the agent-built system above). |
| `Platforms/WindowsDX12/` | The Windows entry point and window setup. |
| `Platforms/WindowsDX12/Assets/Sprites/` | Character and ground art, copied next to the executable at build time. |
| `Tests/AIGame.Tests/` | The xUnit tests. |
| `Content/`, `Resources/` | MonoGame content builder and app icons (the sprite art does not use them). |
| `AGENTS.md` | The game, the files and the rules for the coding agent. |
| `BALANCE.md` | Computed balance review and the approved value changes. |
