---
status: reverse-documented
source: Assets/Scripts/Manager/SaveSystem.cs, Assets/Scripts/Core/GameManager.cs
date: 2026-08-01
verified-by: Nguyen Cong Bang
---

# Game State / Save Management Design

> **Note**: This document was reverse-engineered from the existing implementation
> via `/reverse-document`. For the persistence architecture (why PlayerPrefs,
> why the multi-key split), see `docs/architecture/adr-0003-save-persistence-split.md`.

## Overview

Automatic, invisible-by-default persistence of the entire farm state
(inventory, unlocks, grid/tiles, drone position). The player never
manually saves — the game saves for them, matching the low-friction,
non-punishing design already established for the educational context (see
`design/gdd/level-progression.md`'s timer behavior).

## Player Fantasy

Not a fantasy in its own right — its entire job is to be invisible. The
player should never think about saving; progress should simply always be
there when they come back.

## Detailed Rules

### Save triggers (all automatic, no manual save button)

- Every `60` seconds (`AUTO_SAVE_INTERVAL`) while any scene with a
  `SaveSystem` is active.
- On application quit (`OnApplicationQuit`).
- On every level completion (`LevelManager.CompleteDelay()` calls
  `GameManager.Instance.SaveGame()` — see
  `design/gdd/level-progression.md`).

### Sandbox has a fully separate save (confirmed intentional isolation)

Playing in Sandbox mode reads/writes a different `PlayerPrefs` key than
the main campaign — experimenting or destroying the Sandbox farm can never
affect real level progress. See ADR-0003 for the architecture.

### Load happens once, after every gameplay system is ready

`GameManager.Start()` initializes `GridManager`, `InventorySystem`,
`UnlockSystem`, and `Drone` in that fixed order, **then** calls
`saveSystem.Load()` last — restoring saved state requires every system to
already exist and be ready to receive it.

### Schema v3-v9 keeps Drone, Maze, crop-field, fertilizer, reusable-treasure, and Dinosaur state while preserving old saves

New saves write an ordered `drones` list (`Drone #1` first) as well as the
legacy `droneX`/`droneY` fields. A missing or empty list is a valid pre-v3
one-Drone save, restored from those legacy coordinates. On load, Research
restores first, then `DroneManager` clamps saved worker count to owned
capacity and restores positions after the grid exists. Active script
coroutines are deliberately not saved.

Schema v4 additionally stores an active maze's size, entry, treasure and wall
bitmask. Missing `maze` remains an ordinary farm, so earlier saves need no
migration. A maze restores after normal grid tiles and before Drone positions.

Schema v5 stores the shared one-harvest Sunflower bonus lockout. A missing
boolean in an older save safely restores as `false`, meaning the next eligible
largest-Petal harvest can receive its normal field bonus.

Schema v6 stores each generic plant's Polyculture companion entity and target
coordinates. Missing v6 fields represent `None`, which causes a one-time valid
random request during load; the migrated request is stable thereafter.

Schema v7 stores the fertilized flag of every planted crop. Missing flags are
safe `false`, so old saves never gain an unexpected WeirdSubstance conversion.

Schema v8 extends a saved maze with its farm origin, next Treasure location,
accumulated Gold, and reuse count. A v4-v7 maze safely falls back to origin
`(0, 0)`, one normal maze reward, and a newly selected next chest when those
fields are absent.

Schema v9 stores the active Dinosaur Hat's ordered tail, Apple, and next Apple
location. Missing state is a safe no-hat default; restoration happens after
Drone positions because the Apple overlay belongs to the Drone's final tile.

### "Reset Progress" is a separate, explicit, confirmed-destructive action

Not part of `SaveSystem` itself, but its natural counterpart:
`LevelSelectUI`'s "Reset Progress" button (see
`design/gdd/level-progression.md`) deletes `HighestLevel`,
`CF_TutorialDone`, `CF_HasPlayed`, **and** `CodeFarm_Save_v1` together,
behind a confirmation dialog — this is the one place all the split
persistence keys documented in ADR-0003 are torn down as a single
coordinated player-facing action, even though they're written
independently.

