<!-- STATUS -->
Epic: Farm Sandbox (continuous loop)
Feature: Persistent automation progression
Task: Steps 1-20 complete (economy decision, Sandbox gate, CropDefinition refactor, meaningful farm expansion, Farm Stats benchmark, script-driven Research, multi-drone automation, Maze/Treasure, Cactus sorting, Power throughput, a constrained DroneCore contract, Pumpkin mega-farms, Sunflower scoring, Polyculture, Water/Fertilizer resource loops, Dinosaur Hat state/coordinate lab, verified curriculum objectives, progressive in-game API reference with execution tracing, sustainable prerequisite-aware early lessons, and an executable late-curriculum crop path). Next: Unity smoke and learning-path playtest.
<!-- /STATUS -->

# Active Session — Farm Sandbox Continuous-Loop Plan

## Current Task
Executing the plan from the "compare core loop to Farmer Was Replaced"
request. Decision made: **Option B** — Sandbox keeps a separate save slot
from the main campaign, but is seeded once from the main save the first
time it's unlocked (not a permanently shared economy).

## Completed This Session (plan steps 1-3)
1. **Decision**: separate-but-seeded economy (Option B).
2. **Unlock gate**:
   - `LevelData.IsCurriculumComplete(int highestLevel)` — new static helper.
   - `LevelSelectUI.BuildSandboxButton()` — now checks that helper; shows
     locked/gray/🔒 state until all 7 levels are done, unlocked/purple
     otherwise (was previously always-unlocked).
   - `SaveSystem.cs` — added `SANDBOX_SEEDED_KEY` + `SeedSandboxFromMainIfNeeded()`,
     called at the top of `Load()` when `SAVE_KEY == SAVE_KEY_SANDBOX`.
     Seeds inventory and Research into a fresh Sandbox farm exactly once; the
     two saves are fully independent after that.
3. **Data-driven crop refactor**:
   - New file `Assets/Scripts/Plants/CropDefinition.cs` — `CropDefinition`
     (plain data class) + `CropCatalog` (static dictionary keyed by
     `EntityType`).
   - `Plants.cs`: `GrassPlant`/`BushPlant`/`TreePlant`/`CarrotPlant`
     removed entirely, replaced by one `GenericPlant : PlantBase` that
     reads growTime/ground/cost/yield/bonus-drop from a `CropDefinition`.
     `SunflowerPlant`/`PumpkinPlant`/`CactusPlant` kept as dedicated
     subclasses (Petals/IsDead/Size are real per-instance mechanics) but
     now pull their shared fields from `CropCatalog` too, instead of
     duplicating hardcoded values.
   - `PlantFactory.Create()`: special-cases the 3 subclasses, defaults to
     `CropCatalog.Get(entity)` + `GenericPlant` for everything else —
     **adding a new simple crop now only needs a `CropCatalog` entry, no
     new C# class.**
   - `UnlockSystem.cs`: Trees/Carrots yield-upgrade side effects now
     mutate `CropCatalog.Get(type).YieldLevel` instead of removed static
     fields (`TreePlant.YieldLevel`/`CarrotPlant.YieldLevel`).
   - `LevelData.cs`: Level 5's Inheritance `conceptExplain` text updated
     (referenced the now-deleted `GrassPlant, TreePlant, CarrotPlant`
     class names — fixed to `GenericPlant (Grass, Tree, Carrot...)`).
   - Verified via grep: zero remaining references to the deleted classes
     anywhere in `Assets/Scripts/`.
   - Updated `design/gdd/plant-entity-system.md` and
     `design/gdd/research-unlock-system.md` to reflect the refactor.

4. **Meaningful Sandbox expansion loop**:
   - Sandbox now starts at 3×3 instead of the former 8×8 maximum.
   - A first Sandbox seed preserves inventory/Research but resets terrain,
     crop state, and Drone position. Its initial size is `3 + Expand level`,
     so inherited Expand research is never wasted.
   - `GameManager.maxWorldSize` makes the upper limit configurable (20×20 in
     Sandbox) instead of hard-coding an 8×8 ceiling; every available Expand
     purchase now adds one row and column while retaining existing tiles.
   - Research wording now identifies the N×N increase clearly.

5. **Farm Stats and local benchmark**:
   - `Drone.DoHarvest()` records only actual successful drops, avoiding false
     output from save loading, Research spending, or planting costs.
   - Sandbox `GameUI` now builds a collapsible Farm Stats panel showing farm
     size, total harvests/output, harvested crop variety, and live/last
     script output per minute.
   - `GameManager` owns local benchmark timing and a qualifying best rate;
     `SaveSystem` version 2 persists totals and last/best results in the
     separate Sandbox slot. Errors cannot set a best rate.
   - Detailed rules: `design/gdd/farm-stats-benchmark.md`.

## Completed This Session (plan steps 6-7)

