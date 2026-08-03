---
status: reverse-documented
source: Assets/Scripts/Drone/Drone.cs
date: 2026-08-01
verified-by: Nguyen Cong Bang
---

# Drone Control Design

> **Note**: This document was reverse-engineered from the existing implementation
> via `/reverse-document`. It captures current behavior and design intent
> clarified with the user.

## Overview

`Drone` is the single on-screen actor the player's script controls — every
script builtin action (`move`, `harvest`, `plant`, `till`, `use_item`,
`swap`, `clear`) and query (`can_harvest`, `get_pos_x`, `measure`, etc.) is a method
on this class. It has no manual/direct input path; it only ever acts
because a script told it to (Pillar 3, "watch, don't drive").

## Player Fantasy

The Drone is the physical embodiment of the player's code — its tweened
movement, rotor spin, and nose-orientation-follows-heading are all there so
the player has something satisfying to *watch* execute their logic, not
something to *operate*.

## Detailed Rules

### Sandbox worker drones run explicit independent assignments

Campaign lessons use the original Drone #1 only. In post-curriculum Sandbox,
three `Workers` Research tiers raise total capacity from `1` to `4`.
Research opens a worker slot but does not create a duplicate on its own:
`spawn_drone(worker)` assigns a named top-level function to an idle worker,
creating its clean visual only the first time that slot is used.

```python
def worker():
    while True:
        if can_harvest():
            harvest()
        move(North)

spawn_drone(worker)  # Drone #2 receives an independent interpreter
worker()             # Drone #1 may work too
```

Every worker has a separate interpreter environment, so variables, lists, and
dictionaries cannot leak between drones. The grid, inventory, Research, and
farm stats are intentionally shared. Actions are atomic at execution: two
drones may inspect one ready crop, but only the first harvest changes it.
Use `get_drone_id()` to partition work and `num_drones()` to inspect active
physical drones.

Run/Stop is one session: Stop halts all worker coroutines, and a worker error
stops the whole session with its Drone number in the log. Physical workers and
their positions persist; running scripts deliberately do not survive restart.

### Movement wraps around the world edge (confirmed intentional — for now)

Moving off any edge of the grid wraps to the opposite side (`((rawX % ws) +
ws) % ws`), with a distinct edge-wrap sound cue. `CanMove(dir)` always
returns `true` — there is currently no invalid direction. Confirmed intent:
this removes the need for scripts to handle "stuck at the edge" logic, keeping
the curriculum's focus on the CS concept being taught rather than boundary
handling.

**Confirmed forward-looking exception**: the project owner intends to build
maze-style levels in the future, which will need real boundaries (movement
that can be blocked, not wrapped). This system's wrap-around is not meant to
be a permanent, universal rule — see Tuning Knobs and Follow-Up.

### Planting is gated by unlock status, cost, and grid validity — and fails silently today

`DoPlant()` checks, in order: (1) is this entity type unlocked
(`IsPlantUnlocked`) — Grass/Bush/Tree are always available, Carrot/
Sunflower/Pumpkin/Cactus require their Research unlock; (2) can the
Inventory afford `PlantBase.GetCost()`; (3) does `GridManager.PlantAt`
succeed (ground-type compatibility, tile not already occupied). **All
three failure paths only `Debug.Log()`** — no player-visible feedback (no
log-box message, no in-game text) when a `plant()` call silently does
nothing but still consume the action's time. See Edge Cases — this is the
same class of problem the project already fixed once for `print()`.

### `use_item` currently supports 3 of 11 item types

`Water` adds `0.25` to tile `WaterLevel` after Watering Research; `Fertilizer`
calls `plant.ApplyFertilizer(2f, waterLevel)` after Fertilizer Research; and
`WeirdSubstance` creates an n-by-n Maze from a mature Bush when supplied as
`use_item(Items.WeirdSubstance, n)` after Mazes Research; the same amount on
a Treasure reuses its maze. `Power` is automatically consumed by
timed actions (see below), never a direct `use_item()` input. The remaining
values (Hay, Wood, Carrot, Pumpkin, Gold, Cactus, Bone) are output-only or
Research costs.

### Speed research directly scales every action

