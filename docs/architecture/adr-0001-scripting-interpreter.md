---
status: reverse-documented
source: Assets/Scripts/Scripting/
date: 2026-08-01
verified-by: Nguyen Cong Bang
---

> **Note**: This document was reverse-engineered from the existing implementation
> via `/reverse-document`. It captures current behavior and design intent
> clarified with the user. The GDD Requirements Addressed section is empty
> because no GDDs exist yet in this project — see Follow-Up.

# ADR-0001: In-Game Scripting Language — Custom Coroutine-Based Interpreter

## Status
Accepted (already implemented and shipping)

## Date
2026-08-01 (decision predates this document; date reflects when it was reverse-documented)

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6000.5.6f1 |
| **Domain** | Scripting / Core |
| **Knowledge Risk** | LOW for this decision specifically — the implementation only uses long-stable Unity APIs (`MonoBehaviour`, `Coroutine`, `IEnumerator`, `StartCoroutine`/`StopCoroutine`). Project-wide risk is HIGH (see `docs/engine-reference/unity/VERSION.md`), but none of the HIGH-risk 6.5 changes (2D physics rename, `EntityId`, Built-In RP deprecation) touch this system. |
| **References Consulted** | `docs/engine-reference/unity/VERSION.md`, `docs/engine-reference/unity/breaking-changes.md` |
| **Post-Cutoff APIs Used** | None |
| **Verification Required** | None |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | None (first ADR in the project) |
| **Enables** | Future ADRs for scripting API expansion (new builtins, multi-entity control) should reference this one for the execution model |
| **Blocks** | None |
| **Ordering Note** | None |

## Context

### Problem Statement
The game is an educational programming puzzle game: players write a Python-like
script that controls a `Drone` to automate farming (move, harvest, plant, till,
use items). The scripting system needed to:
- Parse and execute a small, readable, Python-inspired language (indentation-based
  blocks, `if/elif/else`, `while`, `for`, `def`, etc.)
- Animate game actions (`move`, `harvest`, `plant`, `till`, `use_item`, `clear`)
  over multiple Unity frames, synchronized with the `Drone`'s visual tweening
- Tolerate — and in fact expect — infinite loops as normal gameplay
  (`while True: harvest(); move(North)` is a legitimate always-running farm
  script, not a bug), while still catching genuinely broken infinite loops
  (e.g. `while True: pass`) before they hang the game
- Report runtime and syntax errors with a source line number so the in-game
  code editor (`GameUI`) can highlight the failing line

### Constraints
- Must run inside Unity's single-threaded frame loop without blocking it, even
  while a script is mid-execution across many frames
- Must not let a buggy player script hang or crash the game
- Target audience is learners — error messages need to be actionable (the
  project's runtime error strings are written in Vietnamese, matching the
  target audience)

### Requirements
- Support a Python-like syntax subset: variables, `if/elif/else`, `while`,
  `for x in range(...)`, `def`, `return`, `break`/`continue`, `pass`,
  arithmetic/comparison/boolean operators, lists, dicts (parsed, not yet
  fully evaluated), function calls, attribute access (`Items.Hay`), indexing
- Must expose a fixed builtin API: 7 game-action verbs (`move`, `harvest`,
  `plant`, `till`, `use_item`, `swap`, `clear`) and a set of query builtins
  (`can_harvest`, `can_move`, `get_entity_type`, `get_pos_x`/`get_pos_y`,
  `num_items`, `num_unlocked`, `measure`, `range`, `len`, `min`, `max`, `abs`,
  `print`/`quick_print`), with synchronous `unlock`, `trade`, and gated
  `get_cost` progression helpers
- Must integrate with `GameUI` (error display + print log) and `LevelManager`
  (objective tracking, e.g. counting `def` occurrences for a "ScriptLines"
  objective)

## Decision

