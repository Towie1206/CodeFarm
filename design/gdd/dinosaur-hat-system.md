---
status: implemented
source: Assets/Scripts/Drone/DinosaurManager.cs, Assets/Scripts/Drone/Drone.cs, Assets/Scripts/Scripting/ScriptInterpreter.cs
date: 2026-08-02
---

# Dinosaur Hat: State, Coordinates, and Quadratic Reward

## Learning Purpose

The Dinosaur Hat is a late-game programming lab, not just a resource source.
It makes the player model a changing board state: a moving head, a tail whose
oldest segment may leave, an Apple target, coordinate lists, and a deliberate
termination action. That turns a familiar Snake rule into a concrete exercise
in `if`, lists, position checks, and route planning.

## Player Flow

1. Buy one level of `Unlocks.Dinosaurs` and hold at least one Pumpkin.
2. Equip it with `change_hat(Hats.DinosaurHat)`. One Pumpkin becomes an Apple
   on the current empty tile.
3. Moving away from an Apple appends the old head tile to the tail and spends
   one Pumpkin to place a new Apple in an empty tile. `measure()` on an Apple
   exposes `[next_x, next_y]`, so a script can plan the next route.
4. Avoid every tail segment except the oldest one that will leave on a normal
   move. `can_move()` reports a blocked tail move as `False`.
5. Finish with `change_hat(Hats.None)`. A tail of length `n` awards `n²`
   Bone and clears the temporary Apple/tail state.

## Rules

- The first Dinosaur Research tier uses 2,000 Cactus; the following five tiers
  follow the same Cactus scaling as the reference unlock table.
- The hat starts with movement taking twice a normal Drone action. Each Apple
  compounds movement time by `0.97`, representing the tail helping movement.
- Apples are overlays: they cannot replace a crop, and their target location
  is always an empty non-tail tile.
- `get_entity_type()` returns `Entities.Apple` while standing on the active
  Apple. Apples cannot be harvested as crops.
- Maze creation is intentionally unavailable while the Dinosaur Hat is active;
  both loops replace ordinary movement rules and are taught as separate labs.
- `clear()` discards an active tail without Bone, making `change_hat(Hats.None)`
  the explicit successful conclusion the student must script.

## Persistence and Verification

Save schema v9 preserves equipped state, the ordered tail, Apple, and next
Apple location. Older saves have no Dinosaur state and load with no hat.

`CodeFarmEditorSmokeTests.RunDinosaurHat` verifies Pumpkin spend, Apple query,
tail growth, tail-safe movement, reduced move time, v9 save/load, and the
quadratic Bone conversion on unequip.
