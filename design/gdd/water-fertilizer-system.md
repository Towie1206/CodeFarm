---
status: implemented
source: Assets/Scripts/Core/GameManager.cs, Assets/Scripts/Core/UnlockSystem.cs, Assets/Scripts/Plants/PlantBase.cs, Assets/Scripts/Drone/Drone.cs, Assets/Scripts/Grid/GridTile.cs, Assets/Scripts/Grid/GridManager.cs, Assets/Scripts/Manager/SaveSystem.cs
date: 2026-08-02
---

# Watering, Fertilizer & WeirdSubstance

## Purpose

Water and Fertilizer are timed Research resources rather than random crop
drops. This creates predictable automation inputs and makes fertilizing the
intended source of `WeirdSubstance` for Mazes.

## Watering

- After `Unlocks.Watering` level 1, the shared inventory receives one Water
  tank every ten seconds. Each further level doubles tanks per delivery.
- One tank is one `Items.Water` and adds `0.25` water to any ground. Water is
  clamped from 0 to 1.
- Growth rate is `1 + 4 * waterLevel`, so a full tile grows at 5× normal rate.
- A tile loses 1% of its current water per second (`water *= 0.99^dt`), which
  makes high water expensive to sustain while low water decays slowly.

## Fertilizer

- `Unlocks.Fertilizer` follows the same one-tank-per-ten-seconds baseline and
  doubling delivery. It has four documented Wood-cost tiers.
- `use_item(Items.Fertilizer)` advances the crop by two base seconds at its
  current water multiplier; it does not dry the ground.
- Fertilizing marks the crop. On harvest, exactly half of its primary yield is
  converted to `Items.WeirdSubstance`; secondary random drops are not changed.
  This makes WeirdSubstance a deliberate Maze input rather than a Sunflower
  bonus.

## Persistence & Verification

The fertilizer flag is stored per plant in schema v7. Missing flags in older
saves are false, so those crops retain their original harvest behavior.

`CodeFarmEditorSmokeTests.RunWaterAndFertilizer` verifies locked/levelled
resource deliveries, water amount and decay, water-scaled fertilizer growth,
ground preservation, current-schema restoration, and the 50/50 WeirdSubstance conversion.
