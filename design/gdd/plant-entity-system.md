---
status: reverse-documented
source: Assets/Scripts/Plants/PlantBase.cs, Assets/Scripts/Plants/Plants.cs
date: 2026-08-01
verified-by: Nguyen Cong Bang
---

# Plant/Entity System Design

> **Note**: This document was reverse-engineered from the existing implementation
> via `/reverse-document`. It captures current behavior and design intent
> clarified with the user.

## Overview

An abstract `PlantBase` class with 7 concrete subclasses (Grass, Bush,
Tree, Carrot, Sunflower, Pumpkin, Cactus), each overriding growth time,
ground requirements, cost, and harvest yield. This is the exact inheritance
hierarchy `docs/architecture/adr-0001-scripting-interpreter.md` and
`design/gdd/level-progression.md` both reference as the concrete teaching
device for Polymorphism (Level 4) and Inheritance (Level 5) — `measure()`
returning different meanings per subclass (`CactusPlant.Size` vs.
`SunflowerPlant.Petals`) only works because this hierarchy exists.

## Player Fantasy

Each plant type is a distinct "Object with State" — the game's own
`conceptExplain` text for Level 3 says this almost verbatim ("mỗi cây là
một Object có State riêng"). The player doesn't need to think about
inheritance explicitly until Level 5, but every plant already behaves this
way from Level 0 onward — the mechanic quietly teaches the concept before
the curriculum names it.

## Detailed Rules

### Growth is time + water, with a floor and a one-time hook

`Grow(dt, waterLevel)` advances `_elapsed` by `dt * (1 + waterLevel * 2)` —
water triples growth speed at `WaterLevel = 1`. `OnFirstFullyGrown()` fires
exactly once per plant instance, the moment `IsFullyGrown` first becomes
true — used by `PumpkinPlant`-style subclasses for one-time side effects
(see Pumpkin below; note the current `PumpkinPlant` implementation
overrides `Grow()` directly rather than this hook, per a documented bug-fix
comment).

### Ground requirements gate the curriculum's difficulty curve

Grass/Bush/Tree grow on **either** Grassland or Soil (free, no cost).
Carrot/Sunflower/Pumpkin/Cactus require **Soil only**, and each has a real
item cost (paid from Inventory). This is why tilling becomes necessary
starting at Level 3 — the ground-type gate is a deliberate difficulty
ramp, not an arbitrary restriction (see `design/gdd/grid-tile-system.md`).

### Per-plant special mechanics (each one is a deliberate variation, not a bug)

| Plant | Special mechanic |
|---|---|
| **Sunflower** | Receives a fixed `Petals` value from 7 to 15 at planting, measurable before maturity. In a field of at least 10 Sunflowers, harvesting a mature largest-Petal flower returns 8 Power; a smaller choice suppresses the next flower's bonus. Power automatically doubles Drone action speed for 30 timed actions each. See `design/gdd/sunflower-power-system.md`. |
| **Pumpkin** | 20% chance to become `IsDead` at the moment it finishes growing (rolled once via `_deathChecked`). A dead pumpkin is not harvestable and blocks a mega-farm square, but `plant(Entities.Pumpkin)` replaces it in place. Harvesting a complete living square pays `n³` through 5×5 and `6n²` afterward. See `design/gdd/pumpkin-megafarm-system.md`. |
| **Cactus** | `Size` is randomized **once, at planting** (`Random.Range(0, 10)` → 0-9), independent of growth time or water. Size is a sorting key, not its individual payout: a mature, sorted connected region chain-harvests for `region_count² × YieldLevel` Cactus. An unsorted Cactus still harvests alone for 1. See `design/gdd/cactus-sorting-system.md`. |
| **Grass / Bush / Tree / Carrot** | Each individual plant has a companion preference for a different ordinary crop at a tile within three cardinal moves. A matching target pays a 5x lucky yield before Research, then `5 × 2^PolycultureLevel`; the target need not be mature. See `design/gdd/polyculture-system.md`. |

### Rare bonus drops enrich the crop economy

Tree retains its 5% chance of bonus Bone. The Dinosaur Hat is the deliberate
quadratic Bone loop, while Water and Fertilizer no longer come
from crop drops: their Research levels deliver predictable timed tanks, and
Fertilizer converts a crop's primary yield into WeirdSubstance. Sunflower has
no random secondary drop: its field-ranking Power reward is implemented
separately. Gold comes from a solved Maze rather than an unrelated Cactus
bonus, so the advanced navigation and sorting loops have distinct rewards.

### `PlantFactory` is the single creation point

`PlantFactory.Create(EntityType)` is the only place a concrete `PlantBase`
subclass gets instantiated — used both by `GridManager.PlantAt()` (normal
planting) and implicitly by `GridManager`'s wild-grass auto-spawn (see
`design/gdd/grid-tile-system.md`).

