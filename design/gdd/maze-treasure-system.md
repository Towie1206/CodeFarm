---
status: implemented
source: Assets/Scripts/Grid/MazeManager.cs, Assets/Scripts/Grid/GridManager.cs, Assets/Scripts/Drone/Drone.cs
date: 2026-08-02
---

# Maze & Treasure Automation

## Purpose

Mazes turn the late Sandbox from a throughput-only farm into a navigation and
algorithm problem. They deliberately replace wrap-around movement with a
shared, visible perfect maze, so `can_move()` and multi-drone partitioning
have meaningful work to do.

## Player Flow

1. In Sandbox, buy `Mazes` Research. Its six tiers use the late-game
   WeirdSubstance/Cactus cost curve; every tier doubles both Gold reward and
   WeirdSubstance required per maze side.
2. Grow a Bush to harvest-ready state, move onto it, then call
   `use_item(Items.WeirdSubstance, n)`.
3. At Maze level `L`, the call consumes `n` WeirdSubstance and creates a
   `s × s` maze where `s = n / 2^(L-1)`. `n` must divide exactly and `s` must
   fit the farm. The source Bush tile is the entry; a gold chest appears at
   the tile farthest from it.
4. Navigate to `Entities.Treasure`, then `harvest()` to receive
   `s² * 2^(L-1)` Gold.

```python
while get_entity_type() != Entities.Treasure:
    if can_move(North):
        move(North)
    elif can_move(East):
        move(East)
    # A real solver should remember visited cells and backtrack.
harvest()
```

The example demonstrates the sensing surface but is not a complete maze
solver. A perfect maze has no cycles, so stateful depth-first search is a
natural player solution.

## Rules

- Walls live *between* tiles, not as regular plant entities. `can_move(dir)`
  is false at a wall or outer boundary; `move(dir)` stays on the current tile
  when blocked and never wraps during an active maze.
- `get_entity_type()` returns `Entities.Treasure` on the chest tile and
  `Entities.Hedge` on every other maze tile. Normal plants are cleared when a
  maze starts.
- All Drones see one wall map and one treasure. They are moved to the source
  Bush entrance when a partial maze begins, so no worker is stranded outside
  its bounded movement rules. Their interpreter variables remain private.
- `harvest()` ends the maze. It grants Gold only on the Treasure tile;
  harvesting any other tile is a failed attempt and clears the maze with no
  reward.
- A maze can be reused up to 299 times: call `measure()` on its current
  Treasure to receive `[next_x, next_y]`, then use the same WeirdSubstance
  amount there. The chest moves, gains one full maze's Gold, and may remove an
  internal wall so later attempts can contain loops.
- `clear()` always removes the maze as part of clearing the farm.
- A 1×1 maze is valid but cannot be reused because no different chest tile
  exists. Its generated wall mask is saved, so a
  reload resumes the same puzzle. Active scripts are not saved.

## Implementation Constraints

- `MazeManager` begins with all four wall bits on every cell in the selected
  square and uses a randomized depth-first carve. Initially all maze cells are
  reachable and exactly one path exists between any two cells; optional reuse
  may remove a wall and introduce a loop.
- Grid vegetation updates pause while the overlay is active, preventing grass
  from growing under walls.
- Expand Research is blocked while a maze is active, preserving the exact wall
  coordinates saved for that puzzle. Finish it or call `clear()` first.

## Acceptance Criteria

- Applying WeirdSubstance to a mature Bush after Mazes Research creates a
  connected maze with an unreachable-by-wrap boundary and a visible chest.
- Every Drone receives the same `can_move()` results from the same tile.
- A correct chest harvest adds exactly `N^2 * 2^(MazeLevel-1)` Gold before
  reuse accumulation; an early harvest adds zero Gold and removes the overlay.
- Save/load preserves maze size/origin, entry, chest, next chest location,
  accumulated Gold, relocation count, every wall, and all Drone positions.
- Older saves without a maze field load as ordinary farms.
