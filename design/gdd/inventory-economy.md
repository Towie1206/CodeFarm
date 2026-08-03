---
status: reverse-documented
source: Assets/Scripts/Core/InventorySystem.cs, Assets/Scripts/Core/GameTypes.cs
date: 2026-08-01
verified-by: Nguyen Cong Bang
---

# Inventory & Resource Economy Design

> **Note**: This document was reverse-engineered from the existing implementation
> via `/reverse-document`. It captures current behavior and design intent
> clarified with the user.

## Overview

A single, persistent, cross-level dictionary of resource amounts
(`ItemType → float`) that every gameplay system reads from and writes to:
`Collect` objectives, Research/Unlock costs, and every plant's harvest
yield. There is no separate "level inventory" — this is the one continuous
economy referenced as a core pillar in `design/gdd/game-concept.md` (Pillar
4) and `design/gdd/level-progression.md`.

## Player Fantasy

Not a fantasy in its own right — it's the ledger the programmer-farmer
fantasy is measured by. The player doesn't manage inventory directly (no
inventory UI interaction, no drag-and-drop); it's a read-only-to-the-player
scoreboard that scripts query (`num_items()`) and gameplay systems mutate.

## Detailed Rules

### 12 resource types, no categories

`ItemType` enum: `Hay, Wood, Carrot, Pumpkin, Gold, Water, Fertilizer,
Power, Cactus, Bone, WeirdSubstance, DroneCore`. Flat list, no rarity tiers or
categories — every item is just an amount.

### DroneCore is a constrained late-game contract output

`DroneCore` cannot be planted, harvested, or used directly. In Sandbox only,
`TradeSystem` offers precisely one atomic exchange: 50 `Cactus` for one
`DroneCore`. Its only current sink is Workers Research level 3, which also
costs 5 `Gold`. This closes the advanced automation loop without turning the
inventory into a general marketplace: seed costs remain paid directly by
`plant()`, and trades never count as farm output. See
`design/gdd/trade-cost-system.md`.

### Power is a throughput budget, not a manual consumable

Harvesting Sunflowers creates `Power`. A Drone automatically acts at double
speed while at least one Power remains, spending one Power after every 30
timed actions. It is intentionally not accepted by `use_item()`: scripts
control Power by deciding whether to farm Sunflowers, not by toggling a speed
mode. See `design/gdd/sunflower-power-system.md`.

### Water and Fertilizer are generated supplies, then script consumables

Neither item comes from a crop drop. Watering and Fertilizer Research each
deliver one matching tank per 10 seconds at level 1, doubling per level.
Scripts spend a Water tank for `+0.25` tile water or a Fertilizer tank on the
current plant. A fertilized harvest converts half of its primary crop yield
into WeirdSubstance, making Fertilizer the deliberate source of that advanced
resource. See `design/gdd/water-fertilizer-system.md`.

### Resources never reset, never cap (confirmed intentional)

`Add()` has no upper bound and `_items` is never cleared except at
`Initialize()` (game start, not per-level). Confirmed design intent: this
is not an oversight — the game deliberately does not simulate scarcity or
storage limits. The pedagogical goal is "write an efficient farming
script," not "manage limited storage," so unlimited accumulation is
correct, not a missing feature.

### Amounts are `float`, not `int` (confirmed intentional)

**Current implementation note:** the older display description below is
superseded. `GameUI.RefreshInventory()` now renders non-whole balances to two
decimal places, so the active 50/50 fertilized-harvest conversion visibly
preserves partial Carrot and WeirdSubstance amounts.

Confirmed: fractional yield is an active mechanic, not merely forward-looking capacity.
(e.g. a partial/bonus harvest amount), not an accident. The current UI
(`GameUI.RefreshInventory()`) shows whole amounts without decimals and
every actual value in play is a whole number in practice — the float
storage is forward-looking capacity, not an active mechanic yet.

### Spend is atomic and all-or-nothing

`SpendAll(costs)` checks `HasEnough` for every cost in the list before
deducting any of them — a multi-item cost (e.g. Research unlocks needing
both Hay and Wood) never partially deducts if the player can't afford the
full cost.

