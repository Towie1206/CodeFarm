---
status: reverse-documented
source: Assets/Scripts/UI/GameUI.cs
date: 2026-08-01
verified-by: Nguyen Cong Bang
---

# Code Editor & Script HUD Design

> **Note**: This document was reverse-engineered from the existing implementation
> via `/reverse-document`. Visual direction for this screen is governed by
> `design/art/art-bible.md` Section 7 (UI/HUD Visual Direction).

## Overview

The primary gameplay screen: a multi-line code input, Run/Stop buttons, a
scrolling log/print output box, and an inventory readout. This is the
screen the player spends the most time in — where the "write code, watch
it run" loop actually happens.

## Player Fantasy

This screen *is* the code editor fantasy — real multi-line text input, Tab
= 4 spaces, error-line highlighting. It's built to feel like a genuine
(if minimal) code editor, not a stylized puzzle-piece interface, per
Pillar 2 ("real code, not blocks").

## Detailed Rules

### Code input is a real multi-line editor with editor conventions

`TMP_InputField.LineType.MultiLineNewline`, word-wrap explicitly disabled
(so 1 logical line always = 1 display line, required for error-highlight
positioning math), Tab key inserts 4 spaces at cursor.

### Error line highlighting is computed, not authored

On `OnError`, the message's `"at line N"` is regex-extracted, the code
editor's caret jumps to that position, and a translucent red bar is drawn
as a sibling (not child) of the text component, positioned via TMP's own
line-info metrics — this avoids the render-order bug a child element would
have (see the file's own documented bug-fix history for both the
parenting and the "select-all-on-focus" issues this required working
around).

### Log output shows both player prints and system messages, capped at N lines

A `Queue<string>` capped at `maxLines` (default 8, `[2,20]` range) holds
`[RUN]`/`[STOP]`/`[DONE]`/`ERR: ...` system messages and `>> ` -prefixed
player `print()` output together, oldest lines drop off the top.

### Inventory readout only shows nonzero items, single text block

`RefreshInventory()` iterates all `ItemType` values, only including ones
with `amt > 0`, joined as `ItemName: amount` lines — deliberately not a
grid/icon layout (see `design/art/art-bible.md` Section 7.3's flagged
iconography-production TODO for what this could become).

## Formulas

No gameplay formulas — this is a pure presentation/input layer over
`ScriptingEngine`/`InventorySystem` state (see
`design/gdd/scripting-engine.md`, `design/gdd/inventory-economy.md`).

## Edge Cases

- **richText is explicitly disabled on both the code input and log text**
  — confirmed deliberate: a player's `print("x < 10")` containing `<`/`>`
  characters would otherwise be misinterpreted as TMP rich-text tags,
  corrupting the display.
- **Run/Stop buttons' `interactable` state tracks `scriptingEngine.IsRunning`
  every frame** (in `Update()`, not event-driven) — the one polling
  exception in an otherwise event-heavy UI layer, likely because button
  interactability needs to be continuously accurate against a value that
  can change from outside this class's direct control.
- **Error highlight positioning depends on TMP's `ForceMeshUpdate()`**
  being called before reading line-info — wrapped in try/catch per the
  file's own comment, since exact position depends on font metrics that
  could need per-font tuning.

## Dependencies

- **`ScriptingEngine`** — `OnError`/`OnFinished`/`OnPrint` drive this
  screen's entire log/error behavior; `Run()`/`Stop()` are called from
  button clicks. See `design/gdd/scripting-engine.md`.
- **`InventorySystem`** — `OnItemChanged` drives inventory text refresh.
- **`SoundManager`** — click/error sound cues on Run/Stop/error.
- **`LevelManager`** — injects `defaultCode` into `codeInput` on level
  load (via `LevelManager.SetCodeNextFrame`, a cross-file coupling
  documented in `design/gdd/level-progression.md`).
- **`TutorialManager`** — also writes directly into `codeInput` during
  tutorial steps (see `design/gdd/tutorial-system.md`), via
  `FindObjectOfType<GameUI>()` rather than a wired reference.
- **`design/art/art-bible.md` Section 7** — governs this screen's visual
  direction (typography, iconography, animation feel); not yet
  implemented against this file (see that document's flagged TODOs).

## Tuning Knobs

- `maxLines` (log length) — exposed in Inspector, `[2, 20]` range, default 8.
- Tab-insert width (4 spaces) — hardcoded.
- Error-highlight color/alpha, panel colors — hardcoded, pending Art Bible
  Section 7 reconciliation (see that document).

## Acceptance Criteria

- A runtime or syntax error highlights the correct line and moves the
  caret there.
- `print()`/`quick_print()` output appears in the log box prefixed `>> `,
  distinguishable from system messages.
- Only items with a nonzero amount appear in the inventory readout.
- Run button disables and Stop button enables while a script is executing,
  and vice versa when idle.

## Follow-Up / Open Items

- This screen is the primary target of `design/art/art-bible.md`'s
  Section 7 implementation TODOs (typography hierarchy, real iconography,
  the Drone-Cyan "script running" indicator described there) — none of
  those are implemented in this file yet.
- Inventory display remains flat text, not the icon-based layout the Art
  Bible's iconography direction implies — tracked there, not a new finding
  here.
