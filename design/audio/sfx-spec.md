# SFX Spec — Procedural Audio Events

Source of truth for the sonic behavior of every SFX event exposed by
`SoundManager` (`Assets/Scripts/Manager/SoundManager.cs`). All sounds are
currently **procedurally generated** at runtime (sine/square wave + envelope,
see `GenerateBeep` / `GenerateChime`); the manager will transparently prefer a
real audio file at `Assets/Resources/SFX/{key}.*` if one is ever dropped in,
with no code changes required. This doc describes the *intended* sonic
character so that:

- Real audio replacements can be sourced/authored to match the same feel.
- New events follow the same palette and mixing conventions.
- Engineers wiring up new triggers know the target spec without guessing.

All events play on a single shared 2D `AudioSource` (`spatialBlend = 0`),
gated by one global `volume` (default `0.45`, user-adjustable via Pause menu
slider, persisted in `PlayerPrefs["CF_Volume"]`). There is currently no bus
routing beyond this single source — see **Mixing Notes** below.

---

## Event Index

| Key | Trigger | Waveform | Base Freq | Duration | Volume Scale | Status |
|---|---|---|---|---|---|---|
| `harvest` | Drone harvests a mature plant | sine | 440 Hz | 0.08 s | 1.0 | Implemented |
| `plant` | Drone successfully plants an entity | sine, descending | 330 Hz → ~198 Hz | 0.12 s | 1.0 | Implemented (revision applied) |
| `move` | Drone completes a move action | sine | 220 Hz | 0.04 s | 0.5 | Implemented |
| `click` | Generic UI click | sine | 600 Hz | 0.04 s | 1.0 | Implemented |
| `error` | Invalid/failed action | square (harsh) | 150 Hz | 0.22 s | 1.0 | Implemented |
| `timeup` | Level timer expires | square (harsh), descending | 180 Hz → ~108 Hz | 0.35 s | 1.0 | Implemented |
| `levelcomplete` | Level objective completed | chime (3-note major triad) | 523 Hz root | 0.35 s | 1.0 | Implemented |
| `unlock` | Research/unlock purchased | chime (3-note major triad) | 660 Hz root | 0.18 s | 1.0 | Implemented |
| `edgewrap` | Drone move wraps across a world edge | sine, ascending | 220 Hz → ~264 Hz | 0.10 s | 0.5 | Implemented — replaces move sound on wrap frames |

---

## Per-Event Specifications

### `harvest`
- **Description**: Short, clean pluck-like confirmation that a resource was collected.
- **Reference**: Kenney "Farm Sounds" pickup/coin-style blip; Zelda-esque item-get without the fanfare tail.
- **Frequency character**: Pure sine, mid register (440 Hz / A4). No harshness — this is a positive, frequent event.
- **Duration**: 80 ms. Deliberately short since harvest can repeat rapidly during grinding/farming loops.
- **Envelope**: Linear fade-out over full duration (no attack transient beyond sample 0).
- **Volume**: Full scale (1.0 × global volume).
- **Spatial**: 2D, non-positional.
- **Variation**: None currently. **Recommendation**: add ±5% pitch randomization if harvest spam becomes noticeably repetitive during playtests (grinding loops are the highest-frequency trigger in the game).
- **Trigger**: `Drone.DoHarvest()`, only when `drops.Count > 0` (silent on empty-tile harvest attempts).
- **Concurrency**: Single shared AudioSource with `PlayOneShot` — overlapping harvests will layer, not steal/cut each other off. No cooldown currently enforced.

### `plant`
- **Description**: Soft confirmation "thunk" that something was placed in the soil.
- **Reference**: Muted, slightly duller than `harvest` — grounded/earthy rather than a pickup chime.
- **Frequency character**: Sine, 330 Hz (E4) — a fourth below harvest's pitch, keeping the two events distinguishable by ear despite similar duration/timbre.
- **Duration (current)**: 100 ms.
- **Duration (proposed)**: **120 ms**, with a **descending** pitch sweep (currently plant is flat-pitch; descend adds a gentle downward glide across the duration, same technique already used by `timeup` at 40% depth). Rationale: differentiates "placing something down" from "picking something up" — a falling pitch reads as "settling into the ground," reinforcing the plant/harvest sonic pairing (rising vs. falling) without changing the frequency register.
- **Envelope**: Linear fade-out (unchanged).
- **Volume**: Full scale (1.0 × global volume).
- **Spatial**: 2D, non-positional.
- **Variation**: None. Low priority for randomization — planting is deliberate/lower-frequency than movement or harvest.
- **Trigger**: `Drone.DoPlant()`, only on successful `_grid.PlantAt(...)` (silent on blocked/insufficient-resource attempts — those should route through `error` instead; currently they only `Debug.Log`, see **Open Question** below).
- **Concurrency**: Same shared source, no cooldown.