`ApplySpeedUpgrade(level)` sets `actionDuration = max(0.02, 0.2 * 0.8^(level-1))`
— every script action (move, harvest, plant, till, use_item, swap, clear) takes
this long. This is the sole mechanical effect of the Speed unlock tier.

### Sunflower Power automatically doubles throughput

Power is never activated with `use_item()`. As long as shared inventory has
at least one `Items.Power`, a Drone begins every timed action at twice its
normal speed: effective duration is `actionDuration / 2`. The 30th powered
action still receives that speed-up and then spends one Power. A multi-Drone
farm keeps an independent 30-action counter per Drone while spending from the
same inventory, so adding workers improves throughput but burns Power faster.

Timed actions are `move`, `harvest`, `plant`, `till`, `use_item`, `swap`, and
`clear`; queries and ordinary interpreter statements do not consume Power.
The Sandbox Farm Stats panel reports active Power as a concise 2x-speed cue.
See `design/gdd/sunflower-power-system.md`.

`trade(Items.DroneCore)` is intentionally outside the timed-action list. It
is an instant inventory contract rather than a Drone action, so it has no
movement or animation, consumes no Power, and does not add farm-output
statistics. See `design/gdd/trade-cost-system.md`.

### Cactus research teaches in-place sorting

`swap(dir)` is available after Cactus Research and exchanges the plant objects
in the current tile and a directly adjacent tile. It deliberately does not
wrap at an edge, so `measure(West)` at `x == 0` returns `None` and an attempted
edge swap is a harmless timed action. `measure()` remains polymorphic
(Cactus Size or Sunflower Petals); `measure(dir)` extends that read to one
neighbour.

When harvesting a mature Cactus, the Grid collects every connected mature
Cactus that is itself sorted: North/East neighbours must be greater than or
equal to it, South/West neighbours must be smaller than or equal to it. The
yield is the number of collected Cacti squared. This makes a sorting
algorithm materially better than harvesting at random; see
`design/gdd/cactus-sorting-system.md`.

### `clear()` is a destructive, whole-farm debug/sandbox command (confirmed)

`DoClear()` calls `GameManager.Instance.ClearFarm()` — confirmed to wipe
the **entire farm**, not the Drone's current tile. Confirmed intent: this
is a debug/sandbox utility, not part of the graded curriculum — it does not
appear in any level's `defaultCode`, and a script that called it inside a
`while True:` loop in a real level would be actively destructive to the
player's own progress.

## Formulas

- **Movement wrap**: `newPos = ((pos + offset) mod worldSize + worldSize) mod worldSize`
  per axis — always succeeds, never blocked (see Detailed Rules for the
  planned exception).
- **Action duration (Speed research)**: `actionDuration = max(0.02, 0.2 × 0.8^(level−1))`
  seconds. Level 1 = 0.2s, Level 2 = 0.16s, Level 3 = 0.128s, approaching
  but never reaching the 0.02s floor.
- **Power duration**: `effectiveDuration = actionDuration × 0.5` while at
  least one Power is available. One Power pays for 30 timed actions per
  Drone; the action that makes the count 30 remains powered.
- **Fertilizer effect**: `ApplyFertilizer(2f, waterLevel)` advances by two
  base seconds at the current water multiplier, without drying the ground;
  the resulting crop converts 50% primary yield to WeirdSubstance.
- **Water-from-use_item**: `+0.25` per tank. Both usable resources arrive from
  their timed Research supplies; see `design/gdd/water-fertilizer-system.md`.

## Edge Cases

- **Silent plant-failure feedback gap**: unlock-gated, unaffordable, or
  invalid-tile plant attempts all fail with only a `Debug.Log()` (Unity
  Editor only — not visible in a built game, per the exact reasoning
  already documented in `GameUI.cs`'s own comments about why `print()` was
  moved off `Debug.Log`). **Flagged as a real, confirmed gap**, not just a
  hypothesis — a player in a shipped build gets zero feedback when
  `plant()` does nothing.
- **`clear()` inside a loop is self-destructive** — nothing in the
  interpreter or this system prevents a buggy script from calling `clear()`
  repeatedly; the safety valve (see `design/gdd/scripting-engine.md`)
  treats `clear()` as a valid game action that resets the no-progress
  counter, so a `while True: clear()` loop would run forever, silently
  wiping the farm every `actionDuration` seconds.