## Formulas

- **Growth rate**: `_elapsed += dt * (1 + waterLevel * 4)` — at
  `waterLevel = 0`, growth is `1×` real time; at `waterLevel = 1` (max),
  growth is `5×` real time.
- **Fertilizer effect**: `_elapsed += min(2 * (1 + waterLevel * 4),
  remainingGrowth)` and a fertilized crop converts half of its primary harvest
  to WeirdSubstance. See `design/gdd/water-fertilizer-system.md`.
- **MaxGrowTime per plant** (seconds, unmodified by water): Grass `0.5`,
  Pumpkin `2`, Cactus `1`, Sunflower `5`, Tree `7`, Carrot `6`, Bush `4`.
- **Sunflower Petals**: `Random.Range(7, 16)` at planting; fixed thereafter.
- **Sunflower Power yield**: `8` when the field has at least ten Sunflowers,
  the harvested mature flower has maximal Petals, and the one-harvest lockout
  is clear; otherwise `1`.
- **Pumpkin death roll**: `IsDead = (Random.value < 0.2)`, rolled once at
  first full growth.
- **Pumpkin mega-farm yield**: for the largest complete living `n×n` square
  containing the harvested Pumpkin, `n³ × YieldLevel` when `n <= 5`; otherwise
  `6n² × YieldLevel`.
- **Cactus yield**: `connected_sorted_count² × YieldLevel`; a solitary or
  unsorted harvest has count 1. `Size = Random.Range(0, 10)` is fixed at
  planting and only decides sorted order.
- **Bonus drop chances**: Tree→Bone `5%`. Water and Fertilizer use their
  timed Research supplies; Sunflower follows its field-wide Power rule.

## Edge Cases

- **A dead Pumpkin is visually distinct** (see
  `design/gdd/grid-tile-system.md`'s dedicated `C_DEAD` tile color), cannot
  be harvested, and prevents a mega-farm square from completing. Planting a
  new Pumpkin in that exact tile replaces it without clearing healthy tiles.
- **`ElapsedTime` setter clamps to `[0, MaxGrowTime * 2]`**, not
  `[0, MaxGrowTime]`, preserving a loaded fully-grown plant even when its
  saved elapsed time is slightly past its normal maturity cap.
- **Sunflower/Pumpkin/Cactus each have a dedicated `Restore*()` method**
  (`RestorePetals`, `RestoreDead`, `RestoreSize`) used by `SaveSystem` —
  these bypass the normal random-roll/accumulation logic entirely, since a
  loaded save must reproduce exact prior state, not re-roll it.
- **`CanGrowOn` is checked at plant-time only** — nothing re-validates it
  later, so changing a tile's `GroundType` after planting (not currently
  possible in code, since `Till` only applies to empty-of-plant checks
  indirectly) is not a case the system needs to handle today.

## Dependencies

- **`GridManager`** — `PlantAt`/`HarvestAt` are the sole callers of
  `PlantFactory.Create()` and `plant.Harvest()`; growth ticking happens in
  `GridManager.Update()`, not internally driven by `PlantBase` itself. See
  `design/gdd/grid-tile-system.md`.
