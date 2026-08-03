---
status: reverse-documented
source: Assets/Scripts/Visualizer/DroneVisualizer.cs, Assets/Scripts/Visualizer/PlantVisualizer.cs
date: 2026-08-01
verified-by: Nguyen Cong Bang
---

# Drone/Plant Visual Representation Design

> **Note**: This document describes the **current, already-shipped**
> procedural-primitive implementation. The **target** visual direction is
> `design/art/art-bible.md` (Sections 3, 5, 6 specifically) — this system
> is flagged in `design/gdd/systems-index.md` as the one Full Vision /
> L-effort item, since closing the gap between this document and the Art
> Bible is a real implementation project, not a documentation task.

## Overview

Both the Drone and every plant type are built entirely from Unity
primitive meshes (`GameObject.CreatePrimitive`), composed and positioned
by hand-tuned constants at runtime — there are no imported 3D assets
anywhere in the project today. `PlantVisualizer` builds per-plant-type
shapes on `GridManager.PlantAt()`; `DroneVisualizer` builds the Drone once
at `Drone.Initialize()`.

## Player Fantasy

Currently minimal — this system's job today is legibility (distinguish
plant types, show growth/state), not the "Drone visibly evolves" fantasy
the Art Bible's Sections 3/5 establish as the target. That fantasy is not
yet implemented (see Follow-Up).

## Detailed Rules

### The Drone is one static build, no per-stage variation exists

`DroneVisualizer.Build()` constructs: a flattened yellow sphere body, 4
diagonal quadcopter arms (cylinder + rotor-hub sphere at each end,
dark-toned), and a fixed red directional nose cylinder — all in one method,
called once. There is currently **no** concept-stage-based visual change —
the Drone looks identical at Sequence and at OOP Design. This is the exact
gap Art Bible Section 5.2 ("Drone gains a module per concept") targets.

### Plant shapes vary wildly in primitive count per type

Grass: 35 individually-placed, randomly-rotated cylinder blades per tile.
Carrot: 9 "units" × (1 body cylinder + 3 leaf cylinders) = 36 primitives
per tile. Bush/Sunflower/Cactus: single primitive (sphere/sphere/cylinder).
Tree: 2 primitives (trunk + foliage, foliage deliberately overflows the
tile bounds — confirmed intentional per the file's own comment, "tán cây
thật không bao giờ gọn trong 1 khung vuông"). Pumpkin: 2 primitives (body
+ small foliage tuft).

### Growth is a single uniform scale lerp, not discrete stages