### `move`
- **Description**: Very quiet, low-key tick — a background confirmation, not meant to draw attention. This is the single most frequent event in the game (fires on every grid step).
- **Reference**: Almost sub-perceptual "tick"/rotor-blip, closer to a UI micro-interaction than a game SFX.
- **Frequency character**: Sine, 220 Hz (A3) — lowest of the "positive action" sounds, keeps it from masking harvest/plant when they overlap (e.g., move-then-harvest in a fast script loop).
- **Duration**: 40 ms — shortest event in the palette.
- **Volume**: **0.5× scale** — half the global volume, the only event below full scale besides the proposed `edgewrap`. This is intentional: at full volume, repeated moves during scripted/automated drone runs become fatiguing.
- **Spatial**: 2D, non-positional.
- **Variation**: None. **Recommendation**: highest-priority candidate for pitch randomization (±3-5%) if/when real audio files are authored — this is the sound players will hear thousands of times per session.
- **Trigger**: `Drone.DoMove(dir)` — fires unconditionally on every move, including wraps (see `edgewrap` below for the proposed differentiation).
- **Concurrency**: No cooldown; can rapid-fire if drone script issues moves faster than `actionDuration`.

### `click`
- **Description**: Neutral UI confirmation tone.
- **Reference**: Standard flat UI click, no character/personality — meant to be invisible/functional.
- **Frequency character**: Sine, 600 Hz — highest pitch in the "neutral" tier, sits above gameplay SFX so UI reads as a distinct layer.
- **Duration**: 40 ms.
- **Volume**: Full scale.
- **Spatial**: 2D, non-positional.
- **Trigger**: Generic UI click call sites (buttons, menu navigation — not tied to a single script location in this pass).
- **Concurrency**: No cooldown.

### `error`
- **Description**: Blunt, slightly unpleasant buzz signaling an invalid/blocked action.
- **Reference**: Short square-wave buzz — deliberately the only "harsh" waveform besides `timeup`, reserved for negative feedback so the harsh timbre stays meaningful.
- **Frequency character**: Square wave, 150 Hz — the lowest fundamental in the palette, gives it a "wrong buzzer" quality distinct from all the sine-based positive events.
- **Duration**: 220 ms — noticeably longer than the positive one-shots, so it reads as deliberate feedback rather than a stray blip.
- **Volume**: Full scale.
- **Spatial**: 2D, non-positional.
- **Trigger**: Currently **not wired to any call site** in `Drone.cs` — invalid plant/till/use-item attempts only `Debug.Log` today (see **Open Question**).
- **Concurrency**: No cooldown; should probably get one if/when wired up broadly (repeated invalid actions in a loop would currently spam the buzz).

### `timeup`
- **Description**: The one "alarm-adjacent" sound in the game, but deliberately softened — a descending buzz rather than a klaxon.
- **Reference**: Falling-pitch square buzz, closer to an old arcade "time's up" cue than an emergency alarm.
- **Frequency character**: Square (harsh), starting at 180 Hz and **descending 40% over the duration** (ends ~108 Hz) — the pitch drop reinforces "running out," analogous to a deflating/dying tone.
- **Duration**: 350 ms — longest event in the palette, appropriate for a session-ending cue that shouldn't be missed.
- **Volume**: Full scale.
- **Spatial**: 2D, non-positional.
- **Trigger**: Level timer reaching zero.
- **Concurrency**: Fires once per level; no cooldown needed given trigger frequency.

### `levelcomplete`
- **Description**: Bright, rewarding 3-note major-triad chime — the biggest positive payoff sound in the game.
- **Reference**: Classic "success fanfare" shorthand — root, major third, perfect fifth played as a fast ascending arpeggio.
- **Frequency character**: Sine, 3 notes at 523 Hz / 654 Hz / 785 Hz (523 × 1.0 / 1.25 / 1.5 — major triad ratios), root pitched at C5.
- **Duration**: 350 ms total, split evenly across the 3 notes (~117 ms each) with per-note linear fade-out.
- **Volume**: Full scale.
- **Spatial**: 2D, non-positional.
- **Trigger**: Level objective completion.
- **Concurrency**: Fires once per level completion.

### `unlock`
- **Description**: Same chime construction as `levelcomplete` but shorter and pitched higher — a lighter "purchase confirmed" cue rather than a full session payoff.
- **Reference**: Same major-triad arpeggio technique as `levelcomplete`, deliberately reused so the player learns "ascending chime = good economic event" as a consistent sonic language.
- **Frequency character**: Sine, 3 notes at 660 Hz / 825 Hz / 990 Hz (660 × 1.0 / 1.25 / 1.5), root pitched at E5 — a fifth above `levelcomplete`'s root, keeping it audibly distinct and "smaller."
- **Duration**: 180 ms total (~60 ms/note) — roughly half of `levelcomplete`'s duration, reinforcing that this is a smaller-stakes reward.
- **Volume**: Full scale.
- **Spatial**: 2D, non-positional.
- **Trigger**: Research/unlock purchase confirmed.
- **Concurrency**: Can fire back-to-back if multiple unlocks are purchased quickly; no cooldown, acceptable given low natural trigger frequency.

