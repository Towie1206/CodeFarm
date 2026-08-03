---
status: implemented
source: Assets/Scripts/Grid/GridManager.cs, Assets/Scripts/Drone/Drone.cs, Assets/Scripts/Scripting/ScriptInterpreter.cs
date: 2026-08-02
---

# Cactus Sorting and Chain Harvest

## Purpose

Cactus turns the late farm into a two-dimensional sorting problem. A random
harvest is worth one Cactus; a script that reads sizes, swaps neighbours, and
orders the field can harvest a whole region in one action for its count
squared. This is the intentional algorithmic payoff missing from a
throughput-only crop loop.

## Player flow

1. Buy the one-level Cactus Research and prepare Soil.
2. Plant Cactus. Each receives a hidden Size from 0 to 9 when planted.
3. After growth, read Size with `measure()` or a direct neighbour with
   `measure(North)` / `measure(East)` / `measure(South)` / `measure(West)`.
4. Use `swap(dir)` to exchange the current and adjacent plant objects.
5. Arrange values so North/East are greater than or equal to each tile and
   South/West are smaller than or equal to it; then call `harvest()` once.

For example, this 3x3 field is ordered:

```
3 4 5
2 3 4
1 2 3
```

Harvesting any tile clears all nine and rewards `9 * 9 = 81` Cactus.

## Rules

- `measure()` returns a Cactus Size, Sunflower Petals, or `None` when the
  current tile is not measurable.
- `measure(dir)` has the same result for the non-wrapping adjacent tile;
  beyond an edge it is `None`.
- `swap(dir)` is an action that always consumes normal action time. It only
  changes state when Cactus Research is unlocked and the neighbour is inside
  the farm; it can exchange a plant with an empty tile.
- A Cactus is sorted only if it is mature and every mature Cactus neighbour
  to North/East is at least as large, while every mature Cactus neighbour to
  South/West is at most as large. Empty/non-Cactus neighbours impose no
  ordering rule; an immature Cactus neighbour prevents the adjacent mature
  Cactus from qualifying.
- Harvest begins at the requested mature Cactus. If it is sorted, collection
  spreads recursively through connected Cacti that are also sorted. If it is
  not sorted, only that Cactus is collected.
- The result is one `Items.Cactus` stack of `collected_count² × YieldLevel`.
  Current `YieldLevel` is one, preserving a direct one-vs-many comparison.
- Crop sorting adjacency never wraps. Drone movement still wraps on a normal
  farm (and follows Maze walls when a maze is active).

## Example script fragment

```python
# At a tile with an Eastern neighbour:
if measure(East) != None and measure() > measure(East):
    swap(East)
```

A practical full-field solution can use bubble, insertion, or cocktail sort
with only neighbouring swaps. It must check edges, because `swap()` does not
wrap the crop field.

## Verification

`CodeFarmEditorSmokeTests.RunCactusSorting` verifies all API-boundary and
economic invariants: `measure(dir)` returns values/`None` correctly,
`swap(dir)` preserves moved plant state, a 3x3 ordered field yields 81 and
clears as one group, and a locally unsorted Cactus yields one without
spreading.
