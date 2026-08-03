---
status: implemented
source: Assets/Scripts/Core/TradeSystem.cs, Assets/Scripts/Scripting/ScriptInterpreter.cs
date: 2026-08-02
---

# Trade Contract & Cost-Inspection Design

## Overview

CodeFarm intentionally has a single late-game Sandbox contract instead of a
general buy/sell market. A completed Cactus sorting loop can be exchanged for
the one prerequisite that a normal harvest cannot produce: `DroneCore` for
the fourth worker.

## Rules

- `trade(Items.DroneCore)` is valid only in Sandbox. It checks the full price,
  spends 50 Cactus, then adds exactly one DroneCore. A failed call returns
  `False` and changes nothing.
- There are no contracts for seed items. `plant(entity)` remains the sole way
  to pay seed costs, avoiding an arbitrage path around farming.
- The contract is instant. It is not a Drone timed action, does not spend
  Power, does not animate, and does not increment harvest count or output.
- Workers Research level 3 costs `1 DroneCore + 5 Gold`. Gold comes from
  Maze Treasure; this makes the fourth worker require both advanced loops.
- `Unlocks.Costs` costs 30 Carrot and enables
  `get_cost(target, level=None)`. Valid targets are trade `Items.*`, plant
  `Entities.*`, and `Unlocks.*`; an explicit level requests that Research
  tier. No current price returns `None`.

## Script Example

```python
if num_unlocked(Unlocks.Costs) > 0:
    worker_three = get_cost(Unlocks.Drones, 3)
    if worker_three != None:
        print(worker_three[Items.DroneCore], worker_three[Items.Gold])

if trade(Items.DroneCore):
    print("core ready")
```

Returned costs are fresh dictionaries. Iterating one yields `Items.*` keys;
indexing by a key returns its numeric amount. Scripts may mutate their local
dictionary without changing game prices.

## Acceptance Criteria

- At 49 Cactus the contract returns `False` and preserves every item amount.
- At 50 Cactus it returns `True`, leaving 0 Cactus and adding 1 DroneCore.
- The contract cannot increase Farm Stats or consume Power.
- `get_cost` returns `None` before Costs Research, then exposes the same
  DroneCore, Cactus-seed, and level-3 Worker prices used by gameplay.
