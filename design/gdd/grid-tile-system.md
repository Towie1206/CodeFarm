---
status: reverse-documented
source: Assets/Scripts/Grid/GridManager.cs, Assets/Scripts/Grid/GridTile.cs
date: 2026-08-01
verified-by: Nguyen Cong Bang
---

# Grid & Tile System Design

> **Note**: This document was reverse-engineered from the existing implementation
> via `/reverse-document`. It captures current behavior and design intent
> clarified with the user.

## Overview

The Grid & Tile System is the spatial foundation of CodeFarm: a square grid
of `GridTile`s that stores ground type, planted entity, and water level per
tile, and renders that state as tile color in real time. It is a Foundation
system per `design/gdd/systems-index.md` — the Drone, Plant/Entity system,
and Level progression all depend on it existing first.

## Player Fantasy

The grid itself has no fantasy of its own — it's the "world" the
programmer-farmer fantasy plays out on. Its job is to make the farm's
current state legible at a glance (ground type, growth progress, harvest
readiness) so the player can read the consequences of their script without
needing to inspect individual tiles.

## Detailed Rules

### Tile state

Each `GridTile` holds:
- `GroundType` (`Grassland` or `Soil`) — determines what can be planted
- `Plant` (a `PlantBase` or `null`)
- `WaterLevel` (0–1, clamped)

### Tilling is one-directional

`TillToSoil(x, y)` converts `Grassland → Soil` only; it does nothing if the
tile is already `Soil`. This was an explicit fix — an earlier two-way
`Till()` toggle (still present in code for compatibility, but not the path
used by `Drone.DoTill()`) meant a script calling till repeatedly could
accidentally un-till a tile.

### Ground type gates which plants can grow where

`PlantAt()` checks `plant.CanGrowOn(groundType)` before allowing planting.
Confirmed from `Plants.cs`: Grass/Bush/Tree can grow on Grassland;
Carrot/Sunflower/Pumpkin/Cactus require `Soil`. This makes tilling a real
prerequisite step for the game's later-curriculum crops, not just flavor —
it's why Level 3's `defaultCode` explicitly checks `get_ground_type() ==
Grassland: till()` before planting Carrot.

### Wild grass regrowth (confirmed intentional — pacing/ambient design)

Every frame, any empty `Grassland` tile has a `0.003 * dt` chance to
spontaneously grow a `Grass` plant with no player action. Confirmed intent:
this guarantees the base resource (Hay) is never fully cut off even if a
player's script fails to replant — the farm has quiet, ambient life of its
own, and a broken script can't permanently soft-lock resource income.

### Water (active growth multiplier and replenishing resource)

`WaterLevel` decays exponentially at 1% of its current value per second and
increases through `AddWater()` (default `+0.25`). Once Watering Research is
unlocked, the farm receives one Water tank every 10 seconds at level 1; each
additional level doubles that delivery. `use_item(Items.Water)` spends one
tank to add `0.25` water to the Drone's current tile.

Water is now load-bearing: `PlantBase.Grow(dt, waterLevel)` multiplies growth
speed linearly from 1× at dry soil to 5× at full water. It is never consumed
by a plant, so a good watering layout improves every crop already on that
tile rather than merely servicing a single harvest.

### Grid resizing only grows, never shrinks

`Resize(newSize)` preserves existing tiles at their old positions and pads
new tiles as empty `Grassland`; called by `LevelManager` when a level's
`worldSize` exceeds the current grid (see `design/gdd/level-progression.md`
for the 3→3→3→4→4→5→6 progression). There is no code path that shrinks the
grid mid-game.

Sandbox begins at 3×3. Each purchased `Expand` Research level grows it by
one row and one column, preserving all existing tile state. The Sandbox
limit is configured on `GameManager` (20×20 by default), rather than being
hard-coded to the campaign's old 8×8 ceiling. This gives automation scripts
a continuing spatial reason to be generalized and optimized.

### Tile color is the primary state-readout (functional, not decorative)

Tile color communicates, in priority order: ground type (checkerboard
Grassland vs. Soil, two-tone to distinguish adjacent tiles), growth
progress (lerped from ground color to a plant-specific "ready" color as
`GrowProgress` advances), and harvest-readiness (full-saturation "ready"
color, checkerboard suppressed so ready tiles visually pop). A dead pumpkin
(`PumpkinPlant.IsDead`) overrides all of this with a dedicated dark
brown-black.

## Formulas

- **Wild grass spawn chance per tile per frame**: `P = 0.003 * dt` (i.e.,
  ~0.3% per second, per empty Grassland tile).
- **Water decay**: `WaterLevel(t + dt) = WaterLevel(t) * 0.99^dt`, clamped
  to `[0, 1]`.
- **Water gain**: `WaterLevel = clamp01(WaterLevel + amount)`, default
  `amount = 0.25` per `WaterAt()` call.
- **Tile color while growing**: `Color.Lerp(groundColor, readyColor(entityType), plant.GrowProgress)`.
- **Color refresh rate**: tile colors are recomputed for the whole grid
  every `0.08s` (`_colorTick` accumulator in `Update()`), not every frame —
  a deliberate throttle, not per-tile dirty tracking.

