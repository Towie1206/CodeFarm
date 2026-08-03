---
status: implemented
source: Assets/Scripts/Drone/Drone.cs, Assets/Scripts/Plants/Plants.cs, Assets/Scripts/Grid/GridManager.cs, Assets/Scripts/Manager/SaveSystem.cs
date: 2026-08-02
---

# Sunflower Field & Power Throughput

## Purpose

Sunflowers are now an automation choice rather than a source of an inert item.
Their Power pays for faster execution, creating a loop between crop planning
and the throughput of every later farm algorithm.

## Rules

- Each Sunflower receives a fixed, measurable `7..15` Petal count at planting,
  even before it matures. Harvesting any mature Sunflower normally awards one
  `Items.Power`.
- A field containing at least ten Sunflowers awards 8 Power when the
  harvested mature Sunflower has the largest Petal count in that field. Tied
  largest flowers are all valid choices, and harvesting one does not destroy
  the remaining field.
- Harvesting a smaller-Petal Sunflower sets a one-harvest lockout: the next
  Sunflower harvest receives only one Power even if it is a largest flower.
  That next harvest clears the lockout unless it is also a smaller choice.
  The lockout is shared by every Drone and persists in save schema v5.
- No script calls `use_item(Items.Power)`. A Drone automatically receives a
  2x speed multiplier whenever shared inventory has at least one Power.
- `move`, `harvest`, `plant`, `till`, `use_item`, `swap`, and `clear` are
  timed actions. Their effective duration is `actionDuration / 2` while
  powered. Queries and normal interpreter computation are free here.
- Each Drone independently counts its own timed actions. The 30th powered
  action is fast and then deducts one Power from shared inventory.
- If Power reaches zero, the next action immediately uses ordinary
  Speed-research duration. If another Drone has Power, it begins powered on
  its own next action.
- The existing Speed Research applies before the Power multiplier, so both
  upgrades stack rather than compete.

## Example impact

One harvested Sunflower at normal reward powers one Drone for 30 actions. A
correctly harvested 10+ field awards 8 Power, buying 240 accelerated actions.
With two active Drones, the same inventory is intentionally consumed roughly
twice as quickly in wall-clock time because both count their own actions.

## Verification

`CodeFarmEditorSmokeTests.RunPower` runs actual interpreter actions. It
verifies inactive Power leaves 0.2-second duration unchanged, one Power
produces 0.1-second duration, 29 actions retain it, and the 30th action spends
exactly one Power before duration returns to normal.

`CodeFarmEditorSmokeTests.RunSunflowerField` verifies pre-maturity Petal
measurement, the 10+ largest-Petal 8-Power reward, field preservation, and
the next-harvest lockout after choosing a smaller flower.
