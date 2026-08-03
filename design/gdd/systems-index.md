# Systems Index: CodeFarm

> **Status**: Approved
> **Created**: 2026-08-01
> **Last Updated**: 2026-08-01
> **Source Concept**: design/gdd/game-concept.md

---

## Overview

CodeFarm is a mechanically-complete, code-first Production-stage game (a
Farmer Was Replaced clone teaching CS/OOP concepts). This index was built
**retroactively** — all 16 systems below are already implemented and
playable; the gap this index closed was documentation, not design. As of
this session, **all 16 systems have a GDD and/or ADR** (backfilled in
dependency order), giving `/architecture-review` and `/review-all-gdds` a
real baseline to check coverage/consistency against for the first time.
See `production/project-stage-report.md` for the original gap analysis
this responds to.

While backfilling, this pass also surfaced and (with the project owner's
sign-off) fixed one real dead-feature cleanup (`Loops`/`Variables` unlock
entries removed from the Research catalog — non-functional, confirmed
safe to remove without corrupting existing save data) and flagged 3
concrete bugs as separate background tasks (silent `plant()` failure
feedback, a stale Tutorial description, and a `PlantVisualizer` draw-call
performance issue) rather than fixing them inline, since code fixes are
out of scope for a documentation pass.

---

## Systems Enumeration

| # | System Name | Category | Priority | Status | Design Doc | Depends On |
|---|---|---|---|---|---|---|
| 1 | Grid & Tile System (inferred) | Core | MVP | Implemented, has GDD | `design/gdd/grid-tile-system.md` | — |
| 2 | Scripting Engine | Core | MVP | Implemented, has GDD + ADR | `design/gdd/scripting-engine.md` + `docs/architecture/adr-0001-scripting-interpreter.md` | — |
| 3 | Inventory & Resource Economy | Economy | MVP | Implemented, has GDD | `design/gdd/inventory-economy.md` | — |
| 4 | Drone Control | Gameplay | MVP | Implemented, has GDD | `design/gdd/drone-control.md` | Grid & Tile System |
| 5 | Plant/Entity System | Gameplay | MVP | Implemented, has GDD | `design/gdd/plant-entity-system.md` | Grid & Tile System |
| 6 | Level & Objective Progression | Progression | MVP | Implemented, has GDD + ADR | `design/gdd/level-progression.md` + `docs/architecture/adr-0002-reactive-objective-tracking.md` | Scripting Engine, Inventory, Drone, Grid |
| 7 | Research/Unlock System | Progression | Vertical Slice | Implemented, has GDD | `design/gdd/research-unlock-system.md` | Inventory |
| 8 | Game State / Save Management | Persistence | Vertical Slice | Implemented, has GDD + ADR | `design/gdd/game-state-save.md` + `docs/architecture/adr-0003-save-persistence-split.md` | Inventory, Research/Unlock, Level |
| 9 | Tutorial System (inferred) | Meta | MVP | Implemented, has GDD | `design/gdd/tutorial-system.md` | Scripting Engine, Drone, Inventory |
| 10 | Story/Narrative Log Layer | Narrative | Alpha | Implemented this session, has narrative doc (not a system GDD) | `design/narrative/story-premise.md` | Level & Objective Progression |
| 11 | Code Editor & Script HUD (inferred) | UI | MVP | Implemented, has GDD | `design/gdd/code-editor-hud.md` | Scripting Engine |
| 12 | Objective/Level HUD (inferred) | UI | MVP | Implemented, has GDD | `design/gdd/objective-level-hud.md` | Level & Objective Progression, Story/Narrative Log Layer |
| 13 | Level Select & Research UI (inferred) | UI | Vertical Slice | Implemented, has GDD | `design/gdd/level-select-research-ui.md` | Level & Objective Progression, Research/Unlock System |
| 14 | Main Menu & Navigation (inferred) | UI | MVP | Implemented, has GDD | `design/gdd/main-menu-navigation.md` | Game State / Save Management |
| 15 | Drone/Plant Visual Representation (inferred) | Presentation (custom category) | Full Vision | Implemented (current state), has GDD + Art Bible target direction | `design/gdd/drone-plant-visual-representation.md` + `design/art/art-bible.md` | Drone Control, Plant/Entity System |
| 16 | Audio System (inferred) | Audio | MVP | Implemented, has spec (pre-existing) | `design/audio/sfx-spec.md` | — |