Build a **hand-rolled, three-stage interpreter pipeline**, fully implemented
as C# coroutines, rather than embedding an existing scripting engine
(Lua via MoonSharp, JavaScript via Jint, IronPython, etc.).

This was a **deliberate choice**, not an organic accident: no off-the-shelf
embeddable scripting engine natively supports per-statement coroutine
yielding (needed to animate game actions frame-by-frame) combined with this
game's specific infinite-loop tolerance model (block only loops that make zero
game-state progress, never loops that are actively acting). Building both the
syntax and the safety model in-house gave full control over both.

### Pipeline

1. **`ScriptLexer`** — hand-written tokenizer. Python-style significant
   indentation via an explicit indent-level stack (emits `Indent`/`Dedent`
   tokens), converts source text into a flat `List<Token>`.
2. **`ScriptParser`** — recursive-descent parser, one method per grammar
   precedence level (`ParseOr` → `ParseAnd` → `ParseNot` → `ParseCompare` →
   `ParseAdd` → `ParseMul` → `ParseUnary` → `ParsePostfix` → `ParsePrimary`).
   Produces a `ProgramNode` AST (`ScriptAST.cs` defines all node types:
   statements — `AssignNode`, `IfNode`, `WhileNode`, `ForNode`, `FuncDefNode`,
   etc. — and expressions — `BinOpNode`, `CallNode`, `AttrNode`, `IndexNode`,
   etc.).
3. **`ScriptInterpreter`** — tree-walking interpreter. **Every execution
   level is an `IEnumerator`**: `Execute(ProgramNode)` → `ExecBlock` →
   `ExecStmt` → (for loop bodies) recursively back into `ExecBlock`. This
   lets the 7 game-action builtins (`move`/`harvest`/`plant`/`till`/
   `use_item`/`swap`/`clear`) `yield return` a `Drone` coroutine that spans multiple
   frames (tweened movement, timed action durations), while everything else
   (expression evaluation, control flow, variable access) executes
   synchronously within a single frame.
4. **`ScriptingEngine`** — a `MonoBehaviour` facade. `Run(code)` starts a
   Unity `Coroutine` that lexes → parses → executes the script, catching
   exceptions at each stage and reporting them via `OnError` (with a line
   number attached from `ScriptInterpreter.CurrentLine`). Exposes `OnPrint`
   (script `print()` calls), `OnFinished`, and `OnCodeRun` (fired when a run
   starts, consumed by `LevelManager` to count `def` occurrences for the
   `ScriptLines` objective type).

### Dynamic typing model

All script values are represented as C# `object` at runtime: numbers are
always `double` (no int/float distinction in the language), plus `string`,
`bool`, `null` (`None`), `List<object>`, `Dictionary<object,object>`,
`UserFunc` (closures), and engine-side enum values (`Direction`, `ItemType`,
`EntityType`, `GroundType`, `UnlockType`) exposed to scripts via `NS`
namespace-wrapper objects (`Items.Hay`, `Entities.Cactus`, etc.) resolved in
`ResolveAttr`. Conversions between representations happen ad hoc via
`ToDouble`/`ToList`/`ToInt` helpers at the point of use — there is no
separate type-checking pass.

### Scoping

Lexical scoping via a parent-linked `Env` chain (`Env.Get` walks up parents on
miss; `Env.Assign` walks up to find an existing binding before falling back to
local `Set`). Function definitions (`FuncDefNode`) capture their defining
`Env` as `UserFunc.Closure`, giving proper closures.

### Two function-call paths (accepted limitation)

User-defined functions can be invoked from two different contexts, and they
behave differently:

- **`CallUserFunc`** (statement position, e.g. `my_func()` as a bare
  statement) — returns an `IEnumerator`, can `yield` through nested game
  actions, fully coroutine-compatible.
- **`CallUserFuncSync`** (expression position, e.g. `if my_func():`,
  `x = my_func()`) — drains the function body's iterator synchronously
  (`while (it.MoveNext()) {}`) with no yielding, then returns the value from
  the caught `ReturnSignal`.