- **`Measure()` returns `None` for any plant that isn't Cactus or Sunflower**
  — including an empty tile or a direction beyond the farm edge. This is a
  clear non-measurable signal and avoids confusing it with a valid number.
- **Rotor animation runs regardless of script state** — even when no
  script is running or the Drone is idle, the rotor group spins
  continuously (`Update()`), which is the sole current "alive" visual cue;
  no other idle/executing/error visual states exist yet, matching
  `design/art/art-bible.md` Section 5.3's noted gap (Drone state currently
  has no Cyan-light behavior implemented, only constant rotor spin).

## Dependencies

- **`GridManager`** — every action reads/writes tile state through it (see
  `design/gdd/grid-tile-system.md`).
- **`InventorySystem`** — harvest yields added, plant/use_item costs spent.
- **`UnlockSystem`** (via `GameManager.Instance.unlocks`) — gates which
  plant types can be planted and provides `NumUnlocked()` for scripts.
- **`ScriptingEngine`** — every method in this class is the direct
  implementation behind a scripting builtin (see
  `design/gdd/scripting-engine.md`'s builtin vocabulary table — this file
  is where each of those verbs actually executes).
- **`DroneVisualizer`** — builds the 3D body/rotor/nose at `Initialize()`;
  this is the system `design/art/art-bible.md` Sections 5-6 will govern
  once implemented (the "Drone gains a module per concept" direction is
  not yet reflected in `DroneVisualizer`'s current single static build).
- **`SoundManager`** — harvest/plant/edge-wrap sound cues.
- **`LevelManager`** — `NotifyHarvest()` direct call on every successful
  harvest, driving `HarvestCount`/`PlantTypes` objectives.

## Tuning Knobs

- `actionDuration` base value (`0.2f`) and the Speed-upgrade decay curve
  (`0.8` multiplier, `0.02` floor) — hardcoded in this class.
- **Movement wrap-around is currently a hardcoded, universal rule with no
  per-level toggle.** Per the project owner's confirmed future plan (maze
  levels needing real boundaries), this needs to become a per-level or
  per-`LevelDef` configurable behavior rather than an assumption baked into
  `DoMove`/`CanMove` — flagged as a real upcoming tuning knob, not
  currently implemented as one.
- `use_item`'s 2-item switch (Water, Fertilizer) is a hardcoded list, not
  data-driven — adding a new usable item requires a code change here.

## Acceptance Criteria

- Moving in any direction from any tile always succeeds today (no blocked
  movement exists) — this criterion is explicitly expected to change once
  maze-level support is added (see Tuning Knobs).
- Planting an unlocked, affordable entity on a valid tile succeeds, spends
  the correct cost, and triggers the plant/harvest visual and sound.
- Speed research level N produces `actionDuration = max(0.02, 0.2 × 0.8^(N−1))`
  applied uniformly to all subsequent actions.
- One Power halves the effective duration of exactly 30 timed actions on a
  Drone, then deducts one Power; a Drone with no Power immediately returns to
  its normal Speed-research duration.
- `clear()` removes all plants/tile state across the entire farm, not just
  the Drone's current tile.
- With Workers Research level N, Sandbox allows exactly `1 + N` persistent
  Drones. `spawn_drone(top_level_function)` starts one idle worker and
  returns `False` once capacity is full.

## Follow-Up / Open Items

- **Confirmed near-term product need**: make wrap-around a per-level
  setting so future maze levels can disable it — this is the single most
  concrete, already-decided follow-up in this document, not a speculative
  one.
- Fix the silent plant-failure feedback gap (unlock/cost/tile-validity
  failures) to surface via the log box, matching how `print()` and
  runtime errors already do — recommended before this becomes a confusing
  moment for a real learner.
- **Completed this session**: `Measure()` now returns `None`, rather than the
  ambiguous `-1` sentinel, for non-measurable plants and out-of-bounds
  directional reads. The same work added `measure(dir)` and `swap(dir)` for
  the Cactus sorting loop.
- `DroneVisualizer`'s current single static build needs to become the
  7-stage modular system per `design/art/art-bible.md` Sections 3 and 5 —
  already tracked in that document's implementation TODOs, cross-referenced
  here for discoverability from the gameplay side.
