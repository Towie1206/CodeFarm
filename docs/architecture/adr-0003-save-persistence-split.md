---
status: reverse-documented
source: Assets/Scripts/Manager/SaveSystem.cs, Assets/Scripts/Core/GameManager.cs
date: 2026-08-01
verified-by: Nguyen Cong Bang
---

> **Note**: Reverse-engineered via `/reverse-document`. Resolves the
> "undocumented PlayerPrefs-vs-SaveSystem split" gap flagged in
> `production/project-stage-report.md` and `design/gdd/systems-index.md`.

# ADR-0003: Two-Tier Persistence — `PlayerPrefs` JSON Blob for Farm State, Separate Raw `PlayerPrefs` Keys for Progression Gates

## Status
Accepted (already implemented and shipping)

## Date
2026-08-01 (decision predates this document)

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6000.5.6f1 |
| **Domain** | Core/Manager |
| **Knowledge Risk** | LOW — `PlayerPrefs`, `JsonUtility` are long-stable, WebGL-safe APIs; no 6.5-specific concerns. |
| **Post-Cutoff APIs Used** | None |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0002 (established the `PlayerPrefs`-for-`HighestLevel` half of this split) |
| **Enables** | Any future cloud-save or multi-slot feature should read this ADR first — it explains why two different keys exist today |

## Context

### Problem Statement
The game needs to persist two categorically different kinds of state: (1)
the farm itself — inventory, unlocks, grid/tile contents, drone position —
and (2) simple progression gates — which levels are unlocked, whether the
tutorial was completed. Both need to survive app restarts, and the game
must run on WebGL (ruling out arbitrary file I/O).

### Constraints
- WebGL target rules out `System.IO.File` writes — browser sandboxing
  makes `PlayerPrefs` (backed by browser storage) the practical persistence
  primitive.
- Sandbox mode must not be able to corrupt or overwrite real campaign
  progress if a player experiments/destroys their sandbox farm.
- Save/load must happen after all gameplay systems (`GridManager`,
  `InventorySystem`, `UnlockSystem`, `Drone`) are initialized, since
  restoring state requires calling into all of them.

## Decision

### Farm state → one JSON blob in `PlayerPrefs`, keyed by scene