**This is an accepted, known limitation, not a bug to fix**: a user function
called inside an expression (most commonly an `if` condition) will silently
execute any game actions it contains without pausing/animating them — because
the sync path drains the coroutine without ever yielding to Unity. Confirmed
with the project owner as intentional scope for now; scripts are expected to
put game actions in statement position and keep expression-position helper
functions pure (e.g. `should_till()` returning a bool from `get_ground_type()`
checks).

### Loop safety valve (tuned from playtesting)

Because `while True:` is the normal shape of a farming-automation script (not
a bug), the interpreter cannot block long-running loops outright. Instead,
`LoopSafetyTick()` (called at the top of every `while`/`for` iteration) tracks
two independently-reset counters:

| Constant | Value | Purpose |
|---|---|---|
| `PERIODIC_YIELD_EVERY` | 2000 | Yields one Unity frame every N loop iterations, keeping the game responsive during heavy computation, without breaking loop semantics. |
| `MAX_STEPS_NO_ACTION` | 300,000 | Throws a runtime error only if a loop runs this many iterations **without any of the 7 game-action builtins being called** (each game action resets this counter to 0) — this is the actual infinite-loop-bug detector. |
| `MAX_FUNC_CALL_DEPTH` | 500 | Throws on runaway recursion. |
| `MAX_RANGE_SIZE` | 1,000,000 | Rejects `range()` calls that would eagerly allocate an oversized `List<object>` before any coroutine yield could occur. |

These four constants were confirmed as **tuned from real playtesting**
against actual player scripts, not placeholder defaults — future changes to
them should be re-validated against play sessions, not adjusted from theory
alone.

### API surface (intentional scope)

The builtin function set is a hardcoded `switch` over function names inside
`ScriptInterpreter.TryCoroutine` (game actions) and `CallImmediate` (pure
queries/utilities). `ScriptInterpreter` holds a direct `Drone` reference —
there is no `IControllable`/`IScriptTarget` abstraction. This was confirmed
as **intentional for the game's current scope**: there is exactly one
controllable entity (the `Drone`) and a fixed, curated builtin vocabulary by
design — this is not treated as technical debt or something expected to be
abstracted for multi-entity support.

### Architecture Diagram

```
 code text
    │
    ▼
┌─────────────┐   List<Token>   ┌──────────────┐   ProgramNode   ┌────────────────────┐
│ ScriptLexer │ ──────────────▶ │ ScriptParser │ ──────────────▶ │ ScriptInterpreter   │
└─────────────┘                 └──────────────┘                 │  (tree-walking,     │
                                                                   │   coroutine-based)  │
                                                                   └─────────┬───────────┘
                                                                             │ IEnumerator
                                                                             │ (yields per
                                                                             │  game action)
                                                                             ▼
                                                                   ┌───────────────────┐
                                                                   │ Drone              │
                                                                   │ DoMove/DoHarvest/  │
                                                                   │ DoPlant/DoTill/    │
                                                                   │ DoUseItem/DoClear  │
                                                                   └───────────────────┘

  Orchestration:                Consumers:
  ┌────────────────────┐        ┌─────────┐   OnError, OnPrint
  │ ScriptingEngine     │───────▶│ GameUI  │   → code editor line highlight, log box
  │ (MonoBehaviour      │        └─────────┘
  │  facade, runs the   │        ┌───────────────┐
  │  pipeline as a      │───────▶│ LevelManager  │   OnCodeRun → count "def" for
  │  Unity Coroutine)   │        └───────────────┘   ScriptLines objective
  └────────────────────┘
```

### Key Interfaces

