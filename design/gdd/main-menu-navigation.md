---
status: reverse-documented
source: Assets/Scripts/UI/MainMenu.cs
date: 2026-08-01
verified-by: Nguyen Cong Bang
---

# Main Menu & Navigation Design

> **Note**: This document was reverse-engineered from the existing implementation
> via `/reverse-document`.

## Overview

`MainMenu` is a dual-purpose component: the literal title-screen menu
(Start/Exit) in the `MainMenu` scene, and — via the same class attached in
gameplay scenes — the in-game Escape-key pause menu (Resume/Exit-to-menu/
Reset, plus a self-built volume slider). Confirmed one class serving two
roles rather than two separate components.

## Player Fantasy

Not fantasy-bearing — this is pure wayfinding and session control: get
into the game, get back out, adjust volume, wipe progress if wanted.

## Detailed Rules

### First-ever Start routes to Tutorial; every subsequent Start routes to LevelSelect

`StartGame()` checks `PlayerPrefs.HasKey("CF_HasPlayed")` — first play
ever sets it and loads Tutorial; any later play (even after a full
progress reset elsewhere, unless `CF_HasPlayed` itself is cleared) loads
LevelSelect directly.

### Escape toggles pause, driven by `Time.timeScale`

`PauseGame()` sets `Time.timeScale = 0f` (freezing plant growth, Drone
tweening — everything time-based) and shows `pausePanel`; `ResumeGame()`
restores `1f`. Confirmed this is real engine-level pause, not just a UI
overlay with gameplay still running underneath.

### Reset behavior is scene-aware (confirmed bug-fix, not original design)

`ResetDataAndStartGame()` detects whether the active scene is `"Sandbox"`
and deletes only the matching save key + returns to that same scene type
— per the file's own "FIX" comment, an earlier version hardcoded deleting
the main save and jumping to Tutorial regardless of which scene the
Reset button was pressed from, which meant resetting from Sandbox
destroyed the wrong data and misrouted the player.

### Volume slider is entirely self-built, no Editor setup required

Constructs the full Unity `Slider` hierarchy (Background/Fill Area/Fill/
Handle Slide Area/Handle) via code inside the pause panel — confirmed
deliberate per the file's comment: `SoundManager` bootstraps itself with
no scene-placed GameObject, so there was nowhere for a Inspector-wired
slider to live without this.

## Formulas

No original formulas — pure navigation/state-toggling logic.

## Edge Cases

- **Exiting to MainMenu always resets `Time.timeScale` to `1` first** —
  confirmed necessary: leaving it at `0` (if exiting while paused) would
  freeze the MainMenu scene itself, since `Time.timeScale` is global, not
  per-scene.
- **`ExitToMainMenu` auto-saves before leaving** — best-effort, guarded by
  a null-check on `GameManager.Instance` (won't crash if called from a
  scene without one, e.g. the MainMenu scene itself, where this same
  component's Exit button presumably isn't wired to this method — see
  Follow-Up).
- **`OpenPic()` exists but its purpose isn't evidenced elsewhere in this
  file** — a simple show/hide toggle for a `pic` GameObject, likely a
  credits/info image button; not connected to any other system.

## Dependencies

- **`SceneLoader`** — all navigation goes through this.
- **`GameManager`** — `SaveGame()` called on exit-to-menu.
- **`SoundManager`** — volume slider reads/writes `SoundManager.Instance.volume`.
- **`ConfirmDialog`** — Reset confirmation, shared pattern with
  `LevelSelectUI`'s own Reset button (see
  `design/gdd/level-select-research-ui.md`) — two independent
  implementations of the same confirm-then-delete-keys flow, not a shared
  helper.
- **`PlayerPrefs`** (`CF_HasPlayed`, plus the full reset key set) — see
  `design/gdd/game-state-save.md`.

## Tuning Knobs

- No numeric tuning knobs — this system is pure navigation/state control.
- Volume slider range is fixed `[0, 1]`, matching `SoundManager`'s own
  scale.

## Acceptance Criteria

- The very first "Start Game" press in a fresh install loads Tutorial;
  every subsequent press loads LevelSelect.
- Pressing Escape during gameplay pauses time and shows the pause panel;
  pressing it again resumes.
- Resetting from Sandbox only deletes Sandbox data and returns to
  Sandbox; resetting from the main campaign deletes campaign data and
  routes to Tutorial.
- Exiting to MainMenu never leaves `Time.timeScale` at `0`.

## Follow-Up / Open Items

- **Two independent Reset-confirmation implementations exist**
  (`MainMenu.ResetDataAndStartGame` and `LevelSelectUI.OnReset`) with
  overlapping but not identical key-deletion lists — worth a future pass
  to confirm both delete exactly the same key set, or consolidate into one
  shared method, so a future key addition doesn't need updating in two
  places and risk drifting out of sync.
- `OpenPic()`'s actual purpose (credits image? tutorial screenshot?) isn't
  evidenced in this file alone — worth a quick confirmation if this
  component is ever refactored, not urgent.
