# Mage Survivors (working title)

A 2D pixel-art survivors-style game made with [MonoGame](https://monogame.net/) 3.8 and C#. You play a mage who
fires automatically toward the mouse. Survive three timed phases of growing enemy waves, then defeat the boss,
Lethora.

The player, enemies, Lethora and the ground use sprite art from `Platforms/WindowsDX12/Assets/Sprites`. It is
loaded at startup without the Content Pipeline: the magenta background is removed and each image is scaled to its
in-game size. A missing file falls back to a colored placeholder shape. Projectiles, pickups, effects and text are
still generated in code.

## The game

- **Elements.** Every attack and every enemy is Arcane (purple), Fire (orange) or Lightning (yellow).
  Lightning beats Fire, Fire beats Arcane, Arcane beats Lightning: x1.5 damage on a strong match, x0.5 on a weak one.
  You start as Arcane and change element only by picking up a type-change drop.
- **Phases.** Phases 1, 2 and 3 each last 120 s. When the timer ends, spawning stops and the next phase starts once
  every enemy is dead. Each phase raises your HP and damage and refills your HP.
- **Enemies.** Orcs chase you and hit in melee. Demons chase you and also shoot from range. Dragons keep their
  distance and shoot. Each comes in all three elements.
- **Boss.** Lethora (Arcane) keeps her distance, shoots, and summons a new group of 12 enemies 5 s after her
  current group is wiped out. Kill her and every enemy on the field to win.
- **Drops.** Killed enemies may drop a timed power-up (60 s each, stackable): Fire Rate, Damage, Extra Projectile,
  Clone and Regeneration. They may also drop a type-change pickup. All timed power-ups end when a phase changes.

## Controls

| Key | Action |
|---|---|
| W A S D | Move |
| Mouse | Aim (firing is automatic) |
| Enter | Start (main menu) |
| Esc | Pause / resume; quit from the main menu |
| R | Restart (Game Over / Victory) |
| Q | Back to the main menu (Pause / Game Over / Victory) |
| Alt + Enter | Toggle borderless fullscreen |

The game pauses by itself when its window loses focus. Debug builds have extra keys (spawning, power-ups, stress
test, overlay); they are listed in AGENTS.md, section 11.

## Build and run

Requirements: Windows and the .NET 10 SDK (the projects target `net10.0-windows`, MonoGame WindowsDX12).

```sh
dotnet build AIGame.sln
dotnet run --project Platforms/WindowsDX12
```

Use `-c Release` for a build without any debug tools. Or open `AIGame.sln` in Visual Studio and run the
`AIGame.WindowsDX12` project.

> Build the solution once before building a single project. The Content Builder is a separate project that the
> platforms invoke instead of reference, so it needs one solution-wide restore first.

## Tests

```sh
dotnet test Tests/AIGame.Tests
dotnet test Tests/AIGame.Tests -c Release
```

The xUnit tests cover the game rules (elements, phases, spawning, groups, drops, power-ups, boss, run outcome),
frame-rate independence, large-sample roll distributions and a zero-allocation check of the gameplay update at full
load.

## Project layout

| Folder | Contents |
|---|---|
| `Source/` | All game code. Every tunable value is in `Source/Core/GameConfig.cs`. |
| `Platforms/WindowsDX12/` | The Windows entry point and window setup. |
| `Tests/AIGame.Tests/` | The xUnit tests. |
| `Platforms/WindowsDX12/Assets/Sprites/` | Character and ground art, copied next to the executable at build time. |
| `Content/`, `Resources/` | MonoGame content builder and app identity/icons (the sprite art does not use them). |
| `AGENTS.md` | Design spec, coding rules and current status. |
| `BALANCE.md` | Computed balance review and proposed value changes. |
