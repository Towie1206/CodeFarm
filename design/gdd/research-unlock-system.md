---
status: reverse-documented
source: Assets/Scripts/Core/UnlockSystem.cs, Assets/Scripts/UI/ResearchUI.cs
date: 2026-08-01
verified-by: Nguyen Cong Bang
---

# Research/Unlock System Design

> **Note**: This document was reverse-engineered from the existing implementation
> via `/reverse-document`. It captures current behavior and design intent
> clarified with the user. This session also removed two non-functional
> catalog entries found during analysis — see Follow-Up.

## Overview

A flat, per-`UnlockType` leveled progression system: players spend
accumulated resources (see `design/gdd/inventory-economy.md`) to raise an
unlock's level, gated by a hardcoded cost table. Each unlock either grants
access to a plant type, improves a stat (Speed, yield), or expands the
world. This is the mechanical expression of the persistent-economy pillar
— Research is where accumulated resources actually go.

## Player Fantasy

The programmer-farmer isn't just automating — they're investing. Research
is the one place player choice (which unlock to prioritize) directly
shapes what's possible in future scripts (new plant types available to
`plant()`, faster `actionDuration`, more grid space).

## Detailed Rules

### Unlocks are leveled, not binary, with a flat cost table

`UnlockType → int level` (0 = not unlocked). `TryUnlock` always targets
`current level + 1`; `GetCost` looks up `(type, level)` in a flat list
(`CostTable`), returning `null` if not found — which doubles as the "maxed
out, no higher level defined" signal.

### 14 currently-active unlock types (workers, crop loops, and supplies)

Workers is a three-tier, Sandbox-only Research path. Each tier opens one
additional slot for `spawn_drone(worker)`, increasing total capacity from one
Drone to four. Campaign scenes intentionally hide and reject this Research so
their single-Drone lessons remain stable.

Mazes is a six-tier, Sandbox-only Research path. It enables
`use_item(Items.WeirdSubstance, n)` on a mature Bush to create a perfect maze
and treasure challenge. Each tier doubles both Gold reward and the substance
needed per maze side; see `design/gdd/maze-treasure-system.md`.

Dinosaurs is a six-tier Cactus-priced Research path. It enables
`change_hat(Hats.DinosaurHat)`: Apple-guided tail movement becomes a deliberate
state/coordinate programming challenge, and unequipping the hat turns tail
length into quadratic Bone. See `design/gdd/dinosaur-hat-system.md`.

Costs is a one-tier Research path priced at 30 Carrot. It unlocks
`get_cost(target, level=None)`, which exposes current trade, seed, and
Research requirements to automation without allowing scripts to mutate those
definitions. The level-three Workers price uses the resulting DroneCore
contract together with 5 Gold.

Speed (6 levels, reduces `Drone.actionDuration` — see
`design/gdd/drone-control.md`), Expand (5 levels, grows the grid by one row
and one column via `GameManager.ExpandWorld()`), Trees (3 levels, raises `TreePlant.YieldLevel`),
Carrots (2 levels — level 1 unlocks planting, level 2 raises yield),
Sunflowers/Pumpkins/Cactus (1 level each — unlock-only, gate checked
directly in `Drone.DoPlant`'s `IsPlantUnlocked`). Cactus also enables the
`measure(dir)` and `swap(dir)` sorting loop; its advanced yield comes from
chain-harvesting a sorted region rather than from its random Size.

Polyculture has two live Wood-priced levels. It enables `get_companion()` for
Grass, Bush, Tree, and Carrot layouts; each level raises the eligible search
radius. Watering has nine Wood-priced levels and supplies Water every ten
seconds (one tank at level 1, doubling per level). Fertilizer has four
Wood-priced levels with the same tank cadence; applying one fertilizer
accelerates a plant's growth and converts half of that harvest's primary crop
yield into WeirdSubstance.

### The `UnlockType` enum contains many more values than are actually wired up

`GameTypes.cs`'s `UnlockType` enum lists ~30 values (`Plant`, `Grass`,
`Watering`, `Fertilizer`, `Mazes`, `Megafarm`, `Dinosaurs`, `Polyculture`,
`Costs`, `Debug`, `Import`, `Utilities`, `Hats`, `AutoUnlock`,
`Leaderboard`, `Simulation`, `Timing`, `Senses`, `Lists`, `Dictionaries`,
`Operators`, `Functions`, and (until this session) `Loops`/`Variables`) —
fourteen have a `CostTable` entry, a `ResearchUI` catalog row, AND real
player-facing behavior. The rest are inert enum values with no code path
that ever sets or reads them meaningfully. This strongly resembles a
name list carried over from the game's reference inspiration (Farmer Was
Replaced's own research tree uses several of these exact names) that was
never trimmed to this project's actual scope.

### Script-driven purchases refresh confirmed state

`Unlocks.Drones` and `Unlocks.Mazes` are Sandbox-only live features and return
`False` without spending outside Sandbox. Workers capacity is
`1 + NumUnlocked(Unlocks.Drones)`; purchasing opens capacity only, while a
physical worker appears when code assigns a named top-level function through
`spawn_drone()`.

`unlock(Unlocks.X)` uses the same `TryUnlock` path as the panel and only
targets the fourteen live features (Speed, Expand, Costs, Drones, Mazes,
Dinosaurs, Trees, Carrots, Sunflowers, Pumpkins, Cactus, Polyculture, Watering,
and Fertilizer). The many remaining enum slots are preserved for old
saves but return `False` without spending resources. `OnUnlockChanged` fires
after a purchased **or restored** level and its side effect apply, letting an
open Research panel and the Code reference refresh from confirmed state rather
than from the earlier inventory-spend event.

An Expand purchase also fails without spending when the configured world-size
limit is already reached.

