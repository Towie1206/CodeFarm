---
status: reverse-documented
source: Assets/Scripts/Scripting/ (ScriptLexer, ScriptParser, ScriptAST, ScriptInterpreter, ScriptingEngine)
date: 2026-08-01
verified-by: Nguyen Cong Bang
---

# Scripting Engine Design

> **Note**: This document was reverse-engineered from the existing implementation
> via `/reverse-document`. It covers player-facing mechanics — what players can
> write and what it means for gameplay. For the technical implementation
> (interpreter architecture, coroutine model, safety-valve tuning), see
> `docs/architecture/adr-0001-scripting-interpreter.md`, which this GDD
> cross-links against per that ADR's own follow-up recommendation.

## Overview

The Scripting Engine is the core interaction surface of CodeFarm: players
write a Python-like script in the code editor, and it directly controls the
Drone. This is not a minigame or a side mechanic — per
`design/gdd/game-concept.md`'s Pillar 2 ("real code, not blocks"), this
system *is* the game's primary verb.

## Player Fantasy

Directly inherited from the core fantasy: the player writes logic once, and
watches it run — the satisfaction is in the code being *correct*, not in
manual execution. Every language feature exists to serve that: real
variables, real control flow, real functions, escalating exactly with the
level curriculum (Sequence → Loop → Function → Variable → Polymorphism →
Inheritance → OOP Design).

## Detailed Rules

### Supported syntax (Python-like subset)

Variables, `if`/`elif`/`else`, `while`, `for x in range(...)`, `def`
(functions with `return`), `break`/`continue`/`pass`, arithmetic/
comparison/boolean operators, lists, attribute access (`Items.Hay`),
indexing. Significant indentation (not braces), matching the pedagogical
choice of Python-style syntax for a learner audience — confirmed
deliberate in ADR-0001, not incidental.

### The builtin vocabulary is the whole game

There is a fixed, curated set of functions players can call — this is
intentional scope (ADR-0001), not a placeholder API:

**Game actions** (animate over multiple frames, only fully work as
statement-position calls — see Edge Cases):
`move(dir)`, `harvest()`, `plant(entity)`, `till()`, `use_item(item, n=1)`, `swap(dir)`, `clear()`

**Queries** (instant, safe anywhere including inside `if`/expressions):
`can_harvest()`, `can_move(dir)`, `get_entity_type()`, `get_ground_type()`,
`get_pos_x()`/`get_pos_y()`, `get_world_size()`, `get_water()`,
`num_items(item)`, `num_unlocked(unlock)`, `measure(dir=None)`, plus general-purpose
`range()`, `len()`, `min()`, `max()`, `abs()`, `print()`/`quick_print()`. After
Costs Research, `get_cost(target, level=None)` is also an instant query; it
returns a fresh dictionary keyed by `Items.*`, or `None` when no cost exists.

**Automation progression** (instant and returns a boolean):
`unlock(Unlocks.X)` attempts to buy the next level of one live Research
feature with the current inventory. It returns `True` only if the purchase
was made and the Research effect was applied; it returns `False` when the
feature is maxed, unaffordable, or not a live feature. This lets a long-lived
farm script direct its own earned output back into progression.

**Sandbox worker API**: `spawn_drone(worker)` starts the named top-level
`worker` function on an idle unlocked Drone and returns a boolean. Each worker
gets a separate interpreter environment but shares the farm/inventory. The
queries `get_drone_id()` (stable, zero-based) and `num_drones()` let code
partition its work. Run/Stop remains one session across the primary and all
workers; a worker error stops the session.

**Maze API**: after Sandbox `Unlocks.Mazes`, call
`use_item(Items.WeirdSubstance, n)` while standing on a mature Bush to create
an `n / 2^(maze_level-1)` square maze. While it is active, `can_move(dir)`
reports walls and boundaries, movement no longer wraps, and
`get_entity_type()` reports `Entities.Hedge` or `Entities.Treasure`. On the
chest, `measure()` returns `[next_x, next_y]` for an optional same-cost reuse;
reuse adds another full maze reward and may open a loop. See
`design/gdd/maze-treasure-system.md`.

**Dinosaur Hat API**: after `Unlocks.Dinosaurs`, use
`change_hat(Hats.DinosaurHat)` on an empty tile with a Pumpkin. The current
Apple is `Entities.Apple`, and `measure()` there returns its next `[x, y]`
location. `can_move(dir)` includes the tail's Snake collision rule; finish the
lab with `change_hat(Hats.None)` to collect `tail_length²` Bone. See
`design/gdd/dinosaur-hat-system.md`.

**Sunflower API**: `measure()` on a Sunflower returns its fixed Petal count
(7–15), including before maturity. With at least ten Sunflowers in the farm,
harvesting a mature flower tied for the largest Petal count pays 8 Power;
harvesting a smaller flower locks that bonus for the next Sunflower harvest.
See `design/gdd/sunflower-power-system.md`.

