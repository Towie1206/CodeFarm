# Art Bible: CodeFarm

## Document Status
- **Version**: 1.0
- **Last Updated**: 2026-08-01
- **Owned By**: art-director
- **Status**: Approved — all 9 of 9 sections complete (Visual Identity
  Statement, Mood & Atmosphere, Shape Language, Color System, Character
  Design Direction, Environment Design Language, UI/HUD Visual Direction,
  Asset Standards, Reference Direction). Sections 7 and 8 were
  co-authored with ux-designer and technical-artist respectively; all
  sections reconciled/approved by the project owner. Review mode for this
  project is "lean" — the AD-ART-BIBLE creative-director sign-off gate is
  explicitly skipped in lean mode per this skill's Phase 5, so this
  document is final as of this version.

---

## 1. Visual Identity Statement

CodeFarm is a deliberate mechanical clone of Farmer Was Replaced (FWR), and
the project owner named FWR as the sole visual reference point as well.
FWR's own aesthetic — minimal, geometric low-poly forms, flat saturated
colors, a calm and uncluttered farm-grid presentation — is the accepted
baseline. The risk this section exists to manage: without a deliberate
angle, CodeFarm reads as an unlicensed reskin rather than its own thing,
because its two real differentiators (an explicit gated CS curriculum, and
a light mystery narrative about the farm's missing former engineer) are
structural and narrative, not visual — they don't automatically show up on
screen the way FWR's own identity does.

The resolution: neither differentiator needs a different *world*. Both are
things that accumulate and progress over the same persistent farm. The
Drone is the one entity in the fiction that is explicitly not static — it
starts near-blank (memory-wiped, one broken log line) and is rebuilt
concept by concept over the course of the game. That gives an in-fiction
reason for the Drone, and only the Drone, to visibly change while the farm
stays as calm and stable as its reference point.

### Visual Rule

> When in doubt, keep the farm as calm and geometric as Farmer Was
> Replaced, and spend every unit of visual complexity you're allowed on
> the Drone — its evolving body is where curriculum progress and the
> mystery must be seen.

### Supporting Principles

**1. The Drone is the progress bar.**
The Drone's silhouette should visibly gain a distinct module, marking, or
light for each of the 7 concepts mastered (Sequence → Loop → Function →
Variable → Polymorphism → Inheritance → OOP Design) — seven readable
stages, not one generic "leveled up" reskin. This makes curriculum
progress, which is normally invisible in automation games, legible before
the player even opens the editor.

*Anchor: Pillar 1 (one concept per level) + the unique hook (explicit CS
curriculum).*

*Design test: when it's ambiguous whether a new visual detail belongs on
the Drone or in the environment, it goes on the Drone only if it
corresponds to a concept already unlocked — otherwise it doesn't exist
yet.*

**2. The farm changes to inform, never to celebrate.**
Because there is one persistent farm and the player's job is to watch
rather than act, the environment is expected — even required — to
visibly communicate state: soil condition, plant growth stage, tile
fertility, resource readiness, anything the player needs at a glance to
understand what's happening right now. Growth in world size (3×3 at
Level 0 up to 6×6 at Level 6) is scale, not a style change: same grid
module, same lighting, same low-poly language throughout. What the farm
must never do is change *to celebrate* — no confetti on unlock, no
fireworks on level-complete, no cosmetic-only set-dressing that isn't
telling the player something true about the world's current state.