```csharp
// ScriptingEngine — entry point consumers use
public class ScriptingEngine : MonoBehaviour {
    public Drone drone;
    public bool IsRunning { get; }
    public void Run(string code);
    public void Stop();
    public Action<string> OnError;      // (message with line number)
    public Action OnFinished;
    public Action<string> OnCodeRun;    // fired with raw code text at Run()
    public Action<string> OnPrint;      // fired per print()/quick_print() call
}

// ScriptInterpreter — line tracking for error highlighting
public int CurrentLine { get; }         // updated per-statement during ExecStmt

// Builtin API surface exposed to scripts (fixed, hardcoded):
// Game actions (coroutine, statement position only for full effect):
//   move(dir), harvest(), plant(entity), till(), use_item(item, n=1), swap(dir), clear()
// Queries (synchronous, usable in expressions):
//   can_harvest(), can_move(dir), get_entity_type(), get_ground_type(),
//   get_pos_x(), get_pos_y(), get_world_size(), get_water(),
//   num_items(item), num_unlocked(unlock), measure(dir=None), get_cost(target, level=None),
//   range(...), len(x), min(...), max(...), abs(x), print(...), quick_print(...)
// Progression/contracts (synchronous): unlock(Unlocks.X), trade(Items.DroneCore)
// Namespaces: Items.*, Entities.*, Grounds.*, Unlocks.* (resolved to game enums)
// Globals: North, South, East, West, True, False, None
```

## Alternatives Considered

### Alternative 1: Embed an existing Lua interpreter (MoonSharp)
- **Description**: Use MoonSharp (a pure-C# Lua implementation with known
  Unity integration) as the scripting backend instead of a custom language.
- **Pros**: Battle-tested parser/VM, less code to maintain, existing docs
  and community support, likely faster execution (bytecode VM vs
  tree-walking).
- **Cons**: Lua syntax is a worse fit for the target audience than a
  Python-like syntax (the game's stated audience is learners, and Python-style
  indentation/keywords were a deliberate pedagogical choice). No built-in
  support for yielding a coroutine per individual game-action call synchronized
  with Unity's frame loop and this project's specific "loop is fine, only
  block loops with zero game progress" safety model — that logic would need
  to be bolted on regardless of which engine was chosen.
- **Rejection Reason**: The syntax mismatch with the pedagogical goal, plus
  the fact that the custom coroutine/safety-valve logic would still need to be
  built on top regardless of backend, made embedding not worth the added
  dependency.

