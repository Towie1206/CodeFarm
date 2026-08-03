# Game Concept: CodeFarm

*Created: 2026-08-01*
*Status: Draft — retroactively authored from an already-built Production-stage
game (30 C# scripts, 7 playable levels, Sandbox mode). Not a pre-code
brainstorm; written to unblock `/art-bible` and give downstream skills
(`/map-systems`, `/architecture-review`) a baseline. See
`production/project-stage-report.md` for the gap this fills.*

---

## Elevator Pitch

> It's a farming-automation game where you never touch a single crop
> yourself — you write real code that a Drone executes, and each level
> teaches you exactly one programming concept (Sequence → Loop → Function →
> Variable → Polymorphism → Inheritance → OOP Design) while a light mystery
> about the farm's missing former engineer unfolds in the background.
>
> Test: "You write code, a Drone farms for you, and you're secretly learning
> object-oriented programming." — passes the 10-second test.

---

## Core Identity

| Aspect | Detail |
| ---- | ---- |
| **Genre** | Programming puzzle / automation sim (educational) |
| **Platform** | PC (Steam / Epic) |
| **Target Audience** | Beginner-to-intermediate programmers/students learning OOP; secondary: fans of automation-coding games (Farmer Was Replaced, Human Resource Machine audience) |
| **Player Count** | Single-player |
| **Session Length** | Not formally validated — current level structure (timers, objective sizes) implies ~15–30 min/level; needs a real playtest to confirm |
| **Monetization** | Not yet decided |
| **Estimated Scope** | Already in Production — 7 curriculum levels + Sandbox mode built and playable |
| **Comparable Titles** | Farmer Was Replaced (primary reference), Human Resource Machine, SpaceChem |

---

## Core Fantasy

You are a programmer-farmer: you don't move, plant, or harvest directly —
you write the logic, and a Drone carries it out. The satisfying loop is
watching code you wrote run correctly and unattended, escalating from "I
told it what to do once" (Sequence) to "I told it a rule it follows
forever" (Loop) to "I built reusable, composable farm logic" (Function →
Variable → Polymorphism → Inheritance → OOP Design).

*(Confirmed pillar in `design/gdd/level-progression.md`, carried over here
as the game's foundational fantasy.)*

---

## Unique Hook

It's like Farmer Was Replaced, **and also** it's structured as an explicit
CS curriculum: every level exists to teach exactly one OOP concept, gated
so the player can't progress without genuinely applying it — plus a light
mystery narrative (an abandoned farm, a memory-wiped Drone, recovered log
fragments) that rewards progress with story instead of leaving the loop
conceptless the way most automation-coding games do.

---

## Player Experience Analysis (MDA Framework)

### Target Aesthetics

| Aesthetic | Priority | How We Deliver It |
| ---- | ---- | ---- |
| **Challenge** (mastery) | 1 | Concept-gated objectives that can't be brute-forced — e.g. Level 2 requires a `def`, Level 1's timer forces `while True:` |
| **Discovery** (exploration) | 2 | New syntax/API surface each level (`measure()`, `get_entity_type()`...); story log fragments recovered on level completion |
| **Expression** (creativity) | 3 | Levels 4–6 are open-ended — no single "correct" script, player designs their own farm logic |
| **Fantasy** (role-play) | 4 | Programmer-farmer identity; Drone as an extension of the player's code |
| **Narrative** | 5 (light, deliberately not primary) | Mystery told via short text only, never blocking gameplay |
| **Sensation / Fellowship / Submission** | N/A | Not primary design goals for this game |

### Key Dynamics

- Players will iterate on scripts after failure (error line highlighting +
  log output are built specifically to support this loop).
- Players will refactor earlier levels' code into reusable functions once
  they learn `def` (Level 2+), rather than rewriting from scratch.
- Players will over-engineer Sandbox mode once systems (Research/Unlock)
  give them enough resource flexibility to experiment freely.

### Core Mechanics

1. Custom Python-like scripting language (lexer/parser/interpreter) the
   player writes and runs against the Drone.
2. Grid-based farm simulation (till/plant/harvest, per-tile ground and
   entity state).
3. Concept-gated level objectives (`Collect`, `HarvestCount`, `PlantTypes`,
   `RunScript`, `ScriptLines`, `VariableAssignments`, `ScriptFunctionCalls`,
   `ResearchUnlock`) that
   verify the target concept and prerequisite technology were actually used.
4. Persistent cross-level resource economy + Research/Unlock system.

---

## Player Motivation Profile

### Primary Psychological Needs Served

| Need | How This Game Satisfies It | Strength |
| ---- | ---- | ---- |
| **Autonomy** | Levels 4–6 have no enforced "correct" script — player designs their own farm logic | Core |
| **Competence** | Concept-gated objectives + immediate error feedback (line highlighting) make skill growth visible | Core |
| **Relatedness** | None built — single-player, no social systems | Minimal |

### Player Type Appeal (Bartle Taxonomy)

- [x] **Achievers** — level completion, resource collection targets, Research unlock tree
- [x] **Explorers** — new syntax/API discovery each level; mystery log fragments
- [ ] **Socializers** — not served (no multiplayer/community systems)
- [ ] **Killers/Competitors** — not served (no PvP/leaderboards)

### Flow State Design

- **Onboarding curve**: hand-scripted 8-step Tutorial (`TutorialManager`),
  separate from the main level system.
- **Difficulty scaling**: `worldSize` grows (3→3→3→4→4→5→6) and concept
  complexity increases per level; Level 1's 90s timer is the only
  difficulty-via-time-pressure mechanic, deliberately scoped to force
  `while True:` adoption.
- **Feedback clarity**: real-time objective progress bars, log output box,
  and error-line highlighting in the code editor.
- **Recovery from failure**: timer expiry or a failed script never loses
  accumulated resources/unlocks — only forces a retry. Deliberately
  non-punishing (educational context).

---

## Core Loop

### Moment-to-Moment (seconds)
Write or edit a line of code → hit Run → watch the Drone execute → read
the log/error output → adjust.

### Short-Term (one level)
Iterate on a script until the level's objectives (resource collection,
concept usage) are satisfied.