---

## Categories

| Category | Description | Systems in this project |
|---|---|---|
| **Core** | Foundation systems everything depends on | Grid & Tile System, Scripting Engine |
| **Gameplay** | The systems that make the game fun | Drone Control, Plant/Entity System |
| **Progression** | How the player grows over time | Level & Objective Progression, Research/Unlock System |
| **Economy** | Resource creation and consumption | Inventory & Resource Economy |
| **Persistence** | Save state and continuity | Game State / Save Management |
| **UI** | Player-facing information displays | Code Editor & Script HUD, Objective/Level HUD, Level Select & Research UI, Main Menu & Navigation |
| **Audio** | Sound and music systems | Audio System |
| **Narrative** | Story and dialogue delivery | Story/Narrative Log Layer |
| **Meta** | Systems outside the core game loop | Tutorial System |
| **Presentation** (custom — not in the base template) | World-rendering/visual representation, distinct from menu/HUD UI | Drone/Plant Visual Representation |

---

## Priority Tiers

Unlike a pre-code project, every tier below is already **delivered** — these
tiers record which milestone each system entered the project (per
`design/gdd/game-concept.md`'s Scope Tiers table), not a forward build plan.
Design *urgency* here means GDD-backfill urgency, tracked separately in
Recommended Design Order below.

| Tier | Definition (as delivered) | Status |
|---|---|---|
| **MVP** | Core loop: script → Drone farms → objectives complete | ✅ Delivered |
| **Vertical Slice** | + Sandbox mode + Research/Unlock economy | ✅ Delivered |
| **Alpha** | + light narrative layer (story log fragments) | ✅ Delivered this session |
| **Full Vision** | + defined visual identity, more levels, tests | 🔲 Visual identity delivered (Art Bible); tests and additional levels not yet scoped |

---

## Dependency Map

### Foundation Layer (no dependencies)

1. Grid & Tile System — pure grid/tile data structure, nothing else needs to exist first
2. Scripting Engine (interpreter core) — a generic language interpreter; its game-command *bindings* depend on the systems below, but the lexer/parser/interpreter itself does not
3. Inventory & Resource Economy — standalone data store
4. Audio System — zero dependencies; called BY other systems rather than depending on them

### Core Layer (depends on foundation)

1. Drone Control — depends on: Grid & Tile System
2. Plant/Entity System — depends on: Grid & Tile System

### Feature Layer (depends on core)

1. Level & Objective Progression — depends on: Scripting Engine, Inventory, Drone Control, Grid & Tile System
2. Research/Unlock System — depends on: Inventory & Resource Economy
3. Game State / Save Management — depends on: Inventory, Research/Unlock System, Level & Objective Progression
4. Tutorial System — depends on: Scripting Engine, Drone Control, Inventory (parallel/duplicate of Level system for onboarding, not a subclass of it)
5. Story/Narrative Log Layer — depends on: Level & Objective Progression

### Presentation Layer (depends on features)

1. Code Editor & Script HUD — depends on: Scripting Engine
2. Objective/Level HUD — depends on: Level & Objective Progression, Story/Narrative Log Layer
3. Level Select & Research UI — depends on: Level & Objective Progression, Research/Unlock System
4. Main Menu & Navigation — depends on: Game State / Save Management
5. Drone/Plant Visual Representation — depends on: Drone Control, Plant/Entity System

### Polish Layer (depends on everything)

- None assigned — Audio is Foundation-layer (independent), not Polish, since nothing in this project depends on it existing first; it's simply low-priority to document.

---

## Recommended Design Order

Reflects GDD-**backfill** priority (dependency order + risk), confirmed by
the project owner. Independent systems at the same layer can be
reverse-documented in parallel.

| Order | System | Priority | Layer | Agent(s) | Est. Effort |
|---|---|---|---|---|---|
| 1 | Grid & Tile System | MVP | Foundation | unity-specialist / reverse-document | S |
| 2 | Scripting Engine | MVP | Foundation | unity-specialist / reverse-document | M |
| 3 | Inventory & Resource Economy | MVP | Foundation | game-designer / reverse-document | S |
| 4 | Drone Control | MVP | Core | game-designer / reverse-document | M |
| 5 | Plant/Entity System | MVP | Core | systems-designer / reverse-document | M |
| 6 | Level & Objective Progression | MVP | Feature | — (GDD exists; needs ADR only) | S |
| 7 | Research/Unlock System | Vertical Slice | Feature | systems-designer / reverse-document | M |
| 8 | Game State / Save Management | Vertical Slice | Feature | technical-director / reverse-document (architecture) | M |
| 9 | Tutorial System | MVP | Feature | ux-designer / reverse-document | S |
| 10 | Story/Narrative Log Layer | Alpha | Feature | — (narrative doc exists; no system GDD needed, data-only addition) | S |
| 11 | Code Editor & Script HUD | MVP | Presentation | unity-ui-specialist / reverse-document | S |
| 12 | Objective/Level HUD | MVP | Presentation | unity-ui-specialist / reverse-document | S |
| 13 | Level Select & Research UI | Vertical Slice | Presentation | unity-ui-specialist / reverse-document | S |
| 14 | Main Menu & Navigation | MVP | Presentation | unity-ui-specialist / reverse-document | S |
| 15 | Drone/Plant Visual Representation | Full Vision | Presentation | technical-artist (implement Art Bible Sections 5-6) | L |
| 16 | Audio System | MVP | Foundation | sound-designer / reverse-document | S |

---

## Circular Dependencies

None found.

---

## High-Risk Systems

| System | Risk Type | Risk Description | Mitigation |
|---|---|---|---|
| Scripting Engine | Technical | 0% automated test coverage on interpreter safety valves (infinite-loop detection, recursion depth, range caps) — a regression here breaks every level silently. Flagged BLOCKING-gate per `coding-standards.md`. | Run `/test-setup`, prioritize interpreter unit tests before further scripting-language features are added |
| Level & Objective Progression | Technical | `RunLearningObjectives` covers AST-based function/assignment objectives and invalid syntax, but objective completion, inventory resync, and timer races still lack broad automated coverage. | Expand editor smoke coverage for `CheckObjective`, resource resync, and the timer boundary alongside Scripting Engine tests. |
| Drone/Plant Visual Representation | Scope | Implementing the Art Bible (9 sections, including a real production-scope increase for discrete plant growth-stage meshes) is a genuinely large lift (L) compared to every other backfill item (S/M) | Treat as its own mini-project, not a single reverse-document pass; the Art Bible's own flagged implementation TODOs are the starting checklist |
| Game State / Save Management | Design | Split persistence model (`PlayerPrefs` for progression gating vs. separate `SaveSystem` for broader state) is an undocumented architectural decision already flagged in `project-stage-report.md` | Write the ADR before writing the GDD — the "why" needs to exist before the "how" |

---

## Progress Tracker

| Metric | Count |
|---|---|
| Total systems identified | 16 |
| Design docs started | 16 / 16 — full backfill complete this session |
| Design docs reviewed | 0 |
| Design docs approved | 0 (author-reviewed and written; no `/design-review` pass run yet) |
| MVP systems designed (GDD or ADR) | 11 / 11 |
| Vertical Slice systems designed | 3 / 3 |
| Alpha systems designed | 1 / 1 |
| Full Vision systems designed (current-state GDD; target direction not yet implemented) | 1 / 1 |

---

## Next Steps

- [x] Review and approve this systems enumeration, dependency map, and priority order
- [x] Backfill GDDs/ADRs for all 16 systems (this session) — 12 new GDDs, 2 new ADRs
      (ADR-0002, ADR-0003), 2 systems resolved via pre-existing docs
      (Level & Objective Progression's GDD, Audio's `sfx-spec.md`), 1 system
      intentionally left as narrative-doc-only (Story/Narrative Log Layer)
- [ ] Run `/design-review` on each completed GDD (none reviewed yet — written
      and cross-referenced, but not independently validated)
- [ ] Run `/gate-check pre-production` now that all MVP-tier systems (11 of 16)
      are documented
- [ ] Run `/review-all-gdds` for cross-system consistency now that a full GDD
      set exists
- [ ] Scope and begin implementing Art Bible Sections 5-9 against the
      Drone/Plant Visual Representation system (the one Full Vision /
      L-effort item — the last real gap between "documented" and "matches
      the intended visual identity")
- [ ] Pick up the 3 background tasks spawned this session (silent plant()
      failures, stale Tutorial Drone description, PlantVisualizer draw-call
      fix) and the small `UnlockType` cleanup already done (Loops/Variables
      removed from the Research catalog)