### `edgewrap` — Implemented
- **Description**: A distinct micro-variant of `move` for the specific case where a move causes the drone to wrap around a world edge (teleport from one side of the grid to the opposite side). Currently, wraps are sonically identical to a normal move — this proposes giving the player an audible cue that something unusual (a teleport, not a normal step) just happened.
- **Reference**: Same register/family as `move` (so it still reads as "a move happened") but with an **ascending** pitch sweep, functioning as the inverse/complement of `plant`'s proposed descend — rising pitch = "leaving/launching off the edge," consistent with the plant (falling = settling) vs. edgewrap (rising = launching) pairing.
- **Frequency character**: Sine, starting at 220 Hz (matches `move`'s base pitch for family continuity) ascending to roughly 264 Hz (+20%, i.e. a major third up) over the duration.
- **Duration**: 100 ms — longer than a normal `move` (40 ms) since the pitch sweep needs enough time to read as intentional rather than a pitch artifact, but still short enough not to feel like a separate "event" layered on top of the move.
- **Envelope**: Linear fade-out, consistent with the rest of the beep family.
- **Volume**: **0.5× scale**, matching `move` — this is a variant of move, not a new tier of feedback, and should not be louder/more attention-grabbing than the harvest/plant/unlock tier.
- **Spatial**: 2D, non-positional.
- **Variation**: None planned initially.
- **Trigger**: `Drone.DoMove(dir)` — computes `rawX`/`rawY` (pre-modulo) and checks `< 0 || >= WorldSize` before wrapping `Position`. Since `move` was never actually wired to a sound call in `DoMove()` prior to this change, there was nothing to layer on top of — `edgewrap` is the only sound `DoMove()` plays today.
- **Concurrency**: Replaces `move`'s call on the wrap frame (resolved — see below), not layer on top of it.
- **Resolved design question**: Confirmed **replace**, not additive — a wrap sounds like one event.

---

## Mixing Notes

- **Single bus**: All events currently route through one `AudioSource` with one global `volume` multiplier — there is no separate music/SFX/UI bus split in the current implementation. If music is added later, this will need bus separation to support independent ducking.
- **Relative volume tiers** (as implemented today):
  - **Full (1.0×)**: `harvest`, `plant`, `click`, `error`, `timeup`, `levelcomplete`, `unlock`
  - **Half (0.5×)**: `move`, and proposed `edgewrap`
  - The 0.5× tier exists specifically to prevent the highest-frequency event (`move`) from fatiguing the ear or masking the full-volume "reward" tier (`harvest`, chimes) when they land on the same/adjacent frames.
- **Frequency masking considerations**:
  - `move` (220 Hz) and `plant` (330 Hz proposed to stay flat register) are close enough in register that a move-then-plant in quick succession could partially mask each other; the 0.5× volume on `move` mitigates this.
  - `error` (150 Hz square) is the lowest fundamental and uses a harsh waveform specifically so it cuts through even if a sine-based positive event is still tailing off.
  - `edgewrap` reuses `move`'s base frequency and volume tier by design, to stay in the same perceptual "lane" as movement rather than competing with the harvest/chime reward tier.
- **No ducking implemented**: No event currently ducks any other (e.g., `timeup` does not duck ambient/music, since no music layer exists yet). Flag for revisit once a music system exists — `timeup` and the chime events are the most likely candidates to want a ducking pass.
- **No concurrency caps**: `PlayOneShot` allows unlimited overlapping instances of any event. The only events at real risk of problematic stacking are `move` (highest frequency) and `error` (if wired to a spammable trigger) — see per-event concurrency notes above.

---

## Open Questions / Follow-Ups (for audio-director / engineering)

1. **`error` is unwired**: `Drone.cs` currently only `Debug.Log`s on failed plant (insufficient resources, blocked tile, not unlocked) and other invalid actions — `SoundManager.Instance.PlayError()` is never called from gameplay code. Should these failure paths call `PlayError()`? This seems like a gap independent of the `edgewrap`/`plant` proposal.
2. **`plant` duration/descend change**: Implemented (0.10s → 0.12s + descend).
3. **`edgewrap` replace-vs-additive**: Resolved as replace; implemented.
4. **Variation/pitch-randomization backlog**: `harvest` and `move` are the two highest-frequency events and the best candidates for round-robin/pitch-randomization work if repetition fatigue comes up in playtesting. Not urgent for procedural placeholder audio, but should be first in line once real SFX files are authored.