`UpdateVisual()` scales the whole visual root by `Lerp(0.5, 1, GrowProgress)`
— one continuous scale factor, not the discrete seed/sprout/mature
geometry changes Art Bible Section 3.1 specifies ("growth stage is itself
a silhouette progression"). Sunflower/Cactus additionally scale their
specific head/body element by their special stat (Petals/Size).

### Every primitive gets its own unique `Material` instance (confirmed anti-pattern)

Both files' `Finalize()`/`Primitive()` helpers call
`new Material(Shader.Find(...))` and assign via `renderer.material =`
(the per-instance property, not `sharedMaterial`) for every single
primitive created — this defeats URP's SRP Batcher and GPU Instancing.
Already identified and spawned as a dedicated follow-up task this session
(see Follow-Up) — not fixed in this document, since fixing it is a code
change, not a design decision.

## Formulas

- **Growth scale**: `Lerp(0.5, 1.0, GrowProgress)` applied to the whole
  visual root's `localScale`.
- **Sunflower head scale**: `Lerp(0.6, 1.3, Petals / 15)`.
- **Cactus body scale**: `Lerp(0.6, 1.4, Size / 9)`.
- **`WIDTH_SCALE`/`HEIGHT_SCALE`** (both `2.0`, global multipliers on every
  plant's base dimensions) — confirmed tuned specifically for camera
  legibility at real farm-grid scale, per the file's own "v4" comment
  history (v3 was too small once tested at actual multi-tile zoom level).
- **Geometry anchoring**: every primitive's transform is computed so its
  *bottom* touches `baseY` (`ApplyCylinderTransform`/`ApplySphereTransform`
  account for Unity's default center-pivot primitives) — this is why
  imported-asset pivots must be bottom-center to be a drop-in replacement
  (already flagged in Art Bible Section 8.5).

## Edge Cases

- **Tree foliage and Carrot leaf clusters deliberately overflow tile
  bounds** — confirmed intentional (not a bug) for visual realism at this
  camera distance.
- **Grid tiles are ~0.92 units**, but plant width scales are tuned
  independently and can exceed that — no collision/overlap prevention
  between adjacent tiles' plant visuals exists or is needed, since these
  are purely cosmetic (no physics colliders — explicitly destroyed on
  every primitive).
- **`UpdateVisual`'s per-type special-case switch relies on child
  GameObject names** (`"SunflowerHead"`, `"CactusBody"`, `"PumpkinBody"`)
  found via `transform.Find()` — a string-based lookup, not a typed
  reference; renaming these in `Build*()` without updating `UpdateVisual`
  would silently break the special-case update (Petals/Size scaling,
  dead-pumpkin recoloring) with no error.

## Dependencies

- **`GridManager`** — sole caller of `CreateVisual`/`UpdateVisual` (per-
  frame, in `Update()`); see `design/gdd/grid-tile-system.md`.
- **`PlantBase` / `Plants.cs`** — `GrowProgress`, `Petals`, `Size`,
  `IsDead` are all read directly by this system. See
  `design/gdd/plant-entity-system.md`.
- **`Drone`** — calls `DroneVisualizer.Build()` once at `Initialize()`,
  and rotates the returned `RotorGroup` transform continuously in its own
  `Update()`. See `design/gdd/drone-control.md`.
- **`design/art/art-bible.md`** — Sections 3 (Shape Language), 5
  (Character Design Direction — the Drone's 7-stage progression), and 6
  (Environment Design Language) are the target this system needs to grow
  into; none of their direction is implemented in these two files yet.

## Tuning Knobs

- `WIDTH_SCALE`/`HEIGHT_SCALE` (`2.0` each) — global plant size
  multipliers, explicitly called out in the file's own comments as the
  intended tuning point for "all plants at once."
- Per-plant dimension constants (diameter/height per shape) — hardcoded
  per `Build*()` method, not data-driven.
- Drone body/arm/rotor colors and dimensions — hardcoded in
  `DroneVisualizer.Build()`.

## Acceptance Criteria

- Every plant type produces a visually distinct shape at full growth,
  identifiable without reading the tile color.
- Growth progress is visible as increasing scale from `0.5×` to `1×`.
- A dead Pumpkin recolors to brown-black (see
  `design/gdd/plant-entity-system.md`).
- The Drone's visual is identical at every curriculum stage today — this
  criterion is expected to change once Art Bible Section 5 is implemented.

## Follow-Up / Open Items

- **Already spawned as a dedicated task this session**: fix the
  material-instancing anti-pattern and Grass/Carrot's excessive per-tile
  primitive count (35 and 36 respectively) — see the spawned background
  task for `PlantVisualizer.cs`, cross-referenced from
  `design/art/art-bible.md` Section 8.
- **The single largest gap between this document and the Art Bible**:
  `DroneVisualizer` has zero per-concept-stage variation. Implementing
  Art Bible Section 5.2's "one categorical addition per stage" direction
  is real, unscoped implementation work — recommended as its own
  mini-project (per the systems index's L-effort flag), not something to
  attempt inline with other backfill work.
- Growth-as-uniform-scale (vs. Art Bible Section 3.1's discrete-stage-
  geometry direction) is the same gap already flagged in
  `design/gdd/plant-entity-system.md`'s Follow-Up and
  `design/art/art-bible.md` Section 8.4 — cross-referenced here, not a
  new finding.