**Cactus API**: after `Unlocks.Cactus`, a mature Cactus has a hidden integer
size from 0 to 9. `measure()` reads the current tile and `measure(dir)` reads
the directly adjacent tile; a missing/non-measurable neighbour returns `None`
(it never wraps around a farm edge). `swap(dir)` exchanges the plant objects
on the current and adjacent tile. Once every connected Cactus has no smaller
North/East neighbour and no larger South/West neighbour, one `harvest()`
chain-harvests that sorted region for `region_size ** 2` Cactus. See
`design/gdd/cactus-sorting-system.md`.

**Dead Pumpkin state**: a Pumpkin that fails its maturity roll is exposed as
`Entities.DeadPumpkin` through `get_entity_type()`. It cannot be harvested;
use `plant(Entities.Pumpkin)` on that tile to replace it and repair a square
or a campaign Cactus supply column.

**Polyculture API**: after `Unlocks.Polyculture`, `get_companion()` returns
`[Entities.Type, x, y]` for Grass, Bush, Tree, or Carrot beneath the Drone.
It returns `None` before that Research, or if the current tile has no eligible
plant. The requested crop only needs to occupy its target tile; it need not be
mature. See `design/gdd/polyculture-system.md`.

**Water/Fertilizer API**: after the matching Research, use
`use_item(Items.Water)` to spend one tank and add `0.25` water to the current
tile, or `use_item(Items.Fertilizer)` while standing on a plant to apply its
one-time growth boost. Fertilizing converts half of the later harvest's
primary crop yield into WeirdSubstance. Water and Fertilizer tanks replenish
automatically every ten seconds, with each Research level doubling delivery.
See `design/gdd/water-fertilizer-system.md`.

**Economy contract API**: `trade(Items.DroneCore)` is a synchronous,
Sandbox-only contract. It atomically exchanges exactly 50 Cactus for one
DroneCore and returns `True` only when the inventory can afford it. It is
deliberately neither a timed Drone action nor a farm harvest: it consumes no
Power, does not animate, and does not inflate Farm Stats. After
`Unlocks.Costs`, scripts can inspect this same price with
`get_cost(Items.DroneCore)`, inspect a seed price with
`get_cost(Entities.Cactus)`, or request an exact Research tier such as
`get_cost(Unlocks.Drones, 3)`. See `design/gdd/trade-cost-system.md`.

**Namespaces**: `Items.*`, `Entities.*`, `Grounds.*`, `Unlocks.*` (resolve
to game enums) — **Globals**: `North`/`South`/`East`/`West`, `True`/
`False`/`None`

Every level's `defaultCode` in `LevelData.cs` is written entirely from this
vocabulary — there is no larger private API players are missing access to.

### In-game Code reference

`GameUI` exposes this vocabulary in a collapsible **Code** panel, rather than
requiring a learner to leave the farm for documentation. It always shows the
small syntax core, actions, and queries needed for the campaign. Advanced
lines appear only after their corresponding Research is active: costs,
Water/Fertilizer, worker automation, Mazes, Dinosaur Hat, Polyculture, and
Cactus sorting. This is deliberate progressive disclosure: the panel teaches
the exact command that a newly purchased system makes relevant without
front-loading the late-game API.

While a primary-Drone action is executing, `ScriptingEngine.OnLineExecuting`
drives a blue line highlight in `GameUI`. It follows yielded game actions such
as `move()` and `harvest()` without inserting a per-statement delay into a
fast automation loop. A runtime or syntax error clears that trace and retains
the separate red error-line highlight, so a learner can distinguish normal
execution flow from the place that needs fixing.

### Campaign lessons: one Drone, one script, no manual override

There is exactly one controllable entity (the Drone) and no direct
input path outside running a script — matching Pillar 3 ("watch, don't
drive"). This is confirmed intentional scope in ADR-0001 (no
`IControllable` abstraction exists because there's nothing else to
control).

### Sandbox worker scripts

After the curriculum, Sandbox Workers Research grants up to three additional
slots. A launcher script must assign a named top-level function explicitly:

```python
def worker():
    while True:
        if can_harvest():
            harvest()
        move(North)

spawn_drone(worker)
worker()
```

The launcher can finish after assigning workers; its run session stays active
until every worker finishes, so Stop and the Sandbox benchmark cover all
automation. `spawn_drone()` returns `False` once capacity is full and does not
reset the no-action loop-safety counter on failure.

### Infinite loops are expected, not a bug

`while True:` running forever is the normal shape of a correct farm
script. The interpreter distinguishes a loop that's doing nothing
(genuinely broken) from a loop that's actively taking game actions
(intended, e.g. Level 1's entire design pressures the player toward
exactly this pattern) — see Formulas for the exact mechanism.

## Formulas

*(Full tuning detail and playtesting provenance in ADR-0001 — restated here
from the player-experience side.)*

- **A loop is only flagged as broken after `300,000` iterations with zero
  game actions taken** — any single `move`/`harvest`/`plant`/`till`/
  `use_item`/`swap`/`clear` call resets this counter, so a script that's actually
  doing farm work never trips it regardless of how long it runs.
- **Function recursion depth cap: `500`** — a runaway recursive `def`
  errors out with a message rather than crashing the game.