## Formulas

- **Auto-save interval**: fixed `60s`, not currently tunable per scene or
  player setting.
- No other formulas — this system has no numeric gameplay values of its
  own, only orchestration.

## Edge Cases

- **A corrupted or unparseable save**: `Load()` catches any exception,
  logs an error, and simply doesn't restore anything — the game continues
  with default/fresh state rather than crashing. No player-facing recovery
  message currently exists for this case.
- **First-ever launch** (`HasSave()` returns `false`): `Load()` logs "No
  save found – starting fresh" and returns immediately; `GameManager`'s
  system initialization already set up default fresh state beforehand, so
  this is a true no-op, not a special first-run path.
- **Tiles that were touched and then returned to default state** (e.g. a
  planted-then-harvested tile back to empty Grassland with no water) are
  correctly excluded from the next save's delta — the check is against
  *current* state at save time, not save history.

## Dependencies

- **`GameManager`** — owns initialization order and exposes `SaveGame()`
  as the single external trigger point other systems call.
- **`InventorySystem` / `UnlockSystem` / `GridManager` / `Drone`** — every
  field of `GameSaveData` is collected from and restored into these four
  systems directly; see their respective GDDs for what each field means.
- **`LevelManager`** — triggers `SaveGame()` on level completion; its own
  `HighestLevel` persistence is a separate key (ADR-0002/ADR-0003), not
  part of this system's JSON blob.
- **`LevelSelectUI`** — "Reset Progress" is the sole UI-facing consumer of
  `DeleteSave()`-equivalent behavior (implemented directly via
  `PlayerPrefs.DeleteKey` calls, not by calling `SaveSystem.DeleteSave()`
  — see Follow-Up).

## Tuning Knobs

- `AUTO_SAVE_INTERVAL` (`60f` seconds) — hardcoded constant, no per-scene
  or difficulty variation.
- Save key strings (`SAVE_KEY_MAIN`, `SAVE_KEY_SANDBOX`) — hardcoded;
  changing them would orphan any existing player's save data (a de facto
  wipe), so this is effectively a one-way constant once shipped.

## Acceptance Criteria

- Progress made in the main campaign is fully restored after an app
  restart, including partial tile state, inventory, and unlock levels.
- Sandbox progress never appears in, or is overwritten by, main campaign
  saves or vice versa.
- A save/load cycle preserves plant-specific state exactly (Cactus Size,
  Sunflower Petals, Pumpkin IsDead) and preserves the pending Sunflower
  bonus lockout — see
  `design/gdd/plant-entity-system.md`.
- A v3 Sandbox save restores every Drone in stable saved order; a v1/v2 save
  without `drones` restores exactly one Drone at legacy coordinates.
- "Reset Progress" clears all persistence keys (main save + progression
  gates) together, requiring explicit confirmation first.

## Follow-Up / Open Items

- `GameSaveData.version` exists but is never read/compared on load — no
  migration path for a future schema change. Flagged in ADR-0003 as a
  real, currently-unaddressed risk, not solved in this pass.
- `LevelSelectUI`'s "Reset Progress" duplicates key-deletion logic
  directly (`PlayerPrefs.DeleteKey("CodeFarm_Save_v1")`) rather than
  calling `SaveSystem.DeleteSave()` — functionally correct today since the
  key string matches, but it's a hardcoded string duplicated across two
  files rather than a single source of truth. Minor consistency gap, not
  a bug.
- No corrupted-save recovery UX exists — a parse failure is silent to the
  player (game just starts fresh-looking). Not currently flagged as
  urgent (no evidence of it happening in practice), but worth knowing if
  players ever report "lost progress" reports that don't match Reset
  Progress usage.