### Session-Level
Complete 1–3 levels, spend accumulated resources in the Research/Unlock
panel between attempts.

### Long-Term Progression
Advance through the fixed 7-level concept curriculum; grow the single
persistent farm economy; unlock all Research tiers; (new) recover all
story log fragments.

### Retention Hooks
- **Curiosity**: the next CS concept + the next log fragment, both gated
  behind level completion.
- **Investment**: the persistent economy never resets — resources and
  unlocks are a standing investment across the whole game.
- **Mastery**: writing more elegant/reusable scripts as `def` and classes
  become available.
- **Social**: none currently.

---

## Game Pillars

### Pillar 1: One CS concept per level
Every level exists to teach exactly one programming/OOP concept, and its
objective can only realistically be completed by applying that concept.

*Design test*: If a level's objective can be completed without genuinely
using that level's concept, the objective is broken and must be redesigned
— not the concept.

### Pillar 2: Real code, not blocks
The player writes actual Python-like syntax through a custom
lexer/parser/interpreter — never drag-and-drop visual scripting.

*Design test*: If a feature would require abstracting code into visual
blocks to feel "more accessible," reject it. The friction of real syntax
is the point.

### Pillar 3: Watch, don't drive
The Drone acts autonomously from the player's script. The player never
issues a one-off manual action during play.

*Design test*: If a proposed feature lets the player directly move/harvest
outside of running a script, cut it.

### Pillar 4: One persistent farm
Resources and unlocks are a single continuous economy across the entire
game — never reset per level.

*Design test*: If a new level needs to be harder, tune its objectives or
timer. Never reset the player's accumulated resources to create difficulty.

### Anti-Pillars (What This Game Is NOT)

- **NOT sandbox-only**: unlike more open automation games, there is a
  mandatory, strictly-ordered curriculum; Sandbox mode exists as a
  separate, explicitly-unlocked side mode, not the main structure.
- **NOT a heavy-narrative game**: the mystery stays as short text framing
  only — no cutscenes, no dialogue trees, never blocks gameplay to tell story.
- **NOT manually controlled**: no direct movement/harvest input exists
  outside of running a script (see Pillar 3).

---

## Inspiration and References

| Reference | What We Take From It | What We Do Differently | Why It Matters |
| ---- | ---- | ---- | ---- |
| **Farmer Was Replaced** | Core loop of writing code to automate a drone farming a grid; custom scripting language; escalating automation complexity | Structured as an explicit CS curriculum (one concept per level, verified objectives) instead of open-ended discovery; added a light mystery narrative layer FWR doesn't have | Validates the core loop is proven fun — our differentiation is pedagogical structure + narrative hook, not the loop itself |
| **Human Resource Machine** | Teaching programming concepts through gated, escalating puzzle levels | Persistent open world/economy instead of discrete isolated puzzle rooms; real text-based code instead of visual instruction blocks | Validates that concept-gated programming puzzles work as a teaching format |

**Non-game inspirations**: none formally identified yet — open question for
the art-bible/visual-identity session.

---

## Target Player Profile

