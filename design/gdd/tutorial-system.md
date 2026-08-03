---
status: reverse-documented
source: Assets/Scripts/Level/TutorialManager.cs
date: 2026-08-01
verified-by: Nguyen Cong Bang
---

# Tutorial System Design

> **Note**: This document was reverse-engineered from the existing implementation
> via `/reverse-document`. It captures current behavior and design intent
> clarified with the user.

## Overview

A self-contained, hand-scripted 8-step onboarding sequence, entirely
separate from `LevelManager`/`ObjectiveUI` (confirmed explicitly in this
file's own header comment — the Tutorial scene does not use the main
level/objective system at all; see `design/gdd/level-progression.md`'s
note on the dead `id=0` `LevelDef` entry this system replaced).

## Player Fantasy

The first five minutes: go from "I've never seen this game" to "I just
wrote a `while True:` loop that farms for me" — the fastest possible path
to the core fantasy's first payoff.

## Detailed Rules

### Steps are a fixed linear sequence with three advance modes

Each `Step` has a `message`, optionally injects `code` into the editor,
and either: (a) has no `condition` — Next button always enabled, or (b)
has a `condition` — Next stays disabled until the condition is true
(checked every `0.25s` via `ConditionLoop`, not event-driven), or (c)
`autoAdvance` — proceeds automatically after a delay with no button at all
(not currently used by any of the 7 defined steps, but supported).

### The 8 steps teach, in order: welcome → UI tour → first Run → explain Sequence → introduce while-loop → collect-10-Hay gated step → debug literacy → wrap-up

Step 2 (first Run) gates on `scriptingEngine.OnFinished`. Step 5 (collect
Hay) gates on `InventorySystem.OnItemChanged` crossing 10 Hay. Both
conditions are captured via direct event subscription in `Start()`, then
*evaluated* by the polling `ConditionLoop` — an event sets a flag/value,
the loop reads it. This is a hybrid of ADR-0002's reactive pattern (source
data arrives via events) with simple polling (condition evaluation itself)
— reasonable for a short, linear 8-step sequence where the overhead is
negligible, unlike the many-objective, many-level system `LevelManager`
handles.

### Skip and Finish are equivalent (confirmed intentional)

The "Bỏ qua tutorial" (Skip tutorial) button calls the exact same
`Finish()` as completing the last step — both set `CF_TutorialDone = 1`,
unlock Level 1, and navigate to `LevelSelect`. There's no partial-credit
or different consequence for skipping.

### Completion writes directly to `PlayerPrefs`, matching the established pattern

`Finish()` sets `CF_TutorialDone` and (if not already ≥1) `HighestLevel =
1`, both raw `PlayerPrefs` calls — consistent with ADR-0002/ADR-0003's
established pattern of progression gates bypassing `SaveSystem`.

## Formulas

- **Condition poll rate**: `WaitForSecondsRealtime(0.25f)` — deliberately
  real-time (not scaled by `Time.timeScale`), so the tutorial doesn't
  freeze if the game is ever paused.
- No other formulas — this system has no numeric gameplay values, only
  step sequencing.

## Edge Cases

- **`autoAdvance` is implemented but unused** — the field and its
  `AutoAdvance()` coroutine exist in code but no current step sets
  `autoAdvance = true`. Dead-but-harmless capability, not a bug.
- **Hint text supports one template token**: `{hay}`, replaced with the
  live current Hay count — a hardcoded, single-purpose templating
  mechanism, not a general-purpose system.
- **`ConditionLoop` breaks out cleanly** once `_stepIdx` reaches the step
  count, avoiding a runaway coroutine after `Finish()` navigates away.

## Dependencies

- **`ScriptingEngine`** — `OnFinished` drives Step 2's condition; code
  injection (`SetEditorCode`) writes directly into `GameUI.codeInput`.
- **`InventorySystem`** — `OnItemChanged` drives Step 5's Hay-collection
  condition.
- **`GameUI`** — located via `FindObjectOfType<GameUI>()` (not a wired
  Inspector reference) to inject step code — a looser coupling than most
  other cross-system references in this codebase.
- **`CollapsibleUI`** — provides the collapsible tab wrapper around the
  tutorial bubble.
- **`SceneLoader`** — navigates to `LevelSelect` on `Finish()`.
- **`PlayerPrefs`** (`CF_TutorialDone`, `HighestLevel`) — see
  ADR-0002/ADR-0003 for why these bypass `SaveSystem`.

## Tuning Knobs

- Step count, message text, injected code, and conditions are all
  hardcoded in `DefineSteps()` — not data-driven, consistent with the
  same gap already flagged for `LevelData.cs` in
  `design/gdd/level-progression.md`.
- Condition poll interval (`0.25s`) — hardcoded.

## Acceptance Criteria

- A first-time player reaching the last step and clicking "Bắt đầu chơi!"
  (or skipping at any point) ends up in `LevelSelect` with Level 1
  unlocked and `CF_TutorialDone` set.
- Step 2 and Step 5's Next button stays disabled until their respective
  conditions (script ran / 10 Hay collected) are met.
- Re-entering the Tutorial scene after completion re-runs the full
  sequence (no "already done, skip entirely" short-circuit exists — see
  Follow-Up).

## Follow-Up / Open Items

The historical Step 0 content note below is resolved: the welcome text now
describes the visible quadcopter-style Drone rather than a yellow sphere.
It is retained only to document why the tutorial copy was changed.

- **Historical content bug (resolved)**: before the current implementation,
  Step 0 called the Drone a "hình cầu vàng trên màn hình" (yellow sphere).
  It now calls out the visible quadcopter; the original wording is retained
  here solely as the reason for the copy correction.
- No short-circuit exists for a player who somehow re-enters the Tutorial
  scene after `CF_TutorialDone` is already set — they'd replay the full
  sequence. Not currently reachable through normal navigation (Tutorial
  only loads once, pre-`LevelSelect`), so low priority, but worth knowing
  if a "replay tutorial" entry point is ever added to a menu.
