---
status: implemented
source: Assets/Scripts/Plants/Plants.cs, Assets/Scripts/Grid/GridManager.cs
date: 2026-08-02
---

# Pumpkin Mega-Farm Design

## Overview

Pumpkins turn farm layout into a spatial programming problem. Each Pumpkin
has a one-time 20% chance to die at maturity. A living mature square becomes
a single mega harvest, so a good script detects, repairs, and then harvests
complete squares rather than treating each tile independently.

## Rules

- A dead Pumpkin is dark, cannot be harvested, and prevents every square that
  contains it from becoming a mega-farm.
- `plant(Entities.Pumpkin)` is allowed on a dead Pumpkin and replaces just
  that failed plant. Normal occupied tiles still reject `plant()`.
- On `harvest()`, the Grid finds the largest axis-aligned all-living,
  fully-grown Pumpkin square containing the Drone's tile and removes that
  complete square.
- If the selected side length is `n <= 5`, yield is `n³ × YieldLevel`.
  At `n > 5`, yield becomes `6n² × YieldLevel`; the 5×5 and 6×6 boundary is
  therefore 125 then 216 Pumpkin.
- A mature live Pumpkin with no larger completed square remains a 1×1 and
  yields one Pumpkin.

## Script Shape

```python
# After waiting long enough for the intended square to mature, replant failed tiles.
if get_entity_type() == Entities.Pumpkin and not can_harvest():
    plant(Entities.Pumpkin)

# Only harvest after a separate scan proves every intended tile is ready.
harvest()
```

The language does not expose direct dead-Pumpkin sensing beyond the existing
tile/entity and harvest predicates. A script must therefore wait past the
growth window, scan/replant failed tiles, then wait and verify the complete
square before harvesting.

## Acceptance Criteria

- A complete 3×3 living square returns 27 Pumpkin and clears nine tiles.
- A complete 6×6 living square returns 216 Pumpkin and clears 36 tiles.
- A dead Pumpkin cannot be harvested but is replaceable in place with
  `plant(Pumpkin)`.
- A single mature Pumpkin remains harvestable as a 1×1 square.
