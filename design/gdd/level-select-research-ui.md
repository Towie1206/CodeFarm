---
status: reverse-documented
source: Assets/Scripts/UI/LevelSelectUI.cs, Assets/Scripts/UI/ResearchUI.cs
date: 2026-08-01
verified-by: Nguyen Cong Bang
---

# Level Select & Research UI Design

> **Note**: This document was reverse-engineered from the existing implementation
> via `/reverse-document`. Documented together — they're separate files but
> share a scene, a dark-theme visual language, and both gate on the same
> underlying persistence (unlock/level state).

## Overview

`LevelSelectUI` is the between-levels hub: a scrolling grid of level cards
color-coded by CS concept, showing lock/completed/current state. `ResearchUI`
is a toggleable panel (available in both LevelSelect and in-level scenes)
listing purchasable unlocks with live afford/insufficient/maxed states.

## Player Fantasy

The "home base" screens — where the player sees the whole curriculum laid
out, feels their progression (completed levels, purchased research), and
decides what to do next. Not moment-to-moment gameplay, but the meta-loop's
visible shape.

## Detailed Rules

### Level cards are manually laid out, not `GridLayoutGroup`-driven

Confirmed deliberate (per the file's own "v3" comment): an earlier
`GridLayoutGroup` + `ContentSizeFitter` approach produced content
height = 0 on the first frame when the whole UI is built by code; card
positions are now computed by hand from row/col index, guaranteeing
correct layout from frame one.

### Card state (Locked / Current / Completed) drives both visuals and interactivity

Locked cards show a lock icon and no play button. Current/Completed cards
show concept badge, title, subtitle, first objective preview, time limit
(if any), and a Play/Replay button — color-coded per `ConceptColors`
(a separate palette from the Art Bible's reserved meaning-colors, see
`design/art/art-bible.md` Section 7.5's explicit confirmation this is
intentional).

### Research panel recomputes affordability live, not just on open

`RefreshRows()` re-evaluates every row's cost/afford/max state whenever
inventory changes while the panel is open (`OnItemChanged` subscription
gated by `_open`), so a player watching the panel while their script
harvests resources sees buttons become affordable in real time.

### Reset Progress is the one shared destructive action between the two

`LevelSelectUI`'s footer "Reset Progress" button clears all persistence
keys (see `design/gdd/game-state-save.md`) behind a confirmation dialog —
`ResearchUI` itself has no destructive actions, only purchases.

## Formulas

No original formulas — level unlock state (`design/gdd/level-progression.md`)
and unlock costs/levels (`design/gdd/research-unlock-system.md`) are owned
elsewhere; both UIs are pure display/input layers.

## Edge Cases

- **Sandbox button lives in `LevelSelectUI`'s header, not the card grid**
  — confirmed deliberate placement so it doesn't participate in the
  level-order/lock logic the cards use (Sandbox is always available,
  unrelated to `HighestLevel`).
- **Research panel button color communicates 3 states with only 2 hues +
  gray** (green=afford, red=insufficient, gray=maxed) — flagged as a
  colorblind-safety gap already documented in
  `design/art/art-bible.md` Section 4.5/7.6, with a confirmed-worse
  finding: the button *label* never changes text either (always "Unlock"),
  so insufficient and maxed can look nearly identical once both are
  non-interactable. See that document's fix recommendation.
- **`ContentSizeFitter` + `LayoutRebuilder.ForceRebuildLayoutImmediate`
  is used in `ResearchUI` to fix the same first-frame sizing bug class**
  `LevelSelectUI` avoids by manual layout — two different fixes for the
  same underlying "code-built nested LayoutGroups don't size correctly on
  frame one" Unity issue, not yet unified into one shared pattern.

## Dependencies

- **`LevelData` / `LevelManager`** — card state, unlock gating (`HighestLevel`).
- **`UnlockSystem` / `InventorySystem`** — Research panel's entire data
  source. See `design/gdd/research-unlock-system.md`.
- **`SceneLoader`** — level selection, Sandbox entry, MainMenu return.
- **`ConfirmDialog`** — Reset Progress confirmation.
- **`design/art/art-bible.md`** — Sections 3-4 already establish these
  screens' current visual state is "close to acceptable" (per this
  session's earlier UI-polish discussion) relative to the newer,
  rawer `GameUI` screen.

## Tuning Knobs

- Card dimensions (`320×162`), grid columns (`2`), spacing/padding —
  hardcoded in `LevelSelectUI`.
- `ConceptColors` dictionary — hardcoded per-concept hues, confirmed
  intentionally separate from the Art Bible's Color System (Section 7.5).
- Research panel row height (`36`), panel width (`330`) — hardcoded.

## Acceptance Criteria

- A locked level's card shows no play button and cannot be entered.
- Completing a level updates its card to "Completed" state on next visit
  to `LevelSelect`, without requiring an app restart.
- Research panel buttons accurately reflect real-time affordability as
  inventory changes while the panel is open.
- Reset Progress requires explicit confirmation before clearing any data.

## Follow-Up / Open Items

- Research button label/color colorblind-safety fix is already tracked in
  `design/art/art-bible.md` — cross-referenced here, not duplicated as a
  new task.
- The two different code-built-layout first-frame-sizing workarounds
  (manual layout vs. `ForceRebuildLayoutImmediate`) could be unified into
  one shared helper if a third UI screen runs into the same class of bug —
  not urgent, noted for awareness.
