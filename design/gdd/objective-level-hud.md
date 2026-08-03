---
status: reverse-documented
source: Assets/Scripts/UI/ObjectiveUI.cs
date: 2026-08-01
verified-by: Nguyen Cong Bang
---

# Objective/Level HUD Design

> **Note**: This document was reverse-engineered from the existing implementation
> via `/reverse-document`.

## Overview

Displays the current level's objectives with live progress bars, a
countdown timer (when applicable), and two full-screen overlays: "Level
Complete" (now including the story log fragment, see
`design/narrative/story-premise.md`) and "Time Up". Self-disables entirely
if no `LevelManager` is present (guards against leaking into scenes like
Tutorial that don't use this system).

## Player Fantasy

The scoreboard for "is my script working." Objectives are the concrete,
checkable proof that a script correctly applied the level's target
concept — this screen is where abstract code becomes visible progress.

## Detailed Rules

### One row per objective, driven entirely by `LevelManager` events

Each `Objective` gets a description text, a progress bar (`Image.fillAmount`),
and a `current/target` text. `RefreshRow()` recolors the bar/text green on
completion. See `design/gdd/level-progression.md` for what drives each
objective type's `current` value; this screen is a pure display layer over
that.

### Timer changes color as a warning, not just information

Under 10 seconds remaining, the timer text shifts to a red/orange warning
color — the one piece of proactive "something bad is about to happen"
signaling in this screen.

### Level Complete overlay is fixed-size, now carries the story log

The overlay card is a `VerticalLayoutGroup` with a fixed size (widened this
session from 260 to 330 height to accommodate the added log-fragment text
— see `design/narrative/story-premise.md`'s implementation). Shows concept
learned, level subtitle, and (if present) the recovered log fragment, then
three navigation buttons (Restart / Next Level / Level Select).

## Formulas

No original formulas — `Progress = clamp01(current/targetAmount)` is
defined and owned by `design/gdd/level-progression.md`; this screen only
renders it.

## Edge Cases

- **Self-disabling guard**: if `levelManager` is unassigned (e.g.
  accidentally left in a scene without one), the whole component
  deactivates itself in `Start()` rather than rendering broken/default
  text — confirmed deliberate per the file's own header comment.
- **The Level Complete overlay's fixed card size was already found
  under pressure once this session** — adding the log-fragment text
  required manually recalculating the card height rather than relying on
  auto-fit, since `VerticalLayoutGroup`'s `childControlHeight` respects
  each child's `LayoutElement` height, not actual text content length.
  Any future addition to this overlay's content needs the same manual
  height accounting.
- **Time Up overlay is explicitly non-punishing** — per the file's own
  "FIX" comment history, it offers Retry/Level-Select choices and
  confirms accumulated resources/unlocks are NOT lost, consistent with
  the game's educational, non-punishing failure design (see
  `design/gdd/level-progression.md`).

## Dependencies

- **`LevelManager`** — sole data source: `OnObjectiveUpdated`,
  `OnLevelComplete`, `OnTimeUp`, `OnTimerUpdated`. See
  `design/gdd/level-progression.md`.
- **`LevelData` / `LevelDef`** — `storyLog`, `subtitle`, `conceptTag`
  fields read directly for the Level Complete overlay text (see
  `design/narrative/story-premise.md`).
- **`SoundManager`** — level-complete/time-up sound cues.
- **`design/art/art-bible.md` Section 7** — governs eventual visual
  direction; not yet implemented against this file.

## Tuning Knobs

- Timer warning threshold (`10s`) — hardcoded.
- `CompleteDelay` (`0.5s` before the overlay appears, owned by
  `LevelManager`, not this file) — see
  `design/gdd/level-progression.md`'s existing Tuning Knobs entry.
- Overlay card sizes (`360×330`, message box height `130`) — hardcoded,
  manually tuned this session to fit the added log-fragment text.

## Acceptance Criteria

- Every objective's progress bar and text update immediately on the
  relevant `LevelManager` event, without needing a scene reload.
- The Level Complete overlay always shows the concept learned + subtitle,
  and additionally the story log fragment when `LevelDef.storyLog` is set.
- `ObjectiveUI` renders nothing and takes no action in a scene without a
  `LevelManager` assigned.

## Follow-Up / Open Items

- No new gaps found beyond what's already tracked in
  `design/art/art-bible.md` (visual direction) and
  `design/narrative/story-premise.md` (log-fragment display, already
  implemented this session).