## Formulas

- **Next-level cost lookup**: `GetCost(type) = CostTable entry where (type, level == NumUnlocked(type) + 1)`,
  or `null` if none exists (maxed / not implemented).
- **Speed side effect**: delegates directly to
  `Drone.ApplySpeedUpgrade(level)` — see
  `design/gdd/drone-control.md`'s formula for the exact decay curve.
- **Tree yield**: `TreePlant.YieldLevel = level + 1` (level 1 → 2×, level 2 → 3×).
- **Carrot yield**: `CarrotPlant.YieldLevel = level`, only applied from
  level 2 onward (level 1 is unlock-only).
- Cost values themselves (e.g. Speed level 6 costing 3 Bone, a rare item)
  are hand-tuned per entry, not formulaic — later tiers deliberately shift
  to rarer/bonus-drop-only items (Bone, Gold, WeirdSubstance) as a natural
  late-game cost gate.

- **Worker level 3**: `1 DroneCore + 5 Gold`; a DroneCore comes only from
  the 50-Cactus Sandbox contract, so the fourth worker requires both the
  sorting and maze loops.
- **Maze scale**: for Maze level `L`, a call consuming `n` WeirdSubstance
  creates side length `n / 2^(L-1)` and one fresh chest pays
  `side_length² * 2^(L-1)` Gold.

## Edge Cases

- **`RestoreLevel` bypasses cost entirely** — used only by `SaveSystem` to
  reapply a previously-purchased level (and its `OnUnlocked` side effects)
  without re-spending resources. It also raises `OnUnlockChanged` so UI that
  initialized before save application cannot retain stale lock state, matching
  the pattern already seen in
  `PlantBase`'s `Restore*()` methods (see
  `design/gdd/plant-entity-system.md`).
- **An unlock with a defined cost table entry but no `OnUnlocked` case**
  (e.g. `UnlockType.Plant`, which has a level-1 cost entry but is not in
  the `ResearchUI` catalog and has no switch case) can theoretically be
  purchased via direct `TryUnlock()` calls but has zero effect and isn't
  reachable through the UI — dead but harmless.
- **Two-line-of-defense unlock gating for plants**: `Drone.DoPlant`
  independently re-checks `IsPlantUnlocked` before every plant action (not
  just at purchase time) — so an unlock's effect is always evaluated live,
  never cached incorrectly if state somehow desyncs.

## Dependencies

- **`InventorySystem`** — every purchase reads `HasEnough`/calls
  `SpendAll`.
- **`Drone`** — Speed unlock directly calls `ApplySpeedUpgrade`; plant
  unlocks are checked by `Drone.DoPlant`'s `IsPlantUnlocked`.
- **`GameManager`** — Expand unlock calls `ExpandWorld()`.
- **`CropDefinition` / `CropCatalog`** (added this session, see
  `design/gdd/plant-entity-system.md`'s Follow-Up) — Trees/Carrots
  unlocks mutate `CropCatalog.Get(type).YieldLevel` directly, replacing
  the previous per-class static `YieldLevel` fields.
- **`ResearchUI`** — the sole UI surface; its `Catalog` array is the
  actual list of what's purchasable-and-visible, which is now the
  authoritative "real" unlock list (narrower than the full `UnlockType`
  enum — see Detailed Rules).
- **`SaveSystem`** — persists unlock levels by `(int)UnlockType` ordinal
  (not by name) — **this is why removing entries from the `UnlockType`
  enum itself is unsafe** (see Follow-Up); only `CostTable`/`Catalog`
  entries can be safely removed without risking save corruption.

## Tuning Knobs

- All costs are hardcoded `ItemStack` lists in `CostTable` — same
  data-driven gap already flagged in
  `design/gdd/plant-entity-system.md`/`level-progression.md`.
- Which `UnlockType` values have a `ResearchUI` catalog row is the
  effective "is this feature live" switch — adding a new unlock requires
  three coordinated additions (enum value already exists in most cases,
  `CostTable` entry, `Catalog` entry, `OnUnlocked` case).

## Acceptance Criteria

- Purchasing an unlock at max-affordable level succeeds, deducts the
  exact cost, and applies the correct side effect immediately.
- Attempting to purchase beyond an unlock's defined max level fails
  (`GetCost` returns `null`, button shows "MAX" per `ResearchUI`).
- Loading a save restores all previously-purchased unlock levels and
  reapplies their side effects (Speed/yield/plant-availability) without
  re-charging resources.
- Removing a `ResearchUI` catalog entry (as done this session for
  Loops/Variables) makes that unlock unpurchasable and invisible without
  affecting any other unlock's saved level.

## Follow-Up / Open Items

- **Completed this session**: `Loops` and `Variables` unlock entries were
  removed from `CostTable` and `ResearchUI`'s `Catalog` — confirmed
  non-functional (purchasing them only logged a message; the scripting
  language has always supported loops/variables unconditionally per
  ADR-0001, so gating never actually existed). The `UnlockType` enum
  values themselves were deliberately left in place to avoid shifting the
  ordinal-based save serialization of every unlock type after them (see
  Dependencies) — they are now permanently inert, not reachable through
  any code path.
- The remaining ~20+ unused `UnlockType` enum values (`Megafarm`, etc.) are
  almost certainly leftover from the
  game's reference inspiration and not part of this project's actual
  scope — flagged here for a future cleanup decision, but **not acted on
  in this session** (out of scope for what was asked; also carries the
  same save-ordinal risk as Loops/Variables did, needing the same careful
  "remove usage, not the enum slot" approach if ever addressed).
- `UnlockType.Plant`'s dead cost-table entry (has a cost, no catalog row,
  no switch case) was left as-is — genuinely harmless, not worth touching
  in this pass.