- **`InventorySystem`** — `GetCost()` values are checked/spent by `Drone`
  before planting; `Harvest()` drops are added to inventory by `Drone`. See
  `design/gdd/inventory-economy.md`.
- **`ScriptingEngine`** — `measure()` reads `CactusPlant.Size` /
  `SunflowerPlant.Petals` directly via type-checking (`as CactusPlant`),
  the concrete mechanism behind the Inheritance/Polymorphism curriculum
  levels. See `design/gdd/scripting-engine.md`.
- **`PlantVisualizer`** — reads `GrowProgress`, `Petals`, `Size`, `IsDead`
  to drive the 3D representation; this is the system
  `design/art/art-bible.md`'s flagged draw-call performance issue targets
  (see the spawned follow-up task for `PlantVisualizer.cs`).
- **`SaveSystem`** — persists `ElapsedTime` plus the three subclass-specific
  `Restore*()` states.

## Tuning Knobs

- All `MaxGrowTime`, cost `ItemStack` lists, yield amounts, and bonus-drop
  probabilities are hardcoded per-subclass in `Plants.cs`, not
  externalized to a data file — flagged against the project's own coding
  standard ("gameplay values must be data-driven"), consistent with the
  same gap already noted in `design/gdd/level-progression.md` for level
  objective text.
- `YieldLevel` on Grass/Tree/Pumpkin/Cactus is a `static int` (shared
  across all instances of that plant type) — implies a planned
  yield-upgrade mechanic (Research tier increasing yield globally) rather
  than per-instance variation; confirmed consistent with
  `ResearchUI.cs`'s existing "Tăng năng suất" (increase yield) catalog
  entries for Trees/Carrots/Sunflowers/Pumpkins/Cactus.
- Water's growth multiplier (`1 + waterLevel * 2`) and Fertilizer's skip
  amount (`2f`) are both hardcoded constants.

## Acceptance Criteria

- Each plant type grows to full maturity in exactly its documented
  `MaxGrowTime` under zero water, faster under nonzero water per the
  formula.
- Planting any Soil-only plant type on Grassland fails (enforced by
  `CanGrowOn`, checked in `GridManager.PlantAt`).
- Harvesting a fully-grown plant of any type yields items matching its
  `Harvest()` implementation, including the documented bonus-drop chance
  where applicable.
- A dead Pumpkin is not harvestable, but `plant(Pumpkin)` replaces it without
  clearing adjacent live Pumpkins.
- A full live 3×3 Pumpkin square yields 27 and a full live 6×6 square yields
  216, while harvesting removes exactly the selected completed square.
- Loading a save restores Sunflower/Pumpkin/Cactus's special state exactly
  (Petals count, dead flag, Size) without re-rolling any randomness.

## Follow-Up / Open Items

- **Addressed this session (Farm Sandbox planning pass)**: Grass, Bush,
  Tree, and Carrot were refactored from individual `PlantBase` subclasses
  into a single data-driven `GenericPlant` reading from `CropDefinition`
  entries in a new `CropCatalog` (`Assets/Scripts/Plants/CropDefinition.cs`).
  Sunflower/Pumpkin/Cactus keep dedicated subclasses (Petals/IsDead/Size
  are genuinely per-instance special mechanics) but now also pull their
  shared fields (`MaxGrowTime`, `CanGrowOn`, `GetCost`) from the same
  catalog instead of duplicating hardcoded values. Adding a new crop
  *without* a special mechanic no longer requires a new C# class — this
  was done to support an upcoming continuous-play "Farm Sandbox" loop
  (unlocked after finishing the 7-level curriculum) that needs to grow
  its crop variety over time without a growing pile of near-identical
  subclasses. Growth-time/cost/yield *values* themselves are still
  hardcoded in `CropCatalog`'s initializer, not externalized to a data
  file — the remaining, smaller half of the original data-driven gap.
- Cactus's planting-time random Size is intentionally an algorithmic sorting
  key, not a harvest-yield gamble. The explicit swap and chain-harvest loop
  is documented in `design/gdd/cactus-sorting-system.md`.
