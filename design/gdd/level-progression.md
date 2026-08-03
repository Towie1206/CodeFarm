---
status: reverse-documented
source: Assets/Scripts/Level/LevelManager.cs, Assets/Scripts/Level/LevelData.cs, Assets/Scripts/Level/TutorialManager.cs
date: 2026-08-01
verified-by: Nguyen Cong Bang
---

# Level & Objective Progression System

> **Note**: This document was reverse-engineered from the existing implementation
> via `/reverse-document`. It captures current behavior and design intent
> clarified with the user. Some sections are marked incomplete where
> implementation is partial or intent was still open.

## Overview

CodeFarm teaches programming and object-oriented design concepts through a
sequence of farming-automation levels. Each level introduces exactly one
CS/OOP concept (Sequence, Loop, Function, Variable, Polymorphism, Inheritance,
OOP Design) and gates progress behind objectives that can only realistically
be completed by applying that concept in the player's script. Progress
(unlocked levels, and the shared resource economy) persists across the whole
game rather than resetting per level.

## Player Fantasy

The player is a programmer-farmer: they don't directly control the Drone by
hand, they *write code* that the Drone executes autonomously. The satisfying
loop is watching a script you wrote run correctly and unattended — the
fantasy escalates from "I told it what to do once" (Sequence) to "I told it a
rule it follows forever" (Loop) to "I built reusable, composable farm logic"
(Function → Variable → Polymorphism → Inheritance → OOP Design). Each level's
`conceptExplain` text explicitly names the CS concept being taught and ties it
back to a real OOP idea (e.g. "mỗi cây là một Object có State riêng" — every
plant is an Object with its own State), reinforcing that this is a
programming-education game wearing a farming-game skin.

## Detailed Rules

### Core design pillar: one concept per level

Confirmed as the game's central design pillar, not an incidental pattern. The
level progression *is* the curriculum. Each `LevelDef.conceptTag` maps 1:1 to
a level and is taught through the objective + `defaultCode` + `hint` +
`conceptExplain` together:

| Level | Concept | Taught via |
|---|---|---|
| 0 (Tutorial) | SEQUENCE | Step-by-step scripted onboarding (see "Tutorial is a separate system" below) — not driven by this LevelDef entry |
| 1 | LOOP | Timed level (90s) forces `while True:` over manual command spam |
| 2 | FUNCTION | Objective requires ≥1 `def` in the submitted script (`ScriptLines`); a Trees Research goal makes its prerequisite explicit and the example keeps one Grass column for the next unlock's Hay economy |
| 3 | VARIABLE | `defaultCode` assigns live Hay/Wood inventory values before the crop decision, partitions Bush/Grass/Carrot columns, and requires both two assignments and Carrots Research |
| 4 | POLYMORPHISM | Sunflowers Research makes the fourth crop explicit; one column-based `farm_tile()` handles Bush, Grass, Carrot and Sunflower and earns Power |
| 5 | INHERITANCE | Pumpkin and Cactus Research are explicit; `measure()` reads Sunflower `Petals` and Cactus `Size`, then the Cactus column uses `swap()` to make a 25-Cactus chain harvest |
| 6 | OOP DESIGN | Open-ended: player designs their own zone-based farm logic; no single "correct" `defaultCode` pattern enforced beyond example |

Concept order is fixed and sequential — levels unlock strictly in order via
`HighestLevel` (see Progression Persistence below), so the curriculum cannot
be taken out of order in normal play.

### Objective types

An `Objective` has a `type`, `description`, optional `targetItem` (for
`Collect`) or `targetUnlock` (for `ResearchUnlock`), and `targetAmount`.
Progress (`current`) is driven by different
event sources depending on type — objectives are *reactive*, not polled:

| Type | Driven by | Behavior |
|---|---|---|
| `Collect` | `InventorySystem.OnItemChanged` | Tracks a specific `ItemType` count against `targetAmount`. Also **resynced immediately on level load** against current inventory (not left at 0) — see Edge Cases. |
| `HarvestCount` | `Drone.DoHarvest()` → `LevelManager.NotifyHarvest()` | Counts total harvest actions regardless of plant type. |
| `PlantTypes` | Same `NotifyHarvest()` call | Counts *distinct* `EntityType`s harvested at least once (via a `HashSet<EntityType>`), not harvest count. |
| `RunScript` | `ScriptingEngine.OnFinished` | Binary — completes the first time a script finishes running (any script, not a specific one). |
| `ScriptLines` | `ScriptingEngine.OnCodeRun` | Counts `FuncDefNode`s in the parsed AST, including nested functions. Only a syntactically valid submission is assessed. |
| `VariableAssignments` | `ScriptingEngine.OnCodeRun` | Counts `AssignNode` and `AugAssignNode` statements in the parsed AST, including those in functions and control-flow bodies. Level 3 uses it to require the Hay and Wood variables. |
| `ScriptFunctionCalls` | `ScriptingEngine.OnCodeRun` | Counts named `CallNode`s in valid parsed source, including calls in conditions, assignments and arguments. Level 5 requires a real `measure()` call; comments and invalid code never count. |
| `ResearchUnlock` | `UnlockSystem.OnUnlockChanged` | Tracks the level of one `targetUnlock`; it is also synchronized on level load so an unlock restored from save completes its matching prerequisite immediately. |

An objective is marked `completed = true` once `current >= targetAmount`
(and `current` is clamped to `targetAmount`, never overshoots). Every
objective update fires `OnObjectiveUpdated` (consumed by `ObjectiveUI` for
the progress-bar display) and re-checks whether *all* objectives on the
current level are complete.

### Level completion flow

When all objectives on the current level are `completed`:
1. `IsComplete` is set, the timer (if any) stops.
2. After a fixed 0.5s delay (`CompleteDelay`), the level-complete sound
   plays and `OnLevelComplete` fires (consumed by UI for the completion
   overlay).
3. `HighestLevel` in `PlayerPrefs` is bumped to `CurrentLevel.id + 1` if the
   new value is higher than what's stored — this is the sole progression
   gate (see Progression Persistence).
4. The game auto-saves via `GameManager.Instance.SaveGame()`.

### Progression persistence

- `PlayerPrefs.GetInt("HighestLevel", 0)` is the single source of truth for
  which levels are unlocked. `LevelManager.IsLevelUnlocked(id)` allows level 0
  unconditionally and any `id <= highest` otherwise.
- Completing a level only ever raises `HighestLevel`, never lowers it —
  replaying an already-completed level doesn't regress unlock state.
- `RestartLevel()` reloads the same scene with the same `SelectedLevelId`;
  `GoToNextLevel()` loads `CurrentLevel.id + 1` if it exists in `LevelData.All`,
  otherwise routes to the `LevelSelect` scene (i.e. level 6 is currently the
  last level).

### Persistent, cross-level resource economy (deliberate)

Confirmed as deliberate long-term design: resources (Hay, Wood, Carrot, etc.)
are a single continuous economy across the entire game, not reset per level.
`LoadLevel()` explicitly does **not** touch inventory — only objective
progress (`current`/`completed`) is reset per level. The player experiences
one persistent farm they build up across the whole level sequence, not
discrete per-level economies.

### Timer (currently Level-1-specific, by design)

Confirmed intent: the 90-second timer on Level 1 (the LOOP level) exists
specifically to make manual command-spamming infeasible within the time
limit, pressuring the player toward `while True:` — a pedagogical device
tied specifically to teaching loops, not a general difficulty mechanic
planned for other levels. No other level currently sets `timeLimit`. When a
timer expires: the running script is force-stopped
(`scriptingEngine.Stop()`), a time-up sound and `OnTimeUp` event fire, and
the level does *not* complete even if objectives were close — the player must
restart.

### Tutorial is a separate system, not driven by this LevelDef