- **`range()` is capped at `1,000,000` elements** — an oversized
  `range(n)` call errors before it can allocate a huge list.
- **Game action duration**: each `move`/`harvest`/etc. call takes
  `0.2s` by default, reduced by the Speed research tier (see
  `Assets/Scripts/Core/UnlockSystem.cs`) — this is why faster Drone
  research feels meaningfully faster: it's a direct multiplier on every
  action in every running script. Available Sunflower Power then halves that
  already-upgraded duration automatically and spends one Power after every
  30 timed actions on each Drone; it is not a `use_item()` verb.

## Edge Cases

- **Functions called inside `if`-conditions (or any expression position)
  cannot safely contain game actions** — confirmed accepted limitation
  (ADR-0001): the game actions inside will execute and affect state, but
  silently, with no animation/frame-yielding, because that call path
  drains synchronously. **Confirmed design decision**: this is
  intentionally left undocumented in-game (no hint/conceptExplain text) —
  it's treated as an advanced-player discovery, not a beginner teaching
  point, since the target curriculum rarely needs game actions inside a
  condition.
- **Syntax and runtime errors both report a line number**, which `GameUI`
  uses to highlight the failing line directly in the code editor —
  players get a specific location, not just an error message.
- **Stopping a running script** (`Stop()`) is available at any point via
  the Stop button; per `design/gdd/level-progression.md`, this is also
  triggered automatically when a level's timer expires.
- **Numbers have no int/float distinction** — everything is a `double`
  internally, truncated to int only where the game logic needs a whole
  number (e.g. grid coordinates). Not currently a source of visible bugs
  for farm-coordinate-scale scripts.

## Dependencies

- **`Drone`** — every game-action builtin calls directly into a `Drone`
  coroutine method (`DoMove`/`DoHarvest`/`DoPlant`/`DoTill`/`DoUseItem`/
  `DoClear`). Direct method calls, not events.
- **`GameUI`** — consumes `OnError` (line-highlighted in the code editor),
  `OnPrint` (script `print()`/`quick_print()` output shown in the log box),
  and drives `Run()`/`Stop()` from the Run/Stop buttons.
- **`LevelManager`** — consumes `OnCodeRun` after successful parsing to
  inspect the AST for function and variable-assignment learning objectives,
  and `OnFinished` (drives the `RunScript` objective type). See
  `design/gdd/level-progression.md`.
- **`InventorySystem` / `UnlockSystem` / `GridManager`** — read via the
  query builtins (`num_items`, `num_unlocked`, `get_ground_type`, etc.);
  see `design/gdd/grid-tile-system.md` for the Grid side of this contract.

## Tuning Knobs

- `PERIODIC_YIELD_EVERY` (2000), `MAX_STEPS_NO_ACTION` (300,000),
  `MAX_FUNC_CALL_DEPTH` (500), `MAX_RANGE_SIZE` (1,000,000) — all hardcoded
  in `ScriptInterpreter`, tuned from real playtesting per ADR-0001. **Do
  not retune from theory** — re-validate against actual play sessions if
  level scope changes significantly enough to need it.
- Default game-action duration (`0.2s`) — tunable via the Speed research
  tier, not a global constant change.

## Acceptance Criteria

- A `while True:` script that continuously takes game actions runs
  indefinitely without triggering a safety-valve error.
- A genuinely broken infinite loop with no game actions (e.g.
  `while True: pass`) is caught and reported within `MAX_STEPS_NO_ACTION`
  iterations, not left hanging.
- Every syntax and runtime error reports a line number that correctly
  highlights in the code editor.
- A user-defined function using `return` produces the correct value at
  its call site, whether called in statement or expression position
  (with the documented animation caveat for the latter).
- `unlock(Unlocks.Carrots)` deducts the same cost and applies the same
  effect as the Research panel, returning `True`; `unlock(Unlocks.Plant)`
  returns `False` and never spends resources because it is an inert legacy
  enum slot.
- In Sandbox with Workers Research, `spawn_drone(worker)` runs `worker` on an
  independent Drone interpreter; Stop or a worker error terminates every
  running worker and a legacy single-Drone save remains runnable.
- Deeply recursive functions are stopped at `MAX_FUNC_CALL_DEPTH` with a
  clear error, never a native crash.
- Before Costs Research, `get_cost(...)` returns `None`; after it is bought,
  iterating a returned dictionary yields the item keys and indexing it by a
  key yields numeric amounts. `trade(Items.DroneCore)` is atomic at 49/50
  Cactus and never changes farm-harvest statistics.

## Follow-Up / Open Items

- Cross-link this GDD from `docs/architecture/adr-0001-scripting-interpreter.md`'s
  "GDD Requirements Addressed" section (currently empty, per that ADR's own
  note) — housekeeping, not a design decision.
- The `CallUserFuncSync` animation gap remains explicitly undocumented
  in-game per this session's decision; revisit only if playtesting shows
  learners genuinely getting stuck on it.
- No automated test coverage exists for the safety-valve logic (loop/
  recursion/range caps) — already flagged as a BLOCKING-gate risk in
  `design/gdd/systems-index.md`'s High-Risk Systems table.