### Every change fires one event

`OnItemChanged(ItemType, float newAmount)` fires on every `Add`/`Spend`
call — this is the sole notification mechanism; consumers (`GameUI`,
`ObjectiveUI`, `ResearchUI`) each independently subscribe and re-derive
their own view (e.g. `Collect` objectives resync against current totals,
per `design/gdd/level-progression.md`'s edge cases).

## Formulas

- **`HasEnough(item, amount) = Get(item) >= amount`** — no other
  eligibility rule.
- **`HasEnough(costs) = AND over all ItemStack costs`** — a multi-item cost
  is only affordable if every line item is individually affordable.
- No growth/decay formulas exist in this system itself — resources only
  change via explicit `Add`/`Spend` calls from other systems (harvesting,
  research purchases).

- **DroneCore contract**: `50 Cactus -> 1 DroneCore`, only through
  `TradeSystem.TryTrade(ItemType.DroneCore)` in Sandbox.

## Edge Cases

- **`Spend()` on an item with insufficient amount**: returns `false` and
  makes no change — the caller (e.g. `UnlockSystem.TryUnlock`) is
  responsible for checking the return value; `InventorySystem` itself never
  throws or clamps to zero silently.
- **`Get()` on an item not yet in the dictionary**: returns `0f` safely
  rather than throwing — relevant only before `Initialize()` runs, since
  `Initialize()` seeds every `ItemType` to `0f` upfront.
- **Concurrent/rapid `Add` calls within one frame** (e.g. multiple harvests
  in a fast script loop): each call fires its own `OnItemChanged` event
  synchronously — no batching or coalescing. Not currently a performance
  concern at this game's script scale.

## Dependencies

- **`TradeSystem`** — reads `HasEnough` and uses `SpendAll` before adding
  DroneCore, so an unaffordable contract has no partial deduction.
- **`Drone` / `Plants.cs`** — harvest yields call `Add()` per drop
  (`ItemStack` list from `PlantBase.Harvest()`).
- **`UnlockSystem`** — reads `HasEnough`/calls `SpendAll` to gate Research
  purchases.
- **`ScriptingEngine`** — `num_items()` builtin reads `Get()` directly,
  making inventory state queryable from player scripts (see
  `design/gdd/scripting-engine.md`).
- **`LevelManager`** — `Collect` objectives read `Get()`/subscribe to
  `OnItemChanged` (see `design/gdd/level-progression.md`); explicitly does
  **not** reset inventory on level load, per that document's confirmed
  persistent-economy design.
- **`GameUI` / `ResearchUI`** — display consumers, read-only.
- **`SaveSystem`** — persists the full `_items` dictionary (implied by the
  system's role; `SaveSystem` itself is next in the backfill order and
  will confirm the exact serialization format).

## Tuning Knobs

- No numeric tuning knobs live in this system itself — item *values*
  (harvest yields, research costs) are tuned in `Plants.cs` and
  `UnlockSystem.cs` respectively, not here. This system is pure mechanism
  (storage + arithmetic), not balance-bearing.
- Whether to eventually add per-item caps is an open design question (see
  Follow-Up), not currently a knob that exists in code.

## Acceptance Criteria

- Adding an amount to any `ItemType` increases `Get()` by exactly that
  amount and fires `OnItemChanged` with the new total.
- Spending more than the current amount of an item fails (`false`) and
  leaves the inventory unchanged.
- A multi-item cost only deducts if every line item is affordable —
  never a partial deduction.
- Inventory state persists across level loads and scene transitions
  within a single game session (not reset by `LevelManager.LoadLevel()`).

## Follow-Up / Open Items

- No caps/scarcity currently exist by design; if future balance work
  reveals a need for resource caps (e.g. to prevent runaway idle
  accumulation trivializing later Research costs), that would be a
  deliberate new design decision, not a bug fix — flagged here as an open
  question, not a commitment either way.
- `float` storage is currently unused precision headroom (all real values
  are whole numbers today) — worth revisiting if/when a fractional-yield
  mechanic is actually designed, to confirm the display/rounding rules at
  that point.