6. **Script-driven Research**:
   - `unlock(Unlocks.X)` follows the same validated purchase path as the
     Research panel; legacy enum slots safely return false without spending.
   - The panel refreshes after scripts purchase Research, and Expand cannot
     consume a tier after its configured world-size cap.
7. **Multi-drone Sandbox automation**:
   - `DroneManager` owns persistent Drone #1..N, with independent worker
     interpreters sharing one farm, inventory, Research tree, and statistics.
   - Sandbox-only Workers Research adds three slots (up to four Drones).
     Scripts assign top-level functions with `spawn_drone(worker)` and can
     partition work using `get_drone_id()` / `num_drones()`.
   - Run/Stop and benchmark completion now wait for every worker; a worker
     error terminates the whole session. Save schema v3 persists ordered Drone
     positions and accepts v1/v2's legacy single `droneX`/`droneY` fields.

8. **Maze and Treasure automation**:
   - Sandbox Mazes Research enables `use_item(WeirdSubstance, n)` on a mature
     Bush to create a randomized n-by-n perfect maze with a farthest-tile
     Treasure; each tier doubles both reward and substance per side.
   - `can_move()` now respects shared walls and bounds while a maze is active;
     `move()` cannot wrap through hedges, and Treasure pays scaled N-squared
     Gold. A chest can be measured and reused at the same Weird cost.
   - Maze wall state, origin, next chest, accumulated Gold, and Drone
     positions persist in save schema v8; old saves remain ordinary farms.

9. **Cactus sorting and chain harvest**:
   - Cactus Size is now a `measure()`/`measure(dir)` sorting key, where an
     empty or out-of-bounds adjacent tile returns `None` rather than `-1`.
   - `swap(dir)` exchanges adjacent crop objects without wrapping at a farm
     edge. It is available after Cactus Research and keeps plant state and
     visuals with the moved object.
   - A mature Cactus region ordered South/West ≤ current ≤ North/East is
     recursively harvested in one `harvest()` call and pays count-squared
     Cactus; an unsorted Cactus still yields only one.
   - Unity smoke coverage proves neighbour measurements, script-level swap,
     a 3×3 group reward of 81, and no spread from an unsorted start.

10. **Sunflower Power throughput**:
    - Power now automatically halves a Drone's effective action duration;
      it is no longer an inert output or a manual `use_item()` mode.
    - Each Drone spends one shared Power after 30 of its timed game actions,
      so multi-Drone throughput has a matching Power cost.
    - The Farm Stats panel shows active Power's 2x-speed effect; an
      interpreter-level Unity smoke test verifies the exact 30-action spend.

11. **DroneCore contract and script-visible costs**:
    - Sandbox now has exactly one output contract: `trade(Items.DroneCore)`
      atomically exchanges 50 Cactus for one DroneCore. It cannot bypass seed
      costs, farm output stats, or Power timing.
    - Workers Research level 3 costs one DroneCore plus five Maze Gold, making
      the fourth worker a deliberate Cactus-sorting + Maze milestone.
    - Costs Research (30 Carrot) enables `get_cost(target, level=None)` for
      trade items, plant seeds, and explicit Research tiers. Returned script
      dictionaries iterate their item keys and return numeric amounts by key.
    - Unity smoke coverage verifies failed/successful atomic exchange, gated
      cost visibility, dictionary iteration/indexing, and the level-3 price.

12. **Pumpkin mega-farm**:
    - Mature living Pumpkins now harvest as the largest completed square
      containing the Drone: `n³` through 5×5, then `6n²` for larger squares.
    - A 20%-failure dead Pumpkin blocks the square and cannot be harvested,
      but `plant(Entities.Pumpkin)` replaces that tile directly so a script
      can repair a farm without clearing its healthy Pumpkins.
    - The Sandbox Stats and Research panel explain the full-square objective;
      Unity smoke coverage verifies cubic, post-5×5, dead-tile, and repair
      behavior.

13. **Sunflower field ranking**:
    - Every Sunflower now has a fixed, pre-maturity-measurable 7–15 Petal
      value. A field of ten or more pays 8 Power only for a mature largest
      flower; tied maxima work and the rest of the field survives.
    - Harvesting a smaller flower locks the next Sunflower reward to base
      Power. This shared field state persists in save schema v5.
    - Unity smoke coverage proves pre-maturity measurement, largest reward,
      field preservation, and the one-harvest lockout.

14. **Polyculture companion yield**:
    - Grass, Bush, Tree, and Carrot now receive individual companion requests
      within three cardinal moves, preserving those requests through save v6.
    - A matching companion has a lucky 5× yield even before Research;
      Polyculture level 1 reveals the request via `get_companion()` and raises
      matching yield to 10×, while level 2 is 20×.
    - Unity smoke coverage verifies unlock-gated scripting, both multipliers,
      and companion state after a real save/load round trip.

