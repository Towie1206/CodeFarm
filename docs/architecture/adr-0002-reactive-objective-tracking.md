---
status: reverse-documented
source: Assets/Scripts/Level/LevelManager.cs
date: 2026-08-01
verified-by: Nguyen Cong Bang
---

> **Note**: This document was reverse-engineered from the existing implementation
> via `/reverse-document`. See `design/gdd/level-progression.md` for the
> player-facing design this decision implements.

# ADR-0002: Event-Driven Objective Tracking + PlayerPrefs for Unlock Gating

## Status
Accepted (already implemented and shipping)

## Date
2026-08-01 (decision predates this document)

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6000.5.6f1 |
| **Domain** | Level/Core |
| **Knowledge Risk** | LOW — `PlayerPrefs`, `Action` delegates, and `MonoBehaviour.Update()` are long-stable APIs unaffected by the 6.5 knowledge gap. |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | None |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | ADR-0001 (Scripting Interpreter) — `OnFinished`/`OnCodeRun` events this ADR subscribes to are defined there |
| **Enables** | Future ADR for `SaveSystem`'s broader persistence model should reference this one for why `HighestLevel` specifically lives outside it |
| **Blocks** | None |

## Context

### Problem Statement
`LevelManager` must track progress toward multiple, differently-typed
objectives (`Collect`, `HarvestCount`, `PlantTypes`, `RunScript`,
`ScriptLines`) driven by state changes in three independent systems
(`InventorySystem`, `ScriptingEngine`, `Drone`), and must persist which
levels are unlocked across play sessions.

### Constraints
- Objective state can change from multiple different triggers per frame
  (e.g. a harvest both changes inventory AND fires `NotifyHarvest`)
- Level unlock-gating is a single, simple, always-needed value
  (`HighestLevel`) that must be readable before any level even loads
  (`LevelSelectUI` checks it to decide which cards are locked)
- `GameManager.SaveGame()` already exists as a broader save mechanism for
  farm/economy state (see Game State / Save Management system, next in the
  backfill order)

## Decision

### Objectives are updated reactively via events, never polled

`LevelManager` subscribes to `InventorySystem.OnItemChanged`,
`ScriptingEngine.OnFinished`, `ScriptingEngine.OnCodeRun`, and receives a
direct method call from `Drone.DoHarvest()` (`NotifyHarvest`) — there is no
`Update()`-loop polling of objective state. Each handler filters to only
the objectives it's relevant to (`obj.completed` early-out, type-matching)
and calls a shared `CheckObjective()`.

**Rationale**: objective types map cleanly to distinct source-system
events (an inventory objective only ever changes because inventory
changed; a script-line-count objective only ever changes because code was
run) — polling would mean re-deriving state every frame for something that
only actually changes on discrete triggers. The event model also keeps
`LevelManager` decoupled from *how* each source system decides to notify,
only *that* it does.

### `HighestLevel` unlock gate uses `PlayerPrefs` directly, bypassing `SaveSystem`

`CompleteDelay()` writes `PlayerPrefs.SetInt("HighestLevel", next)`
directly, separate from the `GameManager.Instance.SaveGame()` call made
in the same method. This is a **confirmed split, not an oversight** — see
`design/gdd/level-progression.md`'s "Progression Persistence" section,
already reverse-documented and confirmed with the project owner in an
earlier session. `PlayerPrefs` was chosen specifically because level-unlock
state must be trivially readable (`LevelManager.IsLevelUnlocked` /
`LevelSelectUI`) without needing the full save/load machinery to be
initialized first — it's the one piece of progression state simple and
foundational enough to not need `SaveSystem`'s general-purpose format.

## Alternatives Considered

### Alternative 1: Poll objective state every frame in `Update()`
- **Pros**: Simpler mental model, one code path instead of four event
  subscriptions.
- **Cons**: Re-checks state that hasn't changed on the vast majority of
  frames; couples `LevelManager` to needing direct references/polling
  logic for every source system's internals rather than a narrow event
  contract.
- **Rejection Reason**: No actual benefit over the event model for this
  game's update frequency, and event-driven checking is already the
  pattern the ScriptingEngine/InventorySystem side established (both
  already expose events for this exact purpose).

### Alternative 2: Route `HighestLevel` through `SaveSystem` instead of `PlayerPrefs`
- **Pros**: Single persistence mechanism for all progression state,
  simpler mental model of "one save file."
- **Cons**: Would require `SaveSystem` to be loaded/initialized before
  `LevelSelectUI` can determine which levels to show as locked — a
  heavier dependency for a single integer value that needs to be readable
  as early and simply as possible.
- **Rejection Reason**: Already confirmed in `design/gdd/level-progression.md`
  as a deliberate split; restated here as the architectural rationale.

## Consequences

### Positive
- Objective updates are cheap and only happen on real state changes.
- `HighestLevel` is trivially readable from any scene without needing
  `SaveSystem` initialized.

### Negative
- **Two separate persistence mechanisms exist side by side**
  (`PlayerPrefs` for `HighestLevel`/`CF_TutorialDone`, `SaveSystem` for
  broader state) — a future contributor unfamiliar with this ADR could
  reasonably assume all progression lives in one place. Mitigated by this
  document and the cross-reference in `design/gdd/level-progression.md`.
- Four separate subscription points (`OnItemChanged`, `OnFinished`,
  `OnCodeRun`, direct `NotifyHarvest` call) means adding a new
  `ObjectiveType` in the future requires knowing which existing event (or
  a new one) should drive it — there's no single "objective evaluation"
  entry point to extend.

### Risks
- **Risk**: A future objective type that doesn't cleanly map to an
  existing event (e.g. something time-based or derived from multiple
  systems at once) won't fit this model without either overloading an
  existing event or adding polling as a special case.
  **Mitigation**: None currently needed — flagged for whoever designs the
  next new `ObjectiveType`.

## GDD Requirements Addressed
`design/gdd/level-progression.md` — Objective Types, Level Completion Flow,
and Progression Persistence sections are the player-facing design this ADR
implements the architecture for.

## Performance Implications
- **CPU**: Negligible — event handlers only run on actual state-change
  triggers, not every frame (except the timer countdown, which is a
  simple `Update()` `TimeRemaining -=` and not objective-related).
- **Memory**: Negligible — a `HashSet<EntityType>` and an `int` counter
  per level for `PlantTypes`/`HarvestCount` tracking.

## Migration Plan
Not applicable — documents an existing, already-shipped implementation.

## Validation Criteria
- Completing an objective's trigger condition (e.g. collecting enough of
  an item) updates its progress without requiring any other action.
- `HighestLevel` persists across scene reloads and app restarts via
  `PlayerPrefs`, independent of whether `GameManager.SaveGame()` has ever
  been called.

## Related Decisions
- ADR-0001 (Scripting Interpreter) — source of the `OnFinished`/`OnCodeRun`
  events this system consumes.
