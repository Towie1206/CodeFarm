---
status: implemented
source: Assets/Scripts/Plants/Plants.cs, Assets/Scripts/Grid/GridManager.cs, Assets/Scripts/Drone/Drone.cs, Assets/Scripts/Scripting/ScriptInterpreter.cs, Assets/Scripts/Manager/SaveSystem.cs
date: 2026-08-02
---

# Polyculture Companion Yield

## Purpose

Polyculture makes the ordinary Grass, Bush, Tree, and Carrot loop spatial and
scriptable. Each individual plant has one hidden request for a different crop
at a particular valid tile, so a farm can earn a large yield only when its
layout matches that request.

## Rules

- On planting, each eligible crop picks a companion entity different from
  itself (`Grass`, `Bush`, `Tree`, or `Carrot`) and a tile one to three
  cardinal moves away. As Drone movement wraps at farm edges, that distance
  also wraps; the source tile is nevertheless never its own companion. The
  requested companion need not be grown.
- A matching entity on that requested tile multiplies the crop's primary yield.
  The target's growth state is irrelevant. Random bonus drops stay unmultiplied
  because they are a CodeFarm-specific secondary economy.
- Hits are active before Research as a deliberately undiscoverable 5x lucky
  yield. `Polyculture` level 1 unlocks `get_companion()` and makes hits 10x;
  level 2 makes them 20x. The multiplier formula is `5 * 2^level`.
- `get_companion()` returns `[entity, x, y]` for the crop under the current
  Drone, or `None` on a non-companion crop or before the Research unlock.
- The request belongs to the plant, not the tile. It moves with the object if a
  later feature moves that plant and is saved in schema v6.

## Persistence

Each generic-plant tile saves the requested entity and coordinates. Old saves
have no such fields (they deserialize as `EntityType.None`), so loading them
assigns one valid random companion request once; it is then stable on every
subsequent save/load.

## Verification

`CodeFarmEditorSmokeTests.RunPolyculture` verifies the pre-Research 5x hit,
the level-one 10x hit, script-visible `[entity, x, y]`, lockout before
Research, and a schema-v6 save/load round trip.