17. **Learning-path consistency and valid code objectives**:
    - The eight-step Tutorial now names the visible quadcopter correctly and
      introduces debugging: players are explicitly directed to the Log and
      highlighted error line after a syntax/runtime mistake.
    - Level 1's default program now fulfils its actual two-resource goal by
      farming Bushes on one row and Grass elsewhere. Level 3 visibly assigns
      `hay` and `wood` before using them in the Carrot decision.
    - `VariableAssignments` is a new Level 3 objective. `LevelManager`
      traverses the parsed AST to count real `AssignNode`/`AugAssignNode`
      statements (and `FuncDefNode`s for the existing function objective),
      while `ScriptingEngine.OnCodeRun` fires only after successful parsing.
      Comments and invalid code cannot claim a curriculum objective.
    - `RunLearningObjectives` supplies a Unity editor smoke test for nested
      assignments and invalid syntax; it joins the full smoke run once the
      currently-open Unity Editor releases its project lock.

18. **Progressive in-game Code reference**:
    - Every game scene now has a collapsible **Code** panel with the basic
      syntax, actions, and queries needed to write a first farm program.
    - Its advanced commands are unlocked in-place by their matching Research
      (Costs, Water/Fertilizer, workers, Mazes, Dinosaur Hat, Polyculture,
      and Cactus). The player can discover a new automation loop immediately
      after buying it rather than needing an external API list.
    - During a primary Drone action, the matching editor line receives a blue
      execution trace. It is independent of the red error highlight and does
      not add frame-by-frame stepping overhead to a running automation.
      `RunCodeReference` and `RunExecutionTrace` cover both the unlock reveal
      and the source-line event in the Unity editor smoke harness.

19. **Sustainable prerequisite-aware early lessons**:
    - `ResearchUnlock` is now a reactive curriculum objective synchronized
      from save/load as well as live purchases. Level 2 names and requires
      Trees; Level 3 names and requires Carrots, so a missing crop technology
      is never an unexplained failed `plant()` call.
    - Level 2's function example keeps a Grass column while growing Trees,
      preserving the Hay economy needed for the Carrots purchase. Level 3
      reserves Bush, Grass, and Carrot columns and verifies two variable
      assignments. Its 40-Carrot goal is a practical lesson-sized milestone
      rather than the former 350-Carrot wait.
    - `RunResearchObjectives` verifies restored/purchased prerequisites, and
      `RunLevel3SustainableFarm` executes the default 4×4 program through a
      full plant-and-harvest cycle to prove its three resource columns.

20. **Executable advanced curriculum path**:
    - Fixed every column-based default program from Levels 2–6: after a North
      move wraps to row 0, it moves East once. The Drone now genuinely scans
      every tile rather than silently farming only its starting column.
    - Level 4 explicitly requires Sunflowers Research and keeps Bush, Grass,
      Carrot, and Sunflower columns alive while earning Power. Level 5 names
      Pumpkins and Cactus as separate Research prerequisites, preserves the
      same supply columns, and demonstrates `measure()` plus `swap()` by
      sorting a five-Cactus column into a 25-Cactus harvest.
    - `ScriptFunctionCalls` assesses named API calls from the valid AST, so
      the Level 5 `measure()` objective cannot be faked by comments or broken
      source. A failed Pumpkin is now visible as `Entities.DeadPumpkin`, which
      makes its documented repair loop scriptable.
    - `RunAdvancedCurriculumFarm` executes Levels 4 and 5 default scripts
      against clean 4×4/5×5 farms; the expanded objective/research smoke and
      Pumpkin smoke cover the new curriculum/API checks.

## Deferred Design Work
- **Crop content and balance**: add new crops only with deliberate resource,
  ground, and unlock rules. `CropCatalog` is ready, but player-facing balance
  still needs a design decision.
- **Multi-drone playtest**: test collision/waste patterns at 2 and 4 workers,
  then decide whether grid reservations or sound throttling are warranted.
- **Late-game balance**: tune Cactus, Maze Gold, and fourth-worker pacing
  against a real four-Drone playthrough before adding a second contract.

## Key Decisions/Findings
- Sandbox scene (`Assets/Scenes/Sandbox.unity`) already omits
  `LevelManager`/`ObjectiveUI` entirely (confirmed via scene file grep) —
  structurally already close to a continuous loop, no changes needed
  there. `ScriptingEngine`/`Drone`/`GridManager`/`InventorySystem` are
  already fully shared between GameScene and Sandbox — no changes needed.
- Sandbox progression now has real spatial pressure: farm size begins small
  and expands through Research, up to the configurable 20×20 cap. The five
  currently-priced Expand levels take a fresh farm from 3×3 to 8×8; more
  tiers need deliberate balance design before exposing the rest of the cap.

## Open Questions
- Which new crops or advanced terrain constraints should define the next
  automation/balance stage?

## Next Section / Next Steps
Run the Unity editor smoke suite (including Dinosaur Hat and curriculum
objectives) once the active Editor project lock is released. Then playtest the
first-time path from Tutorial through Level 3 before tuning late-game Sandbox
balance; learning clarity takes priority over adding another contract.
