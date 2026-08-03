# Farm Stats & Local Benchmark

## Overview

Farm Stats is a Sandbox-only feedback panel that turns automation output into
an observable optimization loop. It records successful harvests at their
authoritative source, shows persistent farm progress, and benchmarks the
output rate of each script run locally.

## Player Fantasy

The player is not merely making the Drone move: they are improving a small
automation program and can immediately see whether its farm produces more.

## Detailed Rules

- A successful `Drone.DoHarvest()` records one harvest, the sum of its item
  drops, and the harvested crop type. Failed harvest attempts add nothing.
- The Stats panel appears only in Sandbox and can be collapsed with its
  `Stats` tab.
- Pressing Run starts a benchmark. The panel shows current output, elapsed
  time, and output per minute while the script runs.
- A normally completed run or a player-stopped looping script becomes the
  latest run. A script error records the latest run but cannot set a best
  rate.
- Farm totals, crop variety, last run, and best rate are stored in the
  Sandbox save. A first Sandbox seed resets Stats so campaign history is
  never presented as Sandbox output.

## Formulas

- `HarvestOutput = sum(max(0, drop.amount))` for the successful harvest's
  drops.
- `TotalOutput = sum(HarvestOutput)` across the save slot.
- `RunOutput = TotalOutput - TotalOutputAtRunStart`.
- `RunRatePerMinute = RunOutput / RunDurationSeconds * 60` when duration is
  positive.
- A run qualifies for `BestRate` only when it has at least `10` output and
  ends without an interpreter error.

## Edge Cases

- Save loading, seed copying, planting, Research spending, and item use do
  not count as output because the metric listens at the harvest action, not
  at inventory changes.
- A malformed script can show as the latest zero-output run but cannot
  replace a valid best rate.
- An active benchmark is not resumed after loading; the player starts a new
  run, avoiding elapsed-time gaps while the game was closed.
- Clearing or expanding a farm does not erase accumulated statistics.

## Dependencies

- `Drone` supplies authoritative successful-harvest drops.
- `GameManager` owns metrics and benchmark timing.
- `GameUI` builds and refreshes the Sandbox panel.
- `SaveSystem` serializes `FarmStatsSave` in the per-scene save slot.

## Tuning Knobs

- Minimum output for a best rate: `10` resource units.
- Stats panel refresh cadence: `0.25` seconds while Sandbox is active.
- Panel dimensions, colors, and font size are created in `GameUI`.

## Acceptance Criteria

- Harvesting a crop increases the displayed harvest count and output by the
  actual drops, including multi-item/bonus drops.
- Loading a Sandbox save restores totals, crop variety, last run, and best
  rate without counting restored inventory as new output.
- A running script displays a non-negative elapsed time and output/minute.
- A script error cannot replace an existing best rate.
- The panel does not appear in campaign scenes.
