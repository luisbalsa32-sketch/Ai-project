# Balance review

**Status: all three proposals in section 6 were approved and applied** (Lethora HP 30000, Phase 1 base damage 150,
invulnerability 0.3 s). Sections 1-5 describe the values **before** that change, which is what the analysis was
based on; section 7 gives the main results with the new values.

## 1. Current values

### Player

| Phase | Max HP | Base damage | Attacks/s | Single-target DPS |
|---|---|---|---|---|
| 1 | 500 | 100 | 1 | 100 |
| 2 | 700 | 400 | 1 | 400 |
| 3 and Boss | 1500 | 700 | 1 | 700 |

Move speed 140 px/s, invulnerability after a hit 0.5 s, projectile speed 400 px/s, range 400 px, pierce 10,
projectile collider radius 3 px, player collider radius 6 px.

### Enemies

| Type | HP | Damage | Attacks/s | Speed | Ranges | Collider radius |
|---|---|---|---|---|---|---|
| Orc | 300 | 60 | 2 | 90 | melee 20 | 6 |
| Demon | 800 | 100 | 1 | 110 | melee 28, ranged 180 (3 s cooldown) | 8 |
| Dragon | 2500 | 200 | 1 | 60 | ranged 260, keeps 200 px | 14 |
| Lethora | 7000 | 300 | 1 | 50 | ranged 300, keeps 240 px | 20 |

Enemy projectile speed 220 px/s. Lethora summons a group of 12 (boss phase mix) 5 s after her previous group is fully dead.

### Phases, spawning, drops, power-ups

| Phase | Duration | Intensity | Group size | Orc / Demon / Dragon | Drop chance |
|---|---|---|---|---|---|
| 1 | 120 s | 0.4 | 5 | 85 / 15 / 0 | 20% |
| 2 | 120 s | 0.6 | 7 | 50 / 40 / 10 | 30% |
| 3 | 120 s | 0.8 | 10 | 20 / 50 / 30 | 40% |
| Boss | until victory | 1.0 | 12 | 20 / 50 / 30 | 40% |

Group interval 8 s, at most 3 active groups, enemy cap 150. Drops: 70% timed power-up (14% each), 30% type change
(10% each). Pickups last 15 s, magnet radius 48 px. Timed power-ups last 60 s per stack: +25% attack rate, +25%
damage, +1 projectile (10° fan), +1 clone, +10 HP/s regeneration. All timed stacks are removed on every phase change.

## 2. Time to kill one enemy

Hits needed = ceil(HP / damage per hit). The first shot is immediate, so the time is (hits - 1) / attack rate
(projectile travel, at most 1 s over the 400 px range, is not included). "n stacks" means n Damage **and** n Fire
Rate stacks: damage and attack rate are both x(1 + 0.25 n), so x1.5 each at n = 2 and x2.25 each at n = 5.
Element: worst x0.5, neutral x1.0, best x1.5. Cells show hits / seconds.

### Phase 1 (100 damage)

| Enemy | Element | 0 stacks | 2 stacks | 5 stacks |
|---|---|---|---|---|
| Orc | worst | 6 / 5.0 s | 4 / 2.0 s | 3 / 0.9 s |
| Orc | neutral | 3 / 2.0 s | 2 / 0.7 s | 2 / 0.4 s |
| Orc | best | 2 / 1.0 s | 2 / 0.7 s | 1 / 0 s |
| Demon | worst | 16 / 15.0 s | 11 / 6.7 s | 8 / 3.1 s |
| Demon | neutral | 8 / 7.0 s | 6 / 3.3 s | 4 / 1.3 s |
| Demon | best | 6 / 5.0 s | 4 / 2.0 s | 3 / 0.9 s |

Dragons do not spawn in Phase 1.

### Phase 2 (400 damage)

| Enemy | Element | 0 stacks | 2 stacks | 5 stacks |
|---|---|---|---|---|
| Orc | worst | 2 / 1.0 s | 1 / 0 s | 1 / 0 s |
| Orc | neutral / best | 1 / 0 s | 1 / 0 s | 1 / 0 s |
| Demon | worst | 4 / 3.0 s | 3 / 1.3 s | 2 / 0.4 s |
| Demon | neutral | 2 / 1.0 s | 2 / 0.7 s | 1 / 0 s |
| Demon | best | 2 / 1.0 s | 1 / 0 s | 1 / 0 s |
| Dragon | worst | 13 / 12.0 s | 9 / 5.3 s | 6 / 2.2 s |
| Dragon | neutral | 7 / 6.0 s | 5 / 2.7 s | 3 / 0.9 s |
| Dragon | best | 5 / 4.0 s | 3 / 1.3 s | 2 / 0.4 s |