| Attribute | Detail |
| ---- | ---- |
| **Age range** | Student-age and up (exact range not validated) |
| **Gaming experience** | Casual-to-mid-core; likely early in their programming journey |
| **Time availability** | Short, level-sized sessions (15–30 min estimated) |
| **Platform preference** | PC |
| **Current games they play** | Farmer Was Replaced, other programming/puzzle-automation games |
| **What they're looking for** | Learning OOP concepts through a genuinely fun loop, not a lecture |
| **What would turn them away** | Punishing failure states, syntax errors with no clear feedback, story that gets in the way of coding |

---

## Technical Considerations

| Consideration | Assessment |
| ---- | ---- |
| **Engine** | Unity 6000.5.6f1 (pinned, see `docs/engine-reference/unity/VERSION.md`) |
| **Key Technical Challenges** | Custom scripting language correctness/safety (infinite-loop guards, recursion depth); currently 0% test coverage on this logic (see `project-stage-report.md`) |
| **Art Style** | Currently procedural low-poly 3D primitives (Drone/plants built from scaled cylinders/cubes at runtime) + code-generated flat-color UI — **no defined visual identity yet; this is exactly what the upcoming Art Bible session will establish** |
| **Art Pipeline Complexity** | Low today (no imported art assets at all — everything is procedural/primitive); likely Medium once a real visual identity is adopted |
| **Audio Needs** | Moderate — `SoundManager` already handles click/error/level-complete SFX |
| **Networking** | None (single-player) |
| **Content Volume** | 7 curriculum levels (built) + Sandbox mode; more levels planned in parallel with Sandbox expansion (noted, not yet scoped) |
| **Procedural Systems** | Procedural mesh generation for Drone/plant visuals; no procedural level generation |

---

## Risks and Open Questions

### Design Risks
- No validated playtest data on whether non-programmers find the concept
  curriculum approachable or too steep — session length estimates above
  are unvalidated.

### Technical Risks
- Scripting interpreter and objective-completion logic have 0% automated
  test coverage despite being exactly the deterministic logic this
  project's own coding standards flag as BLOCKING-gate testable.

### Market Risks
- Direct genre overlap with an existing, well-known title (Farmer Was
  Replaced) — the CS-curriculum structuring and narrative layer are the
  differentiators and need to be visible early (title screen, trailer,
  store page), not discovered late.

### Scope Risks
- "Many levels in parallel with Sandbox mode" is a stated future
  direction (not yet scoped) — could grow unbounded without a
  `systems-index.md`/content plan to check against.

### Open Questions
- What is the actual visual identity? → being resolved this session via
  `/art-bible`.
- Is Sandbox mode meant to converge with the curriculum long-term, or stay
  a permanently separate side mode? → needs a decision before more levels
  are added in parallel with it.

---

## MVP Definition

*(Written retroactively — this documents what was already built and
validated by virtue of being playable, not a forward-looking plan.)*

**Core hypothesis**: Players find "write code, watch a Drone farm
autonomously, learn one OOP concept per level" engaging enough to continue
through a multi-level curriculum.

**Delivered in current MVP**:
1. Custom scripting language sufficient to teach 7 distinct concepts.
2. Concept-gated, verified objectives per level.
3. Persistent resource economy + Research/Unlock system.
4. Sandbox mode as a free-play outlet.

**Explicitly NOT in MVP** (deferred):
- Story/narrative layer (added this session, light-touch only).
- Defined visual identity (this session's next step).
- Automated tests, additional levels beyond the 7-concept curriculum.

### Scope Tiers

| Tier | Content | Features | Status |
| ---- | ---- | ---- | ---- |
| **MVP** | 7 curriculum levels | Core scripting + objective loop | ✅ Delivered |
| **Vertical Slice** | + Sandbox mode | + Research/Unlock economy | ✅ Delivered |
| **Alpha (current)** | + light narrative layer | + story log fragments per level | ✅ Delivered this session |
| **Full Vision** | More levels in parallel with Sandbox | Defined visual identity, tests, expanded content | 🔲 Not yet scoped |

---

## Next Steps

- [x] Core loop and pillars confirmed (this session, from prior conversation)
- [ ] Get concept sign-off from `creative-director` (optional — solo/lean workflow)
- [ ] Run `/art-bible` to establish the visual identity (in progress)
- [ ] Run `/map-systems` retroactively for `systems-index.md`
- [ ] Scaffold tests (`/test-setup`) for the scripting interpreter + objective logic
- [ ] Rewrite `README.md` — currently describes an unrelated, unbuilt game
- [ ] Scope "more levels in parallel with Sandbox" once visual identity + systems index exist