`TutorialManager` (in the `Tutorial` scene) is a self-contained, hand-scripted
8-step onboarding sequence (welcome → UI tour → first script run → explain
SEQUENCE → introduce `while` loop → collect-10-Hay condition-gated step →
debug literacy → wrap-up) with its own step-advance UI, its own `PlayerPrefs["CF_TutorialDone"]`
flag, and its own unlock of `HighestLevel` to at least `1` on completion. It
explicitly does **not** use `LevelManager` or `ObjectiveUI` — this is stated
directly in both files' header comments.

`LevelData.All` separately contains a full `LevelDef` with `id = 0`,
`sceneName = "Tutorial"`, its own three objectives (`RunScript`,
`HarvestCount` ×5, `Collect` 10 Hay), and its own `defaultCode`. **Confirmed:
this entry is dead/legacy data** — it would only be reachable if something
set `LevelManager.startLevelId` (or `SelectedLevelId`) to `0` and loaded the
`Tutorial` scene with a `LevelManager`/`ObjectiveUI` present, which the actual
Tutorial scene setup does not do. It is not currently reachable through normal
play.

## Formulas

- **Objective progress**: `Progress = clamp01(current / targetAmount)` when
  `targetAmount > 0`, else `0`.
- **ScriptLines count**: `defCount = number of FuncDefNode instances in the
  parsed AST`, including nested function bodies.
- **VariableAssignments count**: `assignmentCount = number of AssignNode or
  AugAssignNode instances in the parsed AST`, including nested control-flow
  and function bodies.
- **ScriptFunctionCalls count**: `callCount(name) = number of parsed CallNode`
  instances whose callee is that name, including nested expressions and
  control flow. Level 5's `measure` objective needs one or more.
- **ResearchUnlock progress**: `current = NumUnlocked(targetUnlock)`, updated
  after every Research purchase/restore and clamped to `targetAmount`.