### Alternative 2: Embed a JavaScript interpreter (Jint)
- **Description**: Use Jint (pure-C# JS interpreter) to let players write
  JavaScript-like scripts.
- **Pros**: Similar to MoonSharp — mature, tested, less code to own.
- **Cons**: Same fundamental issue as Alternative 1 — no native per-statement
  coroutine yielding model, and JS syntax (braces, semicolons) is a further
  departure from the Python-like pedagogical target than Lua would have been.
- **Rejection Reason**: Same as Alternative 1, plus a worse syntax fit for
  the intended audience.

### Alternative 3: Bytecode VM instead of tree-walking interpreter
- **Description**: Compile the AST to a bytecode instruction stream and
  execute that in a VM loop, instead of walking the AST directly.
- **Pros**: Faster execution, more standard architecture for a "real"
  language implementation, easier to add a debugger/stepper later.
- **Cons**: Significantly more implementation complexity for a domain where
  scripts are short (farm-automation loops, not large programs) and
  performance has not been a bottleneck — the coroutine yielding and safety
  valves already bound the practical execution rate. Also harder to retrofit
  the "which statement is currently executing" line-tracking used for editor
  error highlighting.
- **Rejection Reason**: Complexity not justified by the problem size; the
  tree-walking interpreter already meets performance needs for the expected
  script scale.

## Consequences

### Positive
- Full control over syntax, error messages (in the target audience's
  language), and the infinite-loop tolerance model — none of which would
  have been free with an embedded engine.
- Clean separation of concerns across the four files (lexer / parser / AST /
  interpreter), each independently testable.
- The coroutine-per-level execution model integrates naturally with Unity's
  frame loop without threading or blocking concerns.
- The safety valve model correctly distinguishes "infinite loop that's the
  actual intended gameplay" from "infinite loop that's a genuine bug" — a
  distinction a generic embedded scripting engine's sandboxing would not make
  out of the box.

### Negative
- The entire language implementation (lexer, parser, interpreter, safety
  valves) is bespoke and must be maintained, tested, and extended in-house —
  no upstream library to pull fixes from.
- **Accepted limitation**: user functions called in expression position
  cannot contain game actions without them silently failing to animate (see
  `CallUserFuncSync`). This is a real constraint on the language surface that
  players/level designers must work around, not something the interpreter
  currently prevents or warns about at parse time.
- Dynamic `object`-based typing with ad hoc conversion helpers means type
  errors surface as runtime exceptions with no static checking — acceptable
  for the target script scale, but would not scale to larger programs.
- No type distinction between int and float (`double` everywhere) — matches
  Python-like expectations reasonably well but could produce subtly wrong
  results for use cases needing true integer semantics (not currently an
  issue for farming/grid coordinates, which use `ToInt` truncation at the
  point of use).

### Risks
- **Risk**: A future feature request (e.g., calling a game-action-containing
  function from inside an `if` condition) will run into the
  `CallUserFuncSync` limitation unexpectedly.
  **Mitigation**: Documented here explicitly; if this becomes a real pain
  point, the fix would be unifying both call paths onto the coroutine path
  and threading a "was this called from expression context" flag through
  `EvalExpr`, or restricting game actions to statement position at parse time
  with a clear error message.
- **Risk**: Safety valve constants (300k steps, 500 depth, 1M range) may need
  retuning if future levels introduce much larger world sizes or more complex
  scripts.
  **Mitigation**: They were tuned from playtesting once already — re-validate
  against play sessions if level scope changes significantly, rather than
  adjusting from theory.

## GDD Requirements Addressed

`design/gdd/scripting-engine.md` owns the player-facing vocabulary, including
the coroutine-action boundary, multi-Drone workers, Cactus sorting, Power,
and the gated `get_cost`/DroneCore contract APIs. This ADR owns the technical
reasoning for the custom interpreter and its coroutine/safety model.

**Follow-up recommended**: run `/reverse-document design Assets/Scripts/Scripting/`
to backfill a GDD for the scripting language itself (player-facing mechanics:
what syntax players can use, what the builtin verbs mean gameplay-wise), which
this ADR can then be cross-linked against.

## Performance Implications
- **CPU**: Tree-walking interpretation plus coroutine yielding per loop
  iteration (every `PERIODIC_YIELD_EVERY` = 2000 steps) keeps per-frame cost
  bounded even for computationally heavy scripts; game-action calls each cost
  one `WaitForSeconds(actionDuration)` (default 0.2s, reducible via speed
  upgrades in `Drone.ApplySpeedUpgrade`).
- **Memory**: Each script run allocates a fresh AST, token list, and `Env`
  chain; `range()` is capped at 1,000,000 elements to bound allocation size.
- **Load Time**: Not applicable — scripts are parsed on-demand at `Run()`,
  not at scene load.
- **Network**: Not applicable — no networking in this system.

## Migration Plan
Not applicable — this ADR documents an existing, already-shipped
implementation rather than proposing a change.

## Validation Criteria
- Scripts using `while True:` with continuous game actions run indefinitely
  without triggering the safety-valve error (confirmed working as intended
  per playtesting).
- Scripts with a genuine infinite loop and no game actions
  (e.g. `while True: pass`) are caught and reported within
  `MAX_STEPS_NO_ACTION` iterations.
- Runtime errors report a line number that correctly highlights in `GameUI`'s
  code editor.
- Deeply recursive user functions are stopped at `MAX_FUNC_CALL_DEPTH` with a
  clear error rather than a C# stack overflow.

## Related Decisions
None yet — this is ADR-0001, the first architectural decision recorded in
this project.