## Edge Cases

- **Resize preserves existing tile data**: growing the grid (e.g. 3×3 → 4×4)
  keeps all previously-placed plants and ground types at their original
  coordinates; only the newly-added tiles start as empty Grassland.
- **Sandbox seed preserves progression but not the campaign board**: its
  first save receives inventory and Research from the campaign, resets the
  drone to `(0,0)`, and starts with a clean grid sized `3 + Expand level`.
- **Dead pumpkin visually overrides growth/ready state**: a fully-grown dead
  pumpkin shows the dead-brown color, is not harvestable, and blocks a
  Pumpkin mega-farm until `plant(Pumpkin)` replaces that tile.
- **Wild grass can spawn on any empty Grassland tile, including ones far
  from where the Drone currently is** — it is not restricted to
  Drone-adjacent tiles, since the roll happens per-tile in a full grid
  scan every frame.
- **`SpawnPlantVisualPublic()` exists solely for `SaveSystem`**: loading a
  save assigns `tile.Plant` directly (bypassing `PlantAt()`), so a separate
  public method is needed to also spawn the 3D visual — otherwise a loaded
  save would show correct tile color/logic but no visible plant mesh.

## Dependencies

- **`PlantBase` / `Plants.cs`** — `PlantAt()`, `HarvestAt()`, and tile
  coloring all depend on `PlantBase`'s `CanGrowOn`, `GrowProgress`,
  `IsFullyGrown`, `EntityType`, and `Harvest()`. See
  `design/gdd/systems-index.md`'s note that Plant/Entity System is next in
  the backfill order after this document.
- **`PlantVisualizer`** — `SpawnPlantVisual`/`DestroyPlantVisual`/
  `UpdateVisual` calls create and update the 3D representation of planted
  entities as children of the tile GameObject. This is also the system
  targeted by `design/art/art-bible.md`'s flagged draw-call performance
  issue (grass/carrot spawning many primitives per tile) — any fix there
  must preserve this parent/child tile-attachment contract.
- **`Drone`** — `Drone.DoTill()`/plant/harvest commands call directly into
  `TillToSoil`, `PlantAt`, `HarvestAt`, `WaterAt`. Not an event-based
  relationship; direct method calls.
- **`LevelManager`** — calls `Initialize()`/`Resize()`/`Clear()` on level
  load, driven by `LevelDef.worldSize`.
- **`SaveSystem`** — reads/writes tile state and calls
  `SpawnPlantVisualPublic()` to restore visuals on load (see Edge Cases).
- **`design/art/art-bible.md` Section 4 (Color System)** — **not yet
  reconciled**: this system's current tile/ready colors (bright neon
  greens, oranges, checkerboard tones) predate the Art Bible and do not
  use its reserved palette. This is expected drift, not a bug — Art Bible
  Sections 5-9 implementation (flagged as L-effort in the systems index)
  is where this gets reconciled, not this document.

## Tuning Knobs

- Wild grass spawn probability constant (`0.003`) — currently hardcoded in
  `GridManager.Update()`, not exposed as a per-level or global config value.
- Water decay multiplier (`0.99` per second) and default water-add amount
  (`0.25`) — hardcoded, not currently tunable per plant type or level.
- Color refresh throttle (`0.08s`) — hardcoded; affects how quickly tile
  color visibly catches up to state changes.
- `GameManager.maxWorldSize` — the maximum square size reachable through
  Sandbox Expand Research (default 20).
- All tile/ready colors — hardcoded `Color` constants in `GridManager`, not
  externalized to data. Flagged for future reconciliation against the Art
  Bible's reserved color system (see Dependencies).

## Acceptance Criteria

- A `Grassland` tile converts to `Soil` when tilled, and tilling an already-
  `Soil` tile via `TillToSoil` is a no-op (does not toggle back).
- Attempting to plant an entity that cannot grow on the tile's current
  `GroundType` (e.g. Carrot on untilled Grassland) fails and does not
  consume the planting action.
- An empty `Grassland` tile can spontaneously grow Grass over time with no
  player input, at the documented probability.
- Resizing the grid to a larger size preserves all existing tile data at
  their original coordinates.
- Tile color visibly and correctly reflects ground type, growth progress,
  and harvest-readiness, refreshed at least every `0.08s`.
- Loading a save restores both tile logical state and the 3D plant visual
  for every previously-planted tile.

## Follow-Up / Open Items

- Reconcile `GridManager`'s hardcoded tile/ready colors against
  `design/art/art-bible.md` Section 4's reserved palette once Art Bible
  implementation (systems-index Full Vision item, L-effort) begins.
- Consider whether the water mechanic should be developed into a real
  strategic layer or left as-is; not a blocking decision, just an open
  design question for a future level/balance pass.
- The draw-call performance issue already flagged for `PlantVisualizer`
  (see `design/art/art-bible.md` Section 8 and the spawned follow-up task)
  is adjacent to this system's `SpawnPlantVisual`/tile-parenting contract —
  worth cross-checking when that fix is implemented.