*Anchor: Pillar 4 (persistent farm) + Pillar 3 (watch, don't drive).*

*Design test: functional/informational change = yes — if it answers "what
is the current state of this tile/plant/resource," it belongs on the
farm. Decorative/celebratory change = no — if its only job is to reward
or delight with no informational content, it doesn't belong on the farm;
put the celebration on the Drone or in a log-fragment moment instead.*

**3. The mystery leaves marks, never cutscenes.**
Each recovered log fragment corresponds to one small, permanent, physical
change the player can see — a repaired panel, a light turning on, a fixed
marker near the farm — never a cutscene or interstitial screen.

*Anchor: unique hook (mystery narrative) + anti-pillar (not a
heavy-narrative game).*

*Design test: when a story beat needs a delivery method, choose a small
persistent world/Drone change over a UI popup or cutscene, every time.*

---

## 2. Mood & Atmosphere

Each major game state has a distinct emotional target, but all five stay
within the bounds set by the Visual Identity Statement: the farm's
lighting and energy stay stable and legible (Principle 2), and any
deliberate mood shift is carried by the Drone or by a restrained, localized
lighting beat — never by reskinning the world or spiking it with
celebratory VFX.

### Main Menu
- **Primary emotion target**: quiet, intriguing dormancy — "the machine is
  waiting for you," setting the mystery tone without spoiling it.
- **Lighting character**: low-key, single dim light source (one blinking
  indicator on the Drone, or dusk/pre-dawn ambient on an empty grid) —
  moody but not sinister.
- **Atmospheric descriptors**: dormant, still, faintly hopeful, unresolved,
  quiet.
- **Energy level**: Very low — near-static, minimal idle motion.
- **Anchor**: this is the Drone at zero progress markers — the literal
  starting point of Principle 1 (Drone as progress bar); also the first
  beat of Principle 3 (mystery), setting up "something is wrong here."

### Tutorial / Onboarding
- **Primary emotion target**: reassuring competence-building — "I can do
  this," approachable without being condescending.
- **Lighting character**: bright, even daylight, minimal shadow drama —
  legibility over mood.
- **Atmospheric descriptors**: clear, guided, safe, uncluttered,
  encouraging.
- **Energy level**: Low-to-moderate, steady — no time pressure (matches
  the hand-scripted, ungated tutorial).
- **Anchor**: Pillar 2 (real code, not blocks) — atmosphere must stay
  respectful of "this is real code," never drift toward a toylike
  register even while onboarding; Principle 2 (farm informs) governs the
  visual clarity-first treatment.

### In-Level Coding / Running-Script
- **Primary emotion target**: focused anticipation while writing;
  satisfied absorption while watching execute — the core write-then-watch
  tension/release.
- **Lighting character**: stable, neutral daylight on the farm (unchanging
  regardless of what's written — per Principle 2); the editor panel can
  carry slightly higher contrast/"screen-lit" treatment when active.
- **Atmospheric descriptors**: focused, deterministic, quietly tense
  (pre-run), alive (mid-run), satisfying (on success).
- **Energy level**: Variable by design — low/contemplative while writing,
  spikes to moderate the instant Run executes.
- **Anchor**: Pillar 3 (watch, don't drive) directly — this state's job is
  making "watching" feel active; the Visual Rule itself — once code runs,
  the Drone is where the eye goes, farm stays calm underneath it.

### Level-Complete / Log-Fragment-Reveal
- **Primary emotion target**: hushed, earned curiosity payoff — a
  personal "oh," not a fanfare.
- **Lighting character**: one brief, localized warm highlight (a single
  light on the Drone or a panel) drawing focus to the fragment — no
  whole-scene lighting change, no colorful VFX burst.
- **Atmospheric descriptors**: hushed, intimate, revelatory, still,
  bittersweet.
- **Energy level**: Deliberately low — energy dips rather than spikes so
  the reveal reads as narrative, not reward-dopamine.
- **Anchor**: this is the state Principle 2 and Principle 3 exist to
  protect directly — "no confetti/fireworks" (Principle 2) and "marks,
  never cutscenes" (Principle 3); tone stays light per the anti-pillar
  (not heavy-narrative).

### Sandbox Free-Play
- **Primary emotion target**: open confidence and ownership — "I've
  learned the language, now I get to play," a looser register than
  curriculum levels.
- **Lighting character**: same stable baseline as in-level coding (no
  style shift per Principle 2), optionally a touch more open/bright to
  signal "no timer, no gate."
- **Atmospheric descriptors**: relaxed, spacious, unhurried, permissive,
  familiar.
- **Energy level**: Low-to-moderate, player-directed — no imposed curve,
  mirroring Sandbox's own lack of gating.
- **Anchor**: anti-pillar (NOT sandbox-only — Sandbox is a separate,
  explicitly-unlocked mode) — atmosphere must still read as the *same*
  world (Principle 2 consistency) rather than a bolted-on separate game;
  Pillar 4 (persistent farm) — same farm, same economy, no curriculum
  gating.

---

## 3. Shape Language

### 3.1 Character Silhouette Philosophy (Drone + Plants)

This game has two visual archetype categories, not a cast of characters:
the Drone (singular, evolving) and plant entities (repeating, staged).

- **Drone**: a fixed, compact core chassis — geometric, hard-edged
  (cylinders/cubes, consistent with the current procedural build) — that
  stays instantly recognizable across all 7 stages. Each concept unlock
  adds a modular, silhouette-legible attachment (a distinct light, limb,
  or panel) rather than replacing or obscuring the base shape. At the
  game's top-down/grid camera scale, the Drone must remain the one
  raised/hovering silhouette on the grid — everything else sits at ground
  level — so the eye finds it instantly regardless of farm size (3×3 to
  6×6).
- **Plants**: built from the same low-poly primitive vocabulary as the
  rest of the world (cones, tapered cylinders, spheres), but permitted
  rounding and irregularity the Drone never gets — the one deliberate
  softness in an otherwise hard-edged world, reserved for living things.
  Growth stage (seed → sprout → mature) is itself a silhouette
  progression: shape grows larger and more complex with maturity, so
  growth is readable by shape alone, not just color.

*Anchor: Visual Rule + Principle 1 (Drone as progress bar) — the Drone's
silhouette IS the curriculum-progress readout and must stay legible at
every additive stage; Principle 2 (farm changes to inform) — plant
growth-as-shape is exactly the kind of functional/informational change
Principle 2 endorses.*

### 3.2 Environment Geometry

Dominant language: angular/geometric, matching FWR's low-poly minimal
grid baseline from Section 1 — flat tile faces, blocky terrain edges,
simple faceted props. This dominates everywhere except the plant
archetype (3.1), the sole permitted organic counterpoint.

The geometric-vs-organic split does double duty: it's a clean, teachable
production rule, and it quietly reinforces the mystery — a geometric,
evidently-*engineered* world (built by the missing former engineer) that
plants have kept growing through regardless of human presence. "Someone
built this with intent, then stopped" is a mood the shape language itself
can carry, with no text required.

*Anchor: Visual Rule (farm stays FWR-calm/geometric) + Pillar 4
(persistent farm) — environment geometry must stay consistent as the grid
scales 3×3 → 6×6, no new geometry language introduced level-to-level; the
geometric/organic contrast also serves the mystery unique hook without
any dedicated narrative UI.*

### 3.3 UI Shape Grammar

UI echoes the world's geometric vocabulary rather than introducing a
separate soft/rounded "gamey" HUD language: sharp or minimally-rounded
panels, flat fills, no ornamental chrome. This is a deliberate choice,
not a default — a friendlier rounded HUD would feel more approachable,
but it would undercut Pillar 2's insistence that the code editor is a
genuine tool, and it risks exactly the decorative flourish Principle 2
rules out for the farm.

One deliberate exception: log-fragment/recovered-memory UI
(terminal-style monospace framing, a raw/salvaged edge treatment) can
read as a distinct sub-language flagging "this is old, recovered data"
versus live game UI — a small, contained departure, not a second HUD
system.

*Anchor: Pillar 2 (real code, not blocks) — UI shape grammar must never
soften into a register that abstracts away from real code; Principle 3
(mystery leaves marks) — the log-fragment UI treatment is itself one of
those marks.*

### 3.4 Hero Shapes vs Supporting Shapes

Visual hierarchy follows Gestalt figure-ground: the Drone is the only
shape allowed complexity, contrast, and motion — it is always figure.
Everything else (tiles, plants, props) is built to recede: simple,
repeated, modular, low-contrast — ground. The code editor panel is a
contextual second hero: it takes visual priority while the player is
writing, then recedes the instant Run is pressed and attention should
shift to the Drone. Log-fragment reveals get one restrained hero beat
(matching Section 2's "hushed, not fanfare" energy) before receding back
into the world as a small permanent mark.

*Anchor: Visual Rule + Principle 1 directly — since the Drone carries all
curriculum-progress and mystery legibility, it must always win the
figure-ground contest; Pillar 3 (watch, don't drive) — the player's eye
must always find the Drone instantly, on any farm size, at any stage.*

---

## 4. Color System

### 4.1 Primary Palette

| Color | Hex | Role / What It Means |
|---|---|---|
| Farm Neutral (Soil & Structure) | `#6E6255` | Tilled soil, fences, rocks, all non-living built structure. Deliberately muted — this is a supporting/recede shape color (Section 3.4). |
| Base Ground Green | `#47614A` | Untilled grass/base tile cover. Desaturated and darker than Crop Life Green on purpose, so growth still visually pops against it. |
| Crop Life Green | `#52C45E` | Reserved exclusively for living plant material. Saturation/value scales with growth stage (pale/desaturated seedling → full saturation at maturity) — this is the color of "alive," and it only ever appears on the organic archetype from Section 3.1. |
| Drone Signature Cyan | `#3FCBE0` | Reserved exclusively for the Drone — its lights, added modules, and any UI element that represents "the Drone / your code acting right now." Never used on plants or structure, so it stays a unique identifier at every one of the Drone's 7 stages. |
| Mystery Amber | `#E0A83C` | Reserved exclusively for recovered-log/mystery moments and the "recovered data" UI treatment from Section 3.3. Not a general header color (see 4.4). |
| Alert Red | `#D8524C` | Errors, timer-critical states, insufficient-resource states. The one universal negative signal. |
| UI Neutrals | `#0E0F16` (panel) / `#F2F1EC` (primary text) / `#8B93A6` (secondary text) | Pure UI infrastructure — not meaningful in-world, just legible chrome. Matches the existing dark-panel convention already in the codebase. |

*Anchor: Visual Rule — most of the palette (Farm Neutral, Base Ground Green)
stays muted/recessive so the Drone and crops carry all the visual
"weight," consistent with "spend complexity on the Drone." Principle 2 —
Crop Life Green scaling with growth stage is a functional/informational
color use, not decorative.*

### 4.2 Semantic Color Usage

- **Green** = alive / growing / good. Used only on organic material (Crop
  Life Green) and, at a brighter UI-tuned tint, on UI positive/success/
  afford states (see 4.4). One meaning, two contexts.
- **Cyan** = the Drone / active code. Reserved for the Drone's own
  geometry and for UI moments where the Drone or a running script is the
  subject — e.g. the existing concept-tag label in `ObjectiveUI.cs`
  (already a near-identical cyan in the current placeholder code) is a
  natural fit for this reservation, and a "script running" status
  indicator would also draw from this hue.
- **Amber/Gold** = recovered / mystery / the former engineer. Exclusive
  to log-fragment reveals and the recovered-data UI sub-language. Seeing
  amber anywhere should mean "this is old data, not live gameplay state."
- **Red** = danger / error / can't. Universal negative — errors, critical
  timers, insufficient resources.
- **Neutral warm gray-brown** = built but inert — soil, structure,
  fences. The "engineered by someone" material from Section 3.2,
  deliberately colorless enough to recede.
- **White / off-white** = default UI text, no semantic charge.

*Anchor: Principle 3 (mystery leaves marks) — Mystery Amber is the
color-language equivalent of that principle: a consistent, exclusive
visual signature so every recovered fragment is instantly recognizable
as the same ongoing thread.*

### 4.3 Per-Area Color Temperature

Not applicable by design. CodeFarm has one persistent farm, not distinct
biomes or zones — Section 3.2 already established that environment
geometry stays consistent as the grid scales 3×3 → 6×6, and the same
logic applies to color: no per-area palette shifts, no "level 4 has a
different color grade than level 1." Any color *change* over time should
come from the Drone's evolving accents (4.1) or from tile-state changes
(soil moisture, growth stage) — never from the world adopting a new
palette wholesale.

*Anchor: Pillar 4 (persistent farm) + Principle 2 (farm changes to
inform) — a color shift is only ever justified if it's reporting a state
change, never atmosphere-for-its-own-sake.*

### 4.4 UI Palette — Explicit Divergences from World Palette

Most UI chrome is pure infrastructure (4.1's UI Neutrals) and doesn't
borrow world meaning at all. Three intentional exceptions, stated
explicitly so they don't get treated as accidents later:

1. **UI success/afford reuses Crop Life Green**, but at a brighter, more
   saturated UI-tuned tint (`#5FE06B` vs. the world's `#52C45E`) for
   contrast against dark panels. This is intentional, not a leak —
   "affordable / good to go" and "growing / alive" are the same
   underlying meaning in this game's world, so sharing the hue is
   thematically coherent as long as the tint is tuned per-context.
2. **UI "script running" indicators borrow Drone Cyan.** When the
   player's code is executing, the UI should visually cede that moment to
   the Drone's color — reinforcing Pillar 3 (watch, don't drive): the UI
   itself steps back and lets Drone-cyan signal "it's acting now, not
   you."
3. **Mystery Amber is narrowed to mystery-exclusive use.** Confirmed:
   Amber/gold is reserved for recovered-log/mystery moments only and must
   not be reused as a general header/title color going forward.

   **Flagged implementation TODO (not part of this document):** the
   current placeholder UI uses gold/amber broadly for section titles —
   `LevelSelectUI.cs` (card title), `ResearchUI.cs` (panel title), and
   `ObjectiveUI.cs` (objective title) all use a gold-family color that is
   not mystery-related. Once implementation begins against this palette,
   those three titles should move to primary text white or a new
   unreserved neutral-warm tone, freeing Amber to mean "recovered data"
   exclusively. This is a UI-programmer follow-up, not a change made in
   this art bible.

### 4.5 Colorblind Safety

Three concrete risk points exist in the current UI, all relying on
red/green alone:

| Risk Point | Current Behavior | Non-Color Backup Needed |
|---|---|---|
| Research panel buy button (afford / insufficient / maxed) | Color-only: green = afford, red = insufficient, gray = maxed (per existing code comment) | Add explicit state via button label text ("Buy" vs. "Need X more" vs. "Maxed") and/or a small icon, not background tint alone |
| Error-line highlight in code editor | Red-tinted bar behind the line | Already has one good non-color cue (cursor jumps to the error line); add a persistent gutter marker (e.g. a `!` icon) so location is legible even if the tint reads as neutral gray |
| Objective progress bar / text on completion | Fill and text shift to green when complete | Add a checkmark icon appended to the completed objective row, not color shift alone |
| Timer text under 10s threshold | Text color shifts to red/orange | Add motion (a slow pulse) alongside the color shift — timing pressure reads through motion even if the hue doesn't register |

*Anchor: none of these are new invention — they're direct fixes tied to
Principle 2 (the farm/UI "changes to inform," and a color-only signal
that a colorblind player can't read is failing that job) and general
accessibility practice (icon/shape + color, never color alone, already
listed as a standing rule in the template's Accessibility section).*

---

## 5. Character Design Direction

### 5.1 Visual Archetype: The Player Is Unseen — the Drone Is the Sole On-Screen Proxy

This game has no rendered player character, and this section does not
invent one. The core fantasy is explicit: "you never move, plant, or
harvest directly." Pillar 3 (watch, don't drive) means the player's
agency is expressed entirely through code, which the Drone then embodies
on screen. Introducing a visible avatar — even something minimal like a
"hands on keyboard" shot or a farmer figure standing at the field's edge
— would work against two things already locked: it would contradict
Pillar 3's off-screen player, and it would compete with Section 3.4's
figure-ground hierarchy, which deliberately reserves "hero shape" status
for the Drone alone. A second on-screen actor would blur exactly the
hierarchy that section was built to protect.

There is no player-character asset category in this Art Bible. The Drone
is the only archetype this section defines.

*Anchor: Pillar 3 (watch, don't drive) + core fantasy ("you never move,
plant, or harvest directly") + Section 3.4 (Drone as sole hero/figure
shape).*

### 5.2 Distinguishing the Drone's 7 Stages at a Glance

With no NPCs, enemies, or allies, the problem this section exists to
solve isn't "distinguish character A from character B" — it's
distinguishing the Drone's own 7 sequential stages from each other
(Sequence → Loop → Function → Variable → Polymorphism → Inheritance →
OOP Design), since Section 3.1 already established that the Drone's
silhouette is the curriculum-progress readout.

Design principle (locked): each stage adds **one new, categorically
different feature**, not more of the same thing. Adding quantity (stage 3
has 2 lights, stage 4 has 3 lights) is a weak strategy — it requires
counting, which doesn't read at a glance. A distinguishing feature must
be a different *kind* of addition each time, so recognition is immediate
pattern-matching, not counting.

The table below is an **illustrative, non-binding direction** — it
demonstrates the principle and shows how each addition can visually rhyme
with the CS concept it represents, reinforcing the curriculum further.
Exact geometry is a concept-art/asset-production decision for a future
pass (Section 8 territory); what's locked here is the underlying rule,
not this specific mapping.

| Concept | Illustrative Addition (non-binding) |
|---|---|
| Sequence | A single light turns on — the first sign of life (one step, done in order) |
| Loop | The light gains a circular/spinning housing (looping motion) |
| Function | A modular clip-on arm appears (a reusable, callable tool) |
| Variable | A small display panel appears (a place where a value is shown) |
| Polymorphism | The arm's tool-head becomes swappable/context-dependent (same interface, different behavior) |
| Inheritance | A second, smaller module visibly branches off the first, sharing its base shape but extended |
| OOP Design | The chassis reorganizes into one unified, cohesive silhouette — every prior add-on reads as part of one integrated system |

*Anchor: Section 3.1 + Principle 1 (Drone as progress bar) directly —
this is the concrete "how" behind that principle's "seven readable
stages, not one generic reskin" requirement.*

### 5.3 Expression / Pose Style Target

**Locked: Restrained Expressive.** The Drone has no face, so state reads
through light behavior and motion quality, not expression. Baseline
behavior is functional — Drone Cyan light patterns communicate state
(steady = idle, brisk pulse = executing, sharp red-tinted flash = error),
and orientation tracks its next target tile. On top of that functional
baseline, small expressive touches are permitted at specific state
transitions only — a brief "perk up" tilt when Run starts, a subtle
"slump" during the Main Menu's dormant state or on error — enough to
build player attachment to a machine whose memory was wiped, without
becoming cartoony.

Two alternatives were considered and rejected: a strictly functional,
zero-expression treatment reads as more disciplined but risks feeling
cold in a way that undercuts the mystery's bittersweet reveal moments
(Section 2); a fully exaggerated, personality-forward animation style
maximizes charm but directly conflicts with Pillar 2's seriousness and
the Visual Rule's restraint, tipping the game's tone toward "cute mascot"
in a way that fights the mystery's more somber undertones. Restrained
Expressive is the middle path — it requires careful animation tuning
(technical-artist territory) to stay on the restrained side of that line.

*Anchor: Pillar 2 (real code, not blocks) sets the ceiling on
expressiveness; Section 2's Main Menu and Level-Complete moods (dormant,
bittersweet, hushed) are why a purely functional treatment alone doesn't
fully serve the mystery — restrained expressiveness earns those beats.*

### 5.4 LOD Philosophy at Grid-Camera Distance

There is currently no camera zoom or inspect system anywhere in the
codebase (`Assets/Scripts` has no zoom, orthographic-distance-change, or
FOV logic) — LOD only needs to serve one fixed viewing distance, not a
close-up inspection mode.

Priority order at that distance, highest to lowest:
1. **Silhouette shape** — always full detail, at any LOD tier. Non-
   negotiable per Section 3's silhouette-first logic.
2. **Primary accent color/light** (Drone Cyan, Crop Life Green by growth
   stage) — must stay legible at gameplay distance; this is where
   Section 4's reserved-hue strategy pays off, since color reads before
   fine geometry does.
3. **Secondary surface detail** (panel seams, bolts, minor geometry) —
   lowest priority; this detail does not read at grid-camera distance
   during gameplay and should not consume asset budget beyond what's
   needed for marketing/trailer close-ups.

*Anchor: Pillar 3 (watch, don't drive) — the player watches from a fixed
distance, not up close, so budget should never go toward complexity that
doesn't survive that distance; Visual Rule — "spend complexity on the
Drone" only counts if that complexity is actually visible at the
distance players experience it.*

---

## 6. Environment Design Language

### 6.1 Architectural Style & Relationship to World History

**Locked: pure utilitarian/engineered architecture, no cozy exception.**
The farm was built and run by one person — the missing former engineer —
as a functional automation research site, not inherited across
generations. That history has a direct visual consequence: everything
built here reads as **utilitarian/functional engineering**, not cozy
rustic farmhouse. No ornamental lattice fencing, no quaint red-barn
charm, no decorative trim — a fence is just posts and wire because that's
what a solo engineer would actually build to get the job done. This is a
deliberate, full contrast with the genre's usual cottagecore register
(Stardew Valley and similar) — stated as an explicit anti-reference
alongside Section 1's anti-pillars: **not cozy/rustic — engineered/
utilitarian, built by one person with function over form, with no
exceptions carved out for warmth.**

This also reinforces the mystery register from Section 1's Principle 3: a
precise, intentional, unornamented world is more unsettling when it's
suddenly empty than a warm homestead would be — abandonment reads harder
against utilitarian architecture. It gives future prop design (Section 8)
a clear filter: does this prop look like something a solo engineer
improvised for a purpose, or does it look decorative/inherited? Only the
former belongs.

*Anchor: unique hook (mystery narrative) — the engineered-not-inherited
framing is what makes "someone built this with intent, then stopped"
(Section 3.2) legible as architecture, not just geometry; Visual Rule —
utilitarian restraint is the architectural expression of "the farm stays
calm," giving the Environment Neutrals from Section 4 an in-fiction
reason to be muted.*

### 6.2 Texture Philosophy

**Stylized flat-shaded, not PBR, not painted.** Color and form carry all
the information — consistent with Section 5.4's LOD priority (silhouette
> accent color > surface detail) and with the fact that zero imported
textures exist in the project today (everything is flat-colored
primitives). PBR would mean committing to a texture/material pipeline,
roughness/metalness authoring, and a much heavier per-asset budget — all
in the wrong direction for a small team matching an FWR-style flat-color
baseline. Hand-painted diffuse textures are a plausible middle ground in
other low-poly games, but they still require an actual texture-painting
pipeline this project doesn't have and doesn't need yet.

Where a texture is genuinely useful — e.g. breaking up banding on a large
flat ground plane — a very subtle, low-frequency gradient or noise map is
permitted, but it must never introduce surface "grain" or detail that
competes with the geometric silhouette read. If it looks like it's adding
detail rather than just softening a flat fill, it's the wrong call.

*Anchor: Visual Rule + Section 3.2 (environment geometry dominates,
angular/geometric) — texture philosophy is downstream of the same "don't
spend complexity on the farm" logic already established; Pillar 4
(persistent farm) — a zero/near-zero texture pipeline scales cheaply as
the farm grows 3×3 → 6×6 without a growing art budget.*

### 6.3 Prop Density Rules

Sparse, and it stays sparse as the farm scales — this isn't a
density-by-area question (there's one farm, not multiple biomes, per
Section 4.3's same logic), it's a density-over-time question, and the
actual unlock data settles it: nothing in `UnlockSystem.cs` unlocks a
structure or decorative prop. Unlocks are either numeric (Speed tiers,
tied to the Drone, not the environment), grid-size expansion (`Expand`),
or new plant *types* becoming available. So the correct model is:

- **Extent grows, density per tile doesn't.** More grid tiles (3×3 →
  6×6) means more total prop instances, but each tile still carries
  roughly the same sparse budget it always had — grid clarity (Pillar
  3's sightlines to the Drone) doesn't get worse as the farm gets bigger.
- **Variety grows, clutter doesn't.** New plant types (Sunflowers,
  Pumpkins, Cactus, etc.) becoming available over time is legitimate,
  functional density growth — it's the organic archetype (Section 3.1)
  doing its job, not decoration.
- **No structure/decoration unlocks exist, and none should be added
  casually.** If a future feature wants to reward progress with a new
  visible structure, it needs to pass Principle 2's test first: does it
  report real state, or is it just celebration? (See 6.4 for the one
  flagged exception.)

*Anchor: Principle 2 (farm changes to inform, never to celebrate) +
Pillar 4 (persistent farm) — density growth is only justified when it's
reporting something true (more space, more available plant types), never
as a reward skin.*

### 6.4 Environmental Storytelling Guidelines

Per Section 1's Principle 3, each recovered log fragment should
correspond to one small, permanent, physical world change — this section
defines what kind of change qualifies. Good candidates read as
**evidence of an interrupted process**, not staged decoration: an
unfinished structure at the farm's edge (something the engineer was
mid-build on when they left), a workbench with tools left out rather than
shelved, a sealed/locked structure that visibly changes state as
fragments are recovered.

**Flagged, non-binding direction (for a future Section 8 spec pass):** a
single persistent structure — e.g. a locked equipment shed — that exists
from the start of the game and visibly opens/changes in small increments
synchronized with story progress would satisfy all three constraints at
once: it reports real narrative state (Principle 2), it's a permanent
world mark rather than a popup (Principle 3), and it's one object in the
one persistent farm (Pillar 4), not a new area. Its exact form is not
locked here — this is a direction to validate in Section 8, not a spec.

What to avoid: floating text, cutscene-triggering zones, or anything that
requires the Drone or player to "walk up and interact." Pillar 3 means
there's no player-controlled interaction with the world at all, so all
environmental storytelling has to be passively visible, not something the
player triggers by approaching it.

*Anchor: Principle 3 (mystery leaves marks, never cutscenes) directly;
Pillar 3 (watch, don't drive) — no interaction-triggered storytelling,
since there's no player input that could trigger it; Pillar 4 (persistent
farm) — a synchronized structure works because there's only one farm for
it to persist in.*

---

## 7. UI/HUD Visual Direction

This section combines visual-style direction (art-director) with a
UX-alignment pass (ux-designer), reconciled by the project owner.
Convergent findings (emoji-icon rejection, Drone-Cyan-as-primary-running-
indicator, minimal/restrained animation philosophy) are locked as
originally drafted. The refinements below fold in ux-designer's
code-level review without reopening Section 4.

### 7.1 Diegetic vs. Screen-Space HUD

The implementation stays screen-space for anything that can't physically
exist in the 3D world in readable form — objectives, code editor,
resource counts, research panel. Section 5.3 established that the Drone
communicates state (idle / executing / error) through its own Drone Cyan
light behavior, and that diegetic channel is confirmed as the primary
source of truth for "is my code running right now" — HUD should not
duplicate it with a redundant transient label.

**Locked: the Run-feedback resolution is a persistent Drone-Cyan status
indicator, not a transient animation.** Restraint (Principle 2 — no
celebratory motion) and clarity (the player needs to always be able to
check current state, not catch a one-off flash) point the same direction
here — this isn't a tradeoff between the two goals, both are served by
the same answer. The indicator must be readable at any moment the player
looks at the Drone, not just at the instant Run is pressed.

*Anchor: Section 5.3 (Drone communicates state via light, not face) +
Section 4.5 (colorblind backups) + Pillar 3 (watch, don't drive) — the
HUD's job is information the Drone can't carry, not a shadow copy of what
it can; Principle 2 — persistent, not celebratory-transient.*

### 7.2 Typography Direction

Clarification: the sharp/flat shape grammar locked in Section 3.3 governs
the code editor's frame and chrome only — panel borders, button shapes,
background fills. It does not extend to line spacing, word wrap, or caret
behavior inside the editor itself; those follow normal code-editor
legibility conventions regardless of shape language, since the editor's
job is to be a genuinely usable text tool (Pillar 2), not a shape-language
showcase.

**Locked: JetBrains Mono as the sole typeface, used everywhere** — not
just the code editor. This is already effectively true in the
implementation (one font, applied globally via `UIThemeConfig`), and it's
a strong thematic fit worth keeping deliberately: a monospace coding font
used for menus, objectives, and dialogue as well as the editor makes the
whole game feel like it's running inside a terminal/IDE, reinforcing
Pillar 2 far beyond the one screen where you type.

Only one weight (Bold) currently has an actual SDF atlas generated, even
though the full family (Thin through ExtraBold, regular + no-ligature
variants) is already bundled in `Assets/Font/`. Recommend a real
weight-based hierarchy instead of one weight doing every job:

| Tier | Weight | Use |
|---|---|---|
| Display (rare) | ExtraBold | Hero moments only — mystery reveal headlines, Main Menu title |
| Section Header | Bold | Panel titles, objective titles (already the current default) |
| Body / Label | Medium or Regular | Buttons, resource counts, standard UI text |
| Secondary / Caption | Regular or Light | Timestamps, muted subtext, log metadata |

**Flagged implementation TODO (not part of this document):** generate SDF
atlases for at least Regular and Medium/SemiBold from the already-bundled
`.ttf` files so this hierarchy is usable — currently every text element
is forced into Bold regardless of role. UI-programmer/technical-artist
follow-up.

**Locked resolution — Section 3.3's mystery contrast is carried by color,
not font.** Since the whole UI is (and stays) monospace, the "distinct
terminal-style" treatment Section 3.3 calls for on recovered-log/mystery
UI cannot come from a font-family contrast — it comes from Mystery Amber
(Section 4) plus a raw/salvaged border treatment. This is the locked
resolution, not an open question.

**Flagged implementation TODO:** `ObjectiveUI.OnLevelComplete()`
currently concatenates the recovered log fragment into the same
`_completeMsg` text field and color as the "concept learned" summary,
separated only by a `"— LOG PHỤC HỒI —"` divider string (confirmed in
code). This needs an actual separate, framed sub-element — its own
panel/border in Mystery Amber, per the locked resolution above — to read
as visually distinct, not just a text divider.
UI-programmer/unity-ui-specialist follow-up.

**Flagged future decision point (not blocking):** syntax highlighting for
the code editor has no colors currently budgeted in Section 4.1's
reserved palette. This needs its own pass once scoped — likely borrowing
from the existing reserved hues with editor-specific tints, or a small
dedicated syntax-highlighting sub-palette. Not resolved here.

*Anchor: Pillar 2 (real code, not blocks) — monospace-everywhere plus
real editor legibility conventions are both expressions of that pillar;
Section 3.3 — clarified boundary between shape grammar (chrome) and text
behavior (legibility).*

### 7.3 Iconography Style

Confirmed convergent with ux-designer's review — locked as originally
drafted. Current makeshift icons are emoji characters (🔒, 🎨, etc.) —
**not acceptable long-term**, for three concrete reasons: emoji render
inconsistently across platforms/fonts (a real risk for a PC Steam/Epic
release wanting one consistent look), they're full-color/illustrated
glyphs that directly conflict with Section 3.3's "no ornamental chrome"
and Section 6.1's utilitarian/engineered register, and they don't scale
cleanly as clean vector shapes at arbitrary UI sizes.

**Locked: flat, geometric, 1-2 tone icons**, built from the same shape
vocabulary as Section 3 (sharp/minimally-rounded, solid fills, drawn from
the locked Color System palette rather than arbitrary full-color glyphs)
— not outlined, and not illustrated. Flat fill is the most consistent
match for Section 1's "flat saturated colors" baseline and Section 6.2's
flat-shaded philosophy.

**Flagged implementation TODO (not part of this document):** a real icon
set needs production (lock icon, sandbox/mode icon, research icons, etc.)
to replace the emoji placeholders — asset-production task, likely
Section 8 territory once scoped.

*Anchor: Section 3.3 (UI echoes world's geometric grammar) + Section 6.1
(utilitarian, not decorative) — emoji are the clearest current violation
of both.*

### 7.4 UI Animation Feel

Confirmed convergent with ux-designer's review — locked as originally
drafted. Current UI animation is minimal (`ColorBlock.fadeDuration`
transitions only, ~0.08-0.1s hover/press color fades) and should stay
that way, made deliberate rather than left as an absence: state-transition
animation (hover, press, panel open/close, a short error "shake" for the
code editor) is fine and should stay snappy (roughly the same 0.08-0.15s
range already in use); flourish animation (bouncy/elastic easing,
particle bursts, celebratory number pop-ins, screen shake on success) is
rejected outright — a "no confetti/fireworks" rule for motion, the same
reasoning Principle 2 already applies to static visuals. Section 7.1's
persistent Drone-Cyan status indicator is the concrete application of
this philosophy to the Run-feedback case specifically.

Section 3.4 established the Drone as the only hero shape that gets
visual complexity; that hierarchy extends to motion too. If a HUD element
and the Drone are both capable of animating at the same moment, the
Drone's motion reads as primary and HUD motion stays secondary, never
competing with or upstaging it.

*Anchor: Principle 2 (farm/UI changes to inform, never to celebrate) —
extended to motion, not just color/shape; Section 3.4 (hero vs.
supporting shapes) — extended to animation timing/priority.*

### 7.5 Concept-Tag Colors Are a Separate, Parallel Palette (Confirmed)

`LevelSelectUI.cs`'s per-concept accent colors (via its `ConceptColors`
dictionary — e.g. LOOP = green, POLYMORPHISM = red-pink) are a
deliberately separate, parallel palette from Section 4.1's meaning-colors
— confirmed by the project owner, no changes. This note exists so a
future session doesn't "fix" it as an accidental collision with the
locked Color System: concept-tag colors exist to differentiate curriculum
concepts from each other at a glance on the level-select screen, a
different job than Section 4's reserved semantic hues (alive / Drone /
mystery / danger), and are allowed to use their own range — including
colors like red that would otherwise carry Alert Red's meaning elsewhere.

*Anchor: none of Section 4's principles are violated — the two palettes
serve different semantic jobs (level-identity vs. world-state) and were
never meant to be the same system.*

### 7.6 Colorblind-Safety Refinements (Implementation-Level Update to Section 4.5)

Section 4.5 stands as originally written; a code-level review refined the
specifics of what's actually implemented today. These are
implementation-detail corrections, not changes to Section 4's principles:

| Risk Point | Refined Finding | Fix |
|---|---|---|
| Research buy button | Worse than originally flagged — label is hardcoded "Unlock" and never changes; "insufficient" and "maxed" collapse to the same disabled-dim look | Label must change per state: "Unlock" / "Need more" / "Maxed" — not color alone |
| Error-line highlight | Narrower gap than flagged — cursor-jump-to-line AND full error text in the log box already exist as non-color backups | Gutter icon is nice-to-have polish, not blocking — deprioritized |
| Objective-complete | Partially solved already — RunScript-type objectives already show a checkmark/dash on completion (confirmed in code) | Extend the same checkmark treatment to numeric-progress objectives for consistency |
| Timer-critical | Fully real gap, zero existing backup — confirmed | Add motion (pulse), but it must stay gentle/non-strobing (no flashing without warning) and should respect a future reduced-motion setting if one is ever added |

*Anchor: Section 4.5 (colorblind safety) + general accessibility practice
— motion-based fixes must not trade one accessibility problem (color-only)
for another (uncontrolled flashing).*

---

## 8. Asset Standards

Co-authored with technical-artist (production-guide half + hard technical
constraints half), reconciled by the project owner. No conflicts between
the two halves — technical-artist's numbers are merged directly into the
structure below as the technical layer under each art-direction call.

### 8.1 File Format Preferences

- **Meshes**: FBX as the standard interchange format from any DCC tool —
  Unity's best-supported path, and the geometry involved (low-poly,
  silhouette-first per Section 3) is simple enough that format overhead
  isn't a concern.
- **Textures**: PNG only. Section 6.2 already restricted texture use to
  rare subtle gradient/noise maps for banding-breakup — there's no PBR
  map stack to justify EXR or other exotic formats.
- **UI images/icons**: PNG with alpha, sRGB color space.

**Material slots (locked):**
- Ground tiles and all plant types: **1 shared material per type**, with
  per-instance state (color/growth variation) driven by vertex color or
  `MaterialPropertyBlock` — never per-instance `Material` instances. Each
  unique `Material` instance breaks SRP Batcher/GPU Instancing, which
  this project needs given its ~2,500 draw-call budget
  (`technical-preferences.md`).
- Drone: **2 shared materials** — Chassis (solid, flat-shaded per 6.2)
  and Drone Cyan Emissive (dedicated, since the emissive cyan needs to
  animate — steady/pulse/flash per Section 5.3 — which is more robust and
  controllable via `MaterialPropertyBlock` on its own material than
  faking through vertex color).
- Stock URP Lit or Simple Lit shaders only — both are SRP-Batcher-
  compatible. No custom/Shader-Graph materials needed for this
  near-textureless, flat-shaded asset set unless a future need arises
  (technical-artist's call if so).
- Material naming follows the same convention as 8.2: e.g.
  `mat_char_drone_chassis.mat`, `mat_char_drone_cyan-emissive.mat`,
  `mat_plant_shared.mat`.

*Anchor: Section 6.2 sets the format ceiling. The material-slot rule is a
constraint-by-proxy from Pillar considerations: a small team's ~2,500
draw-call budget can't afford per-instance materials on repeated
recede-shapes (Section 3.4), so "shared material + property block" is the
only approach consistent with both the render budget and the "farm
recedes, Drone leads" hierarchy.*

### 8.2 Naming Convention Direction

This project has zero imported assets today — this is a first-time
standard, not a migration. Applying the studio-wide convention
(`[category]_[name]_[variant]_[size].[ext]`) with categories defined
specifically for CodeFarm:

| Prefix | Covers | Variant axis |
|---|---|---|
| `char_` | The Drone — the sole "character" archetype (Section 5.1) | Concept stage (Section 5.2: `sequence`/`loop`/`function`/etc.) for meshes; state (`idle`/`executing`/`error`, Section 5.3) is a light/motion behavior, not a separate mesh, so it does NOT get its own filename variant |
| `plant_` | All plant entities (Section 3.1) — its own category rather than folded into `env_`, given its own growth-stage axis | Entity type (matching the actual `EntityType` enum: `carrot`, `sunflower`, `pumpkin`, `cactus`, `tree`, `bush`, `grass`) + growth stage |
| `env_` | Structure/props/terrain — fences, the flagged non-binding locked-shed idea from Section 6.4, tile decoration | Descriptor |
| `ui_` | Icons and UI imagery (replacing the emoji placeholders flagged in Section 7.3) | State (`default`/`hover`/`disabled`) |
| `vfx_` | Reserved, none currently planned | — |
| `mat_` | Materials (Section 8.1) | Object + slot name |

Examples: `char_drone_loop_01.fbx`, `plant_carrot_mature_01.fbx`,
`env_shed_locked_01.fbx`, `ui_icon_lock_default.png`,
`mat_char_drone_chassis.mat`.

Size suffix: reserved for texture/image assets where it maps to real
pixel dimensions (see 8.3) — meshes don't get a meaningful size token, so
mesh filenames omit it rather than forcing an arbitrary `_large`/`_small`.

*Anchor: Section 5.2 (stage-as-variant) + Section 3.1 (plant as its own
archetype) directly determine the category/variant structure — this
isn't a generic convention, it's this game's shape language translated
into filenames.*

### 8.3 Texture Resolution Tiers

Given Section 6.2's near-zero texture philosophy and Section 5.4's
silhouette/color-first LOD priority, resolution needs are deliberately
small everywhere:

| Use | Max Resolution | Notes |
|---|---|---|
| Ground/large-surface banding-breakup (the only sanctioned "real" texture use per 6.2) | 128-256px | Single-channel where possible, BC4 compression; tileable, default mips only |
| UI icons | 64-128px | Matches the flat 1-2 tone icon style locked in Section 7.3 |
| UI panel/frame textures (if ever needed beyond solid-color fills) | ≤128px, 9-sliced | Prefer solid-color Image components with no texture at all where possible |

**No texture in this project should exceed 256px.** The banding-breakup
ceiling was tightened from an initial 512px draft to 128-256px —
justified directly by Section 6.2: at 512px this subtle gradient risks
reading as surface grain (exactly what 6.2 rules out); 128-256px with
BC4/single-channel compression keeps it below the threshold where it
could be mistaken for detail rather than a soft fill.

**Texture memory**: no firm project-wide ceiling exists yet
(`technical-preferences.md`'s Memory Ceiling is explicitly TBD) — but
this asset category alone (near-textureless, capped at 256px per the
table above) is confidently estimated at **under 10MB total**, regardless
of what that project-wide ceiling ends up being. This is a scoped
estimate for this category, not a claim about the whole project's budget.

*Anchor: Section 5.4 (silhouette > accent color > surface detail) sets
the ceiling; the tighter 128-256px number is the concrete threshold below
which "banding-breakup" can't be mistaken for "surface detail."*

### 8.4 LOD Level Expectations

Section 5.4 already locked the priority order (silhouette > accent
color/light > surface detail) and confirmed no zoom/inspect camera
exists — so LOD tiering itself has limited value here. **Single LOD
(LOD0 only) for all gameplay assets.** A traditional LOD0/1/2/culled
chain exists to fade out detail at distance for assets that start
detailed; this project's assets should start cheap (low-poly,
silhouette-first) rather than being authored heavy and faded down.

**Exception**: if marketing/trailer close-ups ever justify a
higher-detail Drone version, that should be a separate, explicitly named
asset (`char_drone_promo-hires_01.fbx`), never a LOD tier of the gameplay
asset — keeps the shipped-build budget honest.

**Poly budgets:**

| Asset | Budget |
|---|---|
| Drone (single mesh) | 1,500-4,500 tris |
| Drone (if modular) | Base chassis 1,000-1,500 tris + 100-400 tris per attachment |
| Plant, single-blob types (Bush, Sunflower, Pumpkin, Cactus, Tree) | 80-250 tris mature |
| Plant, clump types (Grass, Carrot) | 150-350 tris, **as one authored mesh** — not multiple runtime-composited primitives (see flagged TODO below) |
| Ground tile | ≤50 tris |
| Repeated prop (fence post, rock, etc.) | 50-150 tris |
| One-off hero prop (the flagged locked-shed from Section 6.4) | 800-1,500 tris |

**Flagged implementation TODO — real, code-verified performance risk:**
`PlantVisualizer.BuildGrass()` currently spawns 35 separate primitive
renderers per grass tile, and `BuildCarrot()` spawns 36 per tile, each
with a unique `Material` instance. On a fully-planted 6×6 grid this is up
to ~1,260 renderers for grass alone — over half of the entire ~2,500
draw-call budget spent on the lowest-priority "recede" asset category
(Section 3.4), before the Drone, tiles, or UI are even counted, and the
per-instance materials defeat SRP Batcher/GPU Instancing entirely. This
needs to become one authored mesh per plant type, matching the poly
budgets above, not N runtime-composited primitives. Flagged for
gameplay-programmer/engine-programmer follow-up — not resolved in this
document.

**Flagged implementation TODO — growth-stage geometry gap:** Section 3.1
requires growth stage to read as "a silhouette progression" (shape gets
larger and more complex with maturity), but current `PlantVisualizer.cs`
only does uniform mesh scaling (0.5→1.0 lerp), not discrete stage
geometry. Honoring 3.1 as locked means authoring 2-3 discrete stage
meshes per plant type (seed/sprout/mature), swapped at growth thresholds.
Real production-scope increase over the current placeholder approach —
flagged for producer/scope discussion, not resolved here.

**Flagged architecture recommendation (non-binding, implementation-
owner's call):** consider authoring the Drone as 7 discrete complete
meshes (one per concept stage, swapped on unlock) rather than a
runtime-composited toggle-attachment approach — simpler to author and
test, avoids clipping/attachment-alignment risk between modules, and
keeps the Drone at a fixed 1 renderer / 2 materials regardless of which
stage is active. Not locked — a recommendation for whoever implements
Section 5's stage system to weigh.

*Anchor: Section 5.4 (fixed camera distance, no zoom) justifies
single-LOD; Section 3.1 (growth-as-silhouette-progression) is why plants
need more than scale alone; Section 3.4 (Drone as sole hero/recede
hierarchy) is why the grass/carrot draw-call risk matters — the game's
entire performance budget shouldn't be dominated by the category
explicitly designed to recede.*

### 8.5 Export Settings Philosophy

- **Scale**: 1 unit = 1 meter (Unity default), authored against the
  actual grid tile size already established in code (~0.92 units per
  tile, per `PlantVisualizer.cs`'s own comments) — new assets should be
  sized knowing their real footprint against that tile, not scaled
  arbitrarily after import.
- **Pivot**: bottom-center for all grid-placed objects. This is a hard
  requirement, not a style preference — the existing runtime placement
  code (`ApplyCylinderTransform`/`ApplySphereTransform` in
  `PlantVisualizer.cs`) already assumes bottom-anchored geometry. An
  imported mesh with a different pivot will visually float or sink
  without code changes.
- **Lighting**: no baked lightmaps / no UV2 needed — Section 6.2's
  flat-shaded philosophy means lighting comes from the scene's
  directional light plus material color, not baked textures.
- **Collision**: none expected on visual-only assets. Both current
  visualizer scripts explicitly destroy auto-generated colliders
  (`Object.Destroy(col)`) since gameplay uses grid-logical placement, not
  physics — exported meshes follow the same convention unless a future
  feature explicitly needs collision.
- **Internal naming**: match the external filename convention inside the
  file where the DCC/pipeline allows it — current code already names
  GameObjects meaningfully (`DroneBody`, `DroneNose`, `PumpkinBody`, and
  `UpdateVisual()` even looks objects up by name at runtime), so imported
  assets need to preserve that discoverability, not just look right.

**Importer settings (locked):**
- Mesh Compression: Low for plants, Medium for Drone/environment.
- Read/Write: OFF by default (enable per-asset only if a specific runtime
  mesh-manipulation need arises).
- Smoothing: import explicit smoothing groups authored in the DCC tool,
  not Unity's angle-based auto-smooth — auto-smooth would soften exactly
  the hard-edged silhouette Section 3 relies on for the Drone/environment
  geometric read.
- Material Creation Mode: None (materials are hand-authored per 8.1's
  Material Slots rule, not auto-generated per-mesh by the importer).
- GPU Instancing: enabled on all shared materials — required for the
  shared-material approach in 8.1 to actually deliver its draw-call
  savings.
- FBX export scale factor: 1, with "Convert Units" enabled, consistent
  with the 1 unit = 1 meter / ~0.92-unit-tile scale reference above.

*Anchor: these importer settings are the mechanical enforcement of
decisions already locked elsewhere — smoothing groups protect Section
3's silhouette-first shape language; GPU Instancing + Material Creation
Mode None protect the material-slot/draw-call discipline from 8.1.*

---

## 9. Reference Direction

Five references total, each mapped to a distinct locked decision so no
two point the same direction. FWR anchors the set as primary; the other
four each fill a gap FWR doesn't need to cover.

| Reference | Medium | Draw From (specific element) | Explicitly Avoid / Diverge |
|---|---|---|---|
| **Farmer Was Replaced** (primary, locked since Section 1) | Game | The baseline itself: minimal/geometric low-poly forms, flat saturated colors, calm uncluttered farm-grid presentation. Every other reference below builds around this without touching it. | N/A — this is the anchor, not a divergence point. |
| **Human Resource Machine** | Game | How it makes an abstract programming concept *legible through a character's physical state* — the little office worker visibly holding/moving what the program is doing. Draw from this specifically for Section 5.2's problem: making the Drone's 7 concept-stages readable at a glance through embodied, physical change. | Its whimsical, cheerful, cartoon-office tone and diagram-flat background presentation. CodeFarm's world stays a grounded 3D farm (per FWR), not a schematic office space, and the Drone's "Restrained Expressive" register (Section 5.3) is more subdued than HRM's chirpy character animation — don't import the personality level, only the legibility technique. |
| **TIS-100** (Zachtronics) | Game | Its commitment to monospace-only typography and a genuinely austere, "this is a real technical tool" presentation — validates that Section 7.2's "JetBrains Mono everywhere" and Section 6.1's strict utilitarian-architecture rule can carry an entire game's identity without feeling cold or unfinished. | Its almost total absence of a "world" — TIS-100 is manual + editor with no environment at all. CodeFarm must keep FWR's living, growing 3D farm; the code editor's technical austerity should not bleed into the environment, which needs to stay alive per Principle 2 and Crop Life Green's "alive" meaning. |
| **The Talos Principle** | Game | Its narrative-delivery method: recovered text logs in a purposefully-engineered, then-abandoned research space, told entirely through found data rather than characters or cutscenes. Draw from this specifically for Section 1's Principle 3 (marks, never cutscenes) and Section 6.1/6.4's "someone built this with intent, then stopped" mood. | Its heavier philosophical dialogue and photorealistic rendering. CodeFarm's log fragments stay terse (2-3 lines, per the anti-pillar against heavy narrative) and low-poly — take the *structure* of log-as-storytelling, not its tone-weight or fidelity. |
| **Thomas Was Alone** | Game | How flat-colored geometric primitives with no faces carry emotional identity and state purely through color, simple motion, and light — a direct existence-proof for Section 5.3's "expression without a face" and Section 4's reserved-hue-as-meaning system (one color, one meaning, consistently). | Its constant narrated dialogue (a warm narrator voicing character thoughts throughout). CodeFarm's anti-pillar explicitly rejects that register — the Drone's state must read through color/motion alone, with no narration layer added to compensate. |

Each secondary reference maps to exactly one already-locked decision (HRM
→ Section 5.2 stage-legibility; TIS-100 → Section 7.2 typography +
Section 6.1 architecture; Talos Principle → Section 1 Principle 3 +
Section 6.4 mood; Thomas Was Alone → Section 5.3 expression + Section 4
color-as-meaning), so the set is additive rather than four variations on
"also minimalist."

*Anchor: this section doesn't introduce new direction — it's evidence
that four of the boldest, most unusual calls already locked in this
document (monospace-everywhere, faceless-expressive machine, log-only
narrative delivery, embodied-concept legibility) each have a proven
precedent, which should make them easier to defend to the team and easier
for concept artists to onboard against.*