### Phase 3 and Boss (700 damage)

| Enemy | Element | 0 stacks | 2 stacks | 5 stacks |
|---|---|---|---|---|
| Orc | any | 1 / 0 s | 1 / 0 s | 1 / 0 s |
| Demon | worst | 3 / 2.0 s | 2 / 0.7 s | 2 / 0.4 s |
| Demon | neutral | 2 / 1.0 s | 1 / 0 s | 1 / 0 s |
| Demon | best | 1 / 0 s | 1 / 0 s | 1 / 0 s |
| Dragon | worst | 8 / 7.0 s | 5 / 2.7 s | 4 / 1.3 s |
| Dragon | neutral | 4 / 3.0 s | 3 / 1.3 s | 2 / 0.4 s |
| Dragon | best | 3 / 2.0 s | 2 / 0.7 s | 2 / 0.4 s |
| **Lethora** (Lightning, worst) | worst | 20 / 19.0 s | 14 / 8.7 s | 9 / 3.6 s |
| **Lethora** (Arcane, start element) | neutral | 10 / 9.0 s | 7 / 4.0 s | 5 / 1.8 s |
| **Lethora** (Fire, best) | best | 7 / 6.0 s | 5 / 2.7 s | 3 / 0.9 s |

### Pierce, extra projectiles and clones

- **Pierce 10 on groups.** One projectile damages every enemy on its line (up to 10). Against a tight cluster the
  time to clear a group approaches the time to kill its toughest member; against a spread-out group it approaches
  the sum of all members. Both bounds are used in section 4.
- **Extra projectiles do not add single-target damage at range.** The neighbouring shot of the 10° fan is
  d x sin(10°) = 0.17 d to the side. It still touches a target only if that is at most collider + 3 px: within
  98 px for a Dragon and 132 px for Lethora. Both keep 200 / 240 px away, so against them only the centre shot hits.
- **Clones never hit what the player aims at**, since they shoot the opposite way. They help against crowds behind
  the player, not against Lethora.

## 3. Damage the player receives

A landed hit starts 0.5 s of invulnerability, so **at most 2 hits per second land, whatever the crowd size**. The
damage per second the player can receive is therefore 2 x the damage of the hits around them:

| Source | Max DPS on the player | Phase 1 (500 HP) | Phase 2 (700 HP) | Phase 3 / Boss (1500 HP) |
|---|---|---|---|---|
| 1 Orc, or any number of Orcs | 120 | 4.2 s | 5.8 s | 12.5 s |
| Demons (2+ in reach) | 200 | 2.5 s | 3.5 s | 7.5 s |
| Dragons (2+ in range) | 400 | - | 1.8 s | 3.8 s |
| Lethora + Dragons (her 300 once per second + one Dragon hit) | 500 | - | - | 3.0 s |

Times are "until death if every possible hit lands". One Regeneration stack heals 10 HP/s; 5 stacks cancel 40% of
an Orc crowd. A single Orc already reaches the cap (2 x 60 = 120 DPS), so **a crowd of 12 Orcs deals exactly as
much damage as one Orc**. Crowds only add danger by blocking movement and by mixing in stronger hits.

## 4. Groups, the 8 s interval and the 3-group limit

| | Phase 1 | Phase 2 | Phase 3 | Boss wave |
|---|---|---|---|---|
| Expected HP per group | 5 x 375 = 1875 | 7 x 720 = 5040 | 10 x 1210 = 12100 | 12 x 1210 = 14520 |
| Incoming HP per second (one group / 8 s) | 234 | 630 | 1513 | - |
| Group lifetime, no pierce overlap (HP / DPS) | 18.8 s | 12.6 s | 17.3 s | 20.7 s |
| Group lifetime, tight cluster (toughest member) | ~7 s | ~6 s | ~3 s | ~3 s |
| Max groups spawned in 120 s (first at t = 0) | 16 | 16 | 16 | - |
| Max enemies spawned per phase | 80 | 112 | 160 | 12 per wave + Lethora |
| Max enemies alive at once | 15 | 21 | 30 | 13 |

- A new group only waits when 3 groups are active. With lifetimes under 3 x 8 = 24 s, spawning is almost never
  blocked, so each phase sees close to 16 groups.
- A group of 5, 7 or 10 becomes inactive only when it is fully dead (1 survivor is still at least 10%). Only the
  boss waves of 12 become inactive with 1 survivor, and those use their own timer.