- **Distinct-plant-type count** (`PlantTypes` objective):
  `current = |{ entityType : entityType harvested at least once this level }|`
  (set cardinality, harvest count doesn't matter beyond first occurrence).
- **Level unlock gate**: `IsLevelUnlocked(id) = (id == 0) OR (id <= HighestLevel)`.

## Edge Cases

- **Resuming a level with pre-existing inventory** (e.g. replaying an earlier
  level, or returning to a level after progressing): `Collect` objectives are
  explicitly resynced against current inventory *immediately* on `LoadLevel()`
  (not left at 0 until the next harvest). This was an explicit bug fix
  captured in code comments — without it, a player with 57 Hay restarting a
  "collect 30 Hay" level would see "0/30" until they harvested again,
  appearing broken.
- **Invalid scripts do not advance code objectives**: `OnCodeRun` is emitted
  only after lexing and parsing succeed. `LevelManager` then traverses a fresh
  parsed AST, so comments, string literals, and invalid submissions cannot
  count as functions or variable assignments.
- **Returning to a level after buying its technology**: `ResearchUnlock`
  objectives immediately read the existing saved Research level on
  `LoadLevel()`, rather than asking the player to make an impossible duplicate
  purchase.
- **Dead Pumpkins in a repair script**: `get_entity_type()` reports
  `Entities.DeadPumpkin` for a failed Pumpkin, rather than hiding it as a
  normal Pumpkin. A script can therefore use `plant(Entities.Pumpkin)` to
  repair exactly that tile.
- **Timer expiring exactly as objectives complete**: `Update()` checks
  `TimeRemaining <= 0f` and time-up handling *before* any final objective
  check from that frame's actions would run through `CheckObjective` — the
  order of operations means a very-last-instant completion could plausibly
  race with time-up, though this hasn't been confirmed as an observed bug.
- **`GoToNextLevel()` past the last level**: routes to `LevelSelect` instead
  of erroring — level 6 (OOP DESIGN) is treated as the current end of content.
- **Multiple objectives of the same type on one level**: the event handlers
  loop over *all* incomplete objectives on the level and update every
  matching one — e.g. two `Collect` objectives for different items both
  update correctly from a single `OnItemChanged` event, since each checks
  `obj.targetItem == item` independently.

## Dependencies

- **`ScriptingEngine`** — `RunScript`/`ScriptLines`/`VariableAssignments`/
  `ScriptFunctionCalls`
  objectives and the timer's
  force-stop depend on its `OnFinished`/`OnCodeRun` events and `Stop()` method.
  See `docs/architecture/adr-0001-scripting-interpreter.md` for that system's
  design.
- **`InventorySystem`** — `Collect` objectives depend on `OnItemChanged`;
  the persistent cross-level economy design depends on this system never
  being reset by `LevelManager`.
- **`UnlockSystem`** — `ResearchUnlock` objectives depend on
  `OnUnlockChanged` and its current stored Research levels.
- **`GridManager`** — level load resizes the grid (`gridManager.Resize`) if
  `LevelDef.worldSize` differs from the current world size.
- **`Drone`** — `NotifyHarvest()` is called directly from `Drone.DoHarvest()`,
  a direct coupling (not an event) between the two systems.
- **`GameManager`** — level completion triggers `GameManager.Instance.SaveGame()`
  for auto-save.
- **`ObjectiveUI`** — the player-facing consumer of `OnObjectiveUpdated`,
  `OnLevelComplete`, `OnTimeUp`, `OnTimerUpdated`; self-disables if no
  `LevelManager` is assigned (guards against being left in a scene like
  Tutorial that doesn't use this system).
- **`SceneLoader`** — navigation (`GoToNextLevel`, `RestartLevel`,
  `GoToLevelSelect`) delegates scene loading to this system.
- **`PlayerPrefs`** — sole persistence mechanism for `HighestLevel` (level
  unlock gate) and (in `TutorialManager`) `CF_TutorialDone`. No save-file
  system is involved in progression gating specifically (separate from
  `GameManager.SaveGame()`, which persists broader game state).

## Tuning Knobs

- `LevelDef.targetAmount` per objective (currently: 1–100 depending on level
  and item).
- `LevelDef.timeLimit` (currently only set on Level 1: 90s; `0` = untimed
  elsewhere).
- `LevelDef.worldSize` (grid size per level: 3 → 3 → 3 → 4 → 4 → 5 → 6,
  generally increasing with level).
- Level completion delay before firing `OnLevelComplete` (`CompleteDelay`):
  hardcoded `0.5f`, not currently exposed as a per-level or global config
  value.
- Objective descriptions, hints, and `conceptExplain` text: currently
  hardcoded per-level in `LevelData.cs`, not externalized to a data file —
  worth flagging against the project's coding standard that "gameplay values
  must be data-driven," though these are narrative/instructional text rather
  than balance-sensitive numeric values.

## Acceptance Criteria

- A level's objectives all begin at `current = 0, completed = false` on load,
  except `Collect` objectives, which immediately reflect current inventory.
- Completing all objectives on a level triggers `OnLevelComplete` exactly
  once (guarded by `IsComplete` flag) and persists `HighestLevel` correctly.
- A level with `timeLimit > 0` force-stops the running script and fires
  `OnTimeUp` when the timer reaches 0, without completing the level.
- Levels can only be played in order — `IsLevelUnlocked(id)` returns `false`
  for any `id` beyond `HighestLevel + 1`... (except level 0, always unlocked).
- `ScriptLines` and `VariableAssignments` correctly count their respective
  AST node types only after a syntactically valid submission; `ResearchUnlock`
  completes after the exact listed unlock is bought or restored.
- `ScriptFunctionCalls` recognizes a real matching API call inside valid AST
  source and never accepts a comment or malformed call as progress.

## Follow-Up / Open Items

- The dead `id = 0` `LevelDef` entry in `LevelData.All` should probably be
  removed or explicitly commented as unused/legacy, since it currently reads
  as live content but isn't reachable through the actual Tutorial scene flow.
- `CompleteDelay`'s hardcoded `0.5f` and the level `worldSize`/`timeLimit`
  progression could be pulled into `technical-preferences.md`-style tuning
  reference if balance work on level pacing begins.