`SaveSystem` serializes a single `GameSaveData` object (inventory,
unlocks, grid/tiles, drone position) via `JsonUtility.ToJson`, stored under
`PlayerPrefs.SetString`. The key itself is **computed from the active
scene name** (`SAVE_KEY_MAIN` = `"CodeFarm_Save_v1"` for normal gameplay,
`SAVE_KEY_SANDBOX` = `"CodeFarm_Save_Sandbox_v1"` when the active scene is
`"Sandbox"`) — this is the confirmed, deliberate isolation mechanism (per
the code's own comment) preventing sandbox experimentation from
overwriting real campaign progress.

### Progression gates → separate, direct `PlayerPrefs` keys, bypassing `SaveSystem` entirely

`LevelManager`'s `HighestLevel` (ADR-0002) and `TutorialManager`'s
`CF_TutorialDone` are raw `PlayerPrefs.SetInt`/`GetInt` calls, never routed
through `SaveSystem`'s JSON blob. **Confirmed rationale**: these values
need to be readable before/independent of `SaveSystem` being initialized
(e.g. `LevelSelectUI` checking which level cards to lock, before any
`GameManager`/`SaveSystem` flow has necessarily run in that scene) — the
same reasoning ADR-0002 already established for `HighestLevel`
specifically, extended here to the persistence layer as a whole design
pattern, not a one-off exception.

### Tile data uses delta encoding (only non-default tiles are saved)

`CollectSaveData()` skips any tile that's still default Grassland, has no
plant, and has no water — only genuinely modified tiles are added to
`data.tiles`. This keeps the JSON blob size roughly proportional to
"how much of the farm has been touched," not to grid size.

### Restore order is load-bearing

`ApplySaveData()` restores in a fixed order: Inventory → Unlocks → Grid/
Tiles → Drone position. Comment confirms this is intentional: unlocks must
be restored **before** grid/tile restoration because grid/drone behavior
(e.g. plant availability checks) depends on unlock state already being
correct.

## Alternatives Considered

### Alternative 1: Route progression gates through `SaveSystem`'s JSON blob too
- **Pros**: Single persistence mechanism, one mental model.
- **Cons**: Would require `SaveSystem`/`GameManager` to exist and have run
  before `LevelSelectUI` (a different scene, loaded independently) could
  determine lock state — a heavier cross-scene dependency for two simple
  values.
- **Rejection Reason**: Same reasoning as ADR-0002; restated here as the
  persistence-layer-wide pattern.

### Alternative 2: File-based save (JSON file on disk)
- **Pros**: Human-inspectable save files, no `PlayerPrefs` size
  limitations, standard practice on non-web platforms.
- **Cons**: Not WebGL-compatible without significant extra plumbing
  (IndexedDB bridging); this project explicitly targets browser play per
  the file's own header comment ("hoạt động trên WebGL").
- **Rejection Reason**: WebGL compatibility was a stated requirement;
  `PlayerPrefs` + `JsonUtility` satisfies it directly with no extra
  infrastructure.

## Consequences

### Positive
- Sandbox experimentation is fully isolated from real progress — a
  destructive test in Sandbox can never corrupt campaign save data.
- Progression gates remain trivially readable from any scene without a
  `GameManager`/`SaveSystem` dependency chain.
- Delta-encoded tiles keep save size reasonable regardless of grid size.

### Negative
- **Three separate persistence "documents" exist**: the main JSON blob,
  the sandbox JSON blob, and the raw progression keys — a future
  contributor needs this ADR (or ADR-0002) to understand why, since
  nothing in the code itself states the full picture in one place.
- **`GameSaveData.version` is written but never checked on load** — there
  is no migration path if the save schema changes; a schema change today
  would need a manual, ad hoc compatibility decision, not an automated one.
- No save-corruption recovery beyond a try/catch that logs and gives up —
  a corrupted `PlayerPrefs` string would silently fail to load with no
  player-facing recovery flow beyond `LevelSelectUI`'s existing "Reset
  Progress" button (which deletes all four keys deliberately, including
  the main save, per its own confirmed behavior documented in
  `design/gdd/level-progression.md`).

### Risks
- **Risk**: A future save-schema change (new field, changed tile data)
  has no migration path — old saves would either silently lose the new
  field (harmless, `JsonUtility` defaults missing fields) or, in a
  breaking case, fail to parse.
  **Mitigation**: None implemented; `version` field exists as a hook for
  this but is currently inert. Flagged as a real gap, not solved here.

## GDD Requirements Addressed
`design/gdd/game-state-save.md` (this session) — player-facing save/load
behavior (auto-save timing, Reset Progress button) this ADR implements
the persistence architecture for.

## Performance Implications
- **CPU**: Auto-save every 60s plus on-quit and on-level-complete triggers
  — `JsonUtility.ToJson` on a small-to-moderate object graph, negligible
  cost at this game's data scale.
- **Memory**: Bounded by delta-encoded tile count, not grid size.
- **Load Time**: Not applicable — synchronous `PlayerPrefs` read at scene
  start.

## Migration Plan
Not applicable — documents an existing, already-shipped implementation.

## Validation Criteria
- Sandbox mode save/load never reads or writes the main campaign save key.
- Loading a save restores unlocks before grid/tile state (order-dependent
  correctness).
- A save with no modified tiles produces an empty (not error-causing)
  `tiles` list.

## Related Decisions
- ADR-0002 (Reactive Objective Tracking + PlayerPrefs Unlock Gating) —
  established the pattern this ADR extends to the full persistence layer.