- The enemy cap (150) is never reached in normal play; the most alive at once is 30 (Phase 3).
- **Difficulty curve (group lifetime with no pierce): Phase 1 18.8 s, Phase 2 12.6 s, Phase 3 17.3 s.** Phase 2 is
  the easiest phase, and Phase 1 is harder than Phase 2. The 4x damage jump from Phase 1 to Phase 2 makes every Orc
  a one-shot from Phase 2 on.
- **Power-ups snowball in Phase 3.** If every spawned enemy dies, the expected timed drops per phase are
  80 x 0.2 x 0.7 = 11 (Phase 1), 23.5 (Phase 2) and 45 (Phase 3). Each stack lives 60 s of the 120 s phase, so
  on average about 5.6, 11.8 and 22 stacks are active. That is about 4 to 5 stacks of each type in Phase 3, which
  is the "5 stacks" column. All stacks are removed when the boss phase starts.

## 5. Findings

1. **Lethora dies in a few seconds.** With 7000 HP she lasts 9 s with the starting element (Arcane, neutral) and
   6 s with Fire, before her first summoned wave is even cleared. A few boss-phase drops bring that to about 2 s.
2. **Phase 1 is harder than Phase 2.** The 100 base damage needs 8 hits per Demon. A Phase 1 group lasts 18.8 s
   against 12.6 s in Phase 2.
3. **Crowds add no damage** because of the 0.5 s invulnerability window. In Phase 3 an Orc crowd needs 12.5 s of
   uninterrupted hits to kill the player, while each Orc dies to one shot.
4. **Extra projectiles and clones are useless against Lethora and Dragons at their keep distance.** This is
   information only: they are crowd tools by design.

## 6. Proposed changes (approved and applied)

| # | Value | Current | Proposed | Reason |
|---|---|---|---|---|
| 1 | `Boss.Stats.MaxHp` (Lethora HP) | 7000 | **30000** | 42 s with the neutral element and no stacks (43 hits), 28 s with Fire, 85 s with Lightning, about 8 s with 5 + 5 stacks. The fight then lasts long enough for 2 to 3 summoned waves. |
| 2 | Phase 1 `BaseDamage` | 100 | **150** | Orc 2 hits (1 s), Demon 6 hits (5 s). A Phase 1 group lasts 12.5 s, the same as Phase 2 (12.6 s), so the curve becomes 12.5 / 12.6 / 17.3 s instead of dipping in Phase 2. |
| 3 | `Player.InvulnerabilityDuration` | 0.5 s | **0.3 s** (optional) | Raises the cap to 3.3 hits/s, so crowds start to matter: 2+ Orcs reach 200 DPS. A single Orc keeps its approved 2 hits/s (120 DPS) because its own rate is below the new cap, so the Orc change stays as approved. |

AGENTS.md sections 4 and 5 were updated with the new values.

## 7. Results with the approved values

| | Before | After |
|---|---|---|
| Lethora, Arcane (neutral), no stacks | 10 hits / 9 s | 43 hits / 42 s |
| Lethora, Fire (best), no stacks | 7 hits / 6 s | 29 hits / 28 s |
| Lethora, Lightning (worst), no stacks | 20 hits / 19 s | 86 hits / 85 s |
| Lethora, neutral, 5 Damage + 5 Fire Rate | 5 hits / 1.8 s | 20 hits / 8.4 s |
| Phase 1 Orc / Demon (neutral) | 3 hits / 2 s, 8 hits / 7 s | 2 hits / 1 s, 6 hits / 5 s |
| Group lifetime, no pierce: Phase 1 / 2 / 3 | 18.8 / 12.6 / 17.3 s | 12.5 / 12.6 / 17.3 s |
| Max landed hits on the player | 2 per second | 3.3 per second |
| One Orc / 2+ Orcs, max DPS on the player | 120 / 120 | 120 / 200 |
| Demon crowd / Dragon crowd, max DPS (2 needed before, 4 after) | 200 / 400 | 333 / 667 |
| Lethora + Dragons, max DPS (her 1 hit/s, the rest from Dragons) | 500 | 767 |

Side effect of the shorter invulnerability: a single Orc now lands every one of its attacks (2 hits/s exactly);
before, the 0.5 s window could block one hit when the timings lined up. Large crowds of Demons and Dragons can hit
about 1.7 times harder than before, so Phases 2 and 3 are more dangerous when the player is surrounded. Phase 3
time to die when fully surrounded: Demon crowd 4.5 s (was 7.5 s), Dragon crowd 2.2 s (was 3.8 s).
