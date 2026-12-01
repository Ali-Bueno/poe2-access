# Dodge Roll: detecting it and its "in time" window

Goal (docs/tutorial.md section 5 and section 8 items 2-3): say "esquivado" for a real roll, and judge the dodge drill's
press as "a tiempo", "pronto" or "tarde" against the blow the warning stands for. Study of 2026-11-30, offline only
(build on disk, 0.5.5f data; no game, host or live read). Tags: **CONFIRMED** = read from the game's files or the plugin's
code; **LIKELY** = one source or an inference from CONFIRMED facts; **UNKNOWN** = needs a live check.

Method: the game's bundles dumped with `tools/research/gamedata/dumper` (`.act`, `.ot`, `.ao`, `.atl`, `.amd`, `.csd`,
`data/balance/*.datc64`), tables read with `tools/research/gamedata/dat.py` (scratch copy; nothing added to the repo).

## 1. Detecting a real roll, read-only

### What the plugin already reads (CONFIRMED, code)

- The player's current animation: `Actor.Animation` (Actor +0x8B0) turned into a name by `AnimationNames.Of`
  (`Services/Combat/AnimationNames.cs:9`). Used per frame by `ShieldWatch.Tick` (`Services/Combat/ShieldWatch.cs:58`, feeds
  `ShieldStance.Update`, `Services/Combat/ShieldStance.cs`) and by `PerfectTimingWatch.Tick`
  (`Services/Combat/PerfectTimingWatch.cs:51`, `PerfectTimingChannel`). exe-layouts.md "The animation record": +0x8B0 is
  the layered animation that shows, "the right field for the dodge and shield cues"; it was read live for crossbow, monk
  and run clips.
- The current action type: Actor +0x120, a ushort that is the hash of an `ActionTypes.dat` Id
  (dodge-timing.md section 1 table, row +0x120; `AttackClock.ActionId`, `Services/Combat/AttackClock.cs:154`; carried out
  by `AttackReader.Read` as `AttackSnapshot.ActionType`, `Services/Combat/AttackReader.cs:108,194`, gated by
  `AttackFieldCheck.ActionTypeKnown`).
- The player's AnimationController (clip index, position, speed, start/end) through Animated +0x350
  (`AttackReader.Playing`, `Services/Combat/AttackReader.cs:136`; `PerfectTimingWatch.cs:55` already calls it for the
  player), so the roll's clip position in seconds is readable too.

### What identifies the roll (CONFIRMED, game files)

1. **Animation names.** `Metadata/Characters/Character.act` lines 195-200 and 4033-4034 bind the roll to the
   Animation.dat ids `DodgeRoll` (row 268), `DodgeRollBack` (402), `DodgeRollMoveCancel` (656), `DodgeRollBackMoveCancel`
   (657), `DodgeRollSprint` (799), `DodgeRollBackSprint` (809). Floating forms: `FloatDodgeRoll` (721), `FloatDodgeRollBack`
   (722), `FloatDodgeRollSprint` (878), `FloatDodgeRollBackSprint` (879); cannon forms 865-868 (`CannonDodgeRoll...`). The
   clips are `dodge_roll_<weapon>_<offhand>_01[_bwd][_moving|_sprinting]` (wildcard `*` = the held weapons) on
   `Metadata/Characters/Timelines/base_dodge_roll/base_dodge_roll.atl` (230 animations, 224 `dodge_roll_*` clips); cosmetic
   rolls only swap the timeline (`timeline_variation DodgeRoll::N`, Character.act 1651-1666), the animation name stays.
   Row numbers are of this build's Animation table (1088 rows); the plugin reads names through the catalog
   (`GameIds`), not row numbers.
2. **Action type** `DodgeRoll`: ActionTypes.dat row 447, Id `DodgeRoll`, `unk1_8` = 60748 = 0xED4C, equal to the value
   dodge-timing.md noted live ("0xED4C `DodgeRoll`", row +0x120). The skill `DodgeRollPlayer` (GrantedEffects row 25,
   ActiveSkills `dodge_roll`, `ActionType` 447, animation `DodgeRoll`) is what runs.
3. **A state stat** `is_dodge_rolling` (Stats row 19304) and the buff-less stats `dodge_roll_can_avoid_all_damage`
   (19731, text "Dodge Roll avoids all Hits", stat_descriptions.csd:246987) exist, but reading stats needs a path the plugin
   does not have (no new offsets): not recommended.

### Recommendation

Primary signal: **the player's animation name starts with `DodgeRoll`** (also `FloatDodgeRoll`, `CannonDodgeRoll`), read
exactly as `ShieldStance` reads its names: zero new offsets, the field is already validated live (CONFIRMED reader, LIKELY
that the roll shows in +0x8B0 like the other layered actions, since the shield, perfect-timing and crossbow clips do).
Secondary, as a cross-check and for the sub-frame start: the action type 0xED4C from the existing `AttackReader`
snapshot of the followed player (it already survives a field-protection check). Use a tiny pure class like `ShieldStance`
(names in `catalog/game-names.txt` as `AnimationStart`/`Animation` rows so the data step checks a patch kept them;
`GameNames.cs:54-55` is the pattern). The roll ends when the name stops matching; a chained second roll shows as the
same name continuing, so count a new roll on a gap or on `AnimationController` position going back to ~0.

New field needed: none. Live validation later (Section 4).

## 2. What the roll does against a blow

### Facts

- **Invulnerable part (CONFIRMED, data).** In `base_dodge_roll.atl`, the gameplay layer `GP_dodge_roll_base_01` (view of
  `dodge_sword_unarmed_01`, 1000 ms long in `Art/Models/CharactersFour/Animations/BaseDodgeRoll/OneRig.amd`) carries an
  `ActiveDodgeEventType` named `dodge` from **0.000 s to 0.5285 s** (clip time). Other events of that layer:
  `start_target_update` 0-1.0 s (steering), `lock_cancelling` 0.017-0.800 s, `sprint_start` at 0.500 s. The other 223
  clips carry no events of their own (they are views/inherits of this layer and the FX/AU layers: LIKELY that they use the
  same window; UNKNOWN per clip). Wiki text agrees: "the first half of the roll animation avoids damage (grants
  i-frames) from projectiles and non-AoE attacks" (poe2wiki.net/wiki/Dodge_roll, via search snippet; the page itself was
  blocked by Anubis). Sportskeeda: i-frames only at the start of the animation.
- **What it avoids (CONFIRMED + LIKELY).** The stats `skill_can_be_avoided_by_dodge_roll`, `base_skill_can_be_avoided_by_dodge_roll`,
  `base_skill_cannot_be_avoided_by_dodge_roll`, `base_skill_cannot_be_avoided_by_dodge_roll_or_blocked`,
  `..._or_evaded_or_blocked` (Stats rows 18273-18276, 23890) mean avoidance is a per-skill flag (a boss skill can bypass
  it: boss-guides.md:389 "Teleport Slam bypasses dodge roll and block"). `dodge_roll_can_avoid_all_damage` (19731, "avoids
  all Hits") widens it, `virtual_dodge_roll_cannot_avoid_damage` / `base_dodge_roll_cannot_avoid_damage` (19679, 22956)
  turn it off (Bulwark per wiki). Wiki/guides: projectiles and non-AoE hits are avoided, AoE and ground effects are not
  (LIKELY; the flag per monster skill is in the data and could be listed later).
- **Duration (LIKELY).** Clips are 1000 ms at clip speed 1 (amd, all `dodge_*` clips); PC Gamer/guides say "slightly over
  a second", you can roll again as you stand. `lock_cancelling` to 0.8 s and `player_allow_dodge_roll_cancel = 1`
  (Character.ot:90) let other actions cancel before the end. Distance `dodge_roll_base_travel_distance` = 46
  (DodgeRollPlayer stat set).
- **Speed (LIKELY).** Movement speed scales roll speed and distance (poe2wiki Movement speed / Dodge roll via search);
  Action Speed does, Skill Speed does not ("not considered a Skill", `skill_is_not_considered_a_skill` in the stat set);
  `dodge_roll_speed_+%` ("{0}% faster Dodge Roll") exists. The clip's real rate is on the AnimationController
  (+0x1B0/+0x178) and `AttackClock.Rate` already folds it, so the window can be scaled live: window_ms = 528.5 / rate.
- A bare `dodge_sword_unarmed_01` clip has a `speedchange` event at 750 ms (and `_02` clips 583/500 ms): its value is not in
  the data read; UNKNOWN whether the roll's tail speeds up.

### The window for the drill

Take T = the blow (the mod's estimate: warning plays at T - 500 ms, `LeadMs`; the Miller's freeze at T - 300 ms,
dodge-timing.md section 6). The roll protects while the blow lands inside [roll start, roll start + 528.5 ms / rate].
Roll start = the press + input-to-action latency (UNKNOWN, expected one to a few frames, ~30-60 ms; the host also reads at
up to 20 frames a second in the background, 50 ms steps).

| Press at (P, before T) | Verdict | Reason |
|---|---|---|
| 60 ms to ~500 ms | **a tiempo** | roll started before T, T still within the first 528 ms; 60 ms covers latency, 500 ms keeps a margin below 528 |
| more than ~500 ms | **pronto** | the i-frames end (roll start + 528) before T: the blow lands in the roll's second half |
| less than ~60 ms (or after T) | **tarde** | the roll starts at or after T |

LIKELY for the shape (the first-half rule is CONFIRMED in data, the 60 ms edge is a guess); the numbers are for base speed,
divide the upper bound by the clip rate when readable. Because T is itself a estimate (hit times differ from live by up
to ~150 ms, the Miller 930 in files vs 781 felt, dodge-timing.md), the drill should use its own synthetic blow, whose T is
exact (the drill schedules both the warning and the "blow"), not a real monster's. Human reaction to a cue is ~200-300 ms,
so with the 500 ms lead "a tiempo" is reachable by hearing the warning, not by anticipating it, and "pronto" means
rolling before the cue; with the Miller's 300 ms the window is tight but real.

## 3. How the plugin sees the press

- **Pad (CONFIRMED, code).** `GamepadReader.TryRead` (`Services/Input/GamepadReader.cs:21`) reads `PadState` from the UI
  manager at `GameLayout.UiManager.PadStateOffset` (0x768, `GameLayout.cs:1593`): `Buttons` bitmask plus sticks/triggers
  as the game received them; B = `GameLayout.PadButtons.B` = bit 11 (`GameLayout.cs:718`). Per frame in
  `Poe2AccessibilityCore.Input.cs:65` (seats 1 and 2). `PadActivity.Observe` (`Services/Input/PadActivity.cs:16-25`) already
  detects a rising edge (`buttons & ~last`): the same test gives the B press time. In the game B is the pad's Dodge Roll
  (skill-bar.md:37, "B holds Dodge Roll/Sprint"). Steam Input remaps are irrelevant: this is what the game sees.
- **Keyboard (CONFIRMED absent).** No `GetAsyncKeyState`, `GetKeyState` or keyboard memory read exists anywhere in
  `Poe2Accessibility/` (grep 2026-11-30), so keyboard presses are not visible to the plugin; only the roll's animation
  reveals them. The default keyboard dodge key is Space (LIKELY; game convention, not read from the data here; the binding
  is in the player's config and the key-bind screen).
- Consequence: judge the press by the **roll's animation start** (works for pad and keyboard, includes the real latency
  the game imposes) and use the B edge only to measure the latency live. For a pad-only drill the B edge alone is enough
  but then the verdict window should move by the measured latency.

## 4. Live checks later (when the owner allows the game)

1. Log the followed player's `AnimationNames.Of(actor.Animation)` and Actor +0x120 per frame while B or Space is pressed
   once standing, once walking, once sprinting, backwards: expect `DodgeRoll`, `DodgeRollMoveCancel`, `DodgeRollSprint`,
   `DodgeRollBack...` and 0xED4C; confirm the name appears with every weapon set (wand, spear throwing, shield).
2. Measure press-to-name latency (B edge from `PadState` vs the first frame of the name) and the name's length at base speed
   (expect ~1000 ms, shorter when cancelled).
3. Read the clip position at the first frame (expect ~0) and the AnimationController rate; check the first-half i-frame
   claim against a real hit: a drill/monster test where the roll starts 400 and 600 ms before a blow (expect avoided /
   hit); see whether the other 223 clips share the 528 ms window (the .atl views suggest so).
4. Verify AoE/ground attacks are not avoided (the per-skill avoid flag could be tabulated from the data first).

## Live read, 2026-11-30 (Witch tutoBrujapfcw, start room of The Riverbank)

Evidence: `docs/research/evidence/tutorial-start-2026-11-30/entities-before-roll-233037.txt` and `entities-after-roll-233055.txt`.

- The roll is on **B** (the skill bar shows it under B, no gem needed). Four presses of B (`pad circle` of the virtual Xbox pad,
  1.5 s apart, no stick held) moved the player from grid (308,1372) to (346,1380): about **10 cells per roll** (to be checked: the
  last press happened during the capture, so 38 cells is for 4-5 rolls).
- **The mod said nothing** for any press (no "esquivado", expected: the feature does not exist yet), and no log line shows the
  player's animation or action. No existing command prints the followed player's `Actor` animation: `AnimationNames.Of(actor.Animation)`
  is used by ShieldWatch/PerfectTimingWatch, BossWatch.Dodge and EnemyCues' monster diagnose (monsters only), and `trace` records
  monsters only (`ActorTrace`). So the animation readout of the roll **needs a command** (a research line for the followed
  player: animation name, Actor +0x120 action hash, controller clip position per frame); alternatively `peek.py` on the player's
  Actor component (+0x8B0, +0x120).
- The roll's displacement per press is therefore also a usable offline-free signal: position change of the followed player of
  several cells within about 0.5 s with no stick held.

## Live read, stage A (2026-12-01, tutoBrujapfcw, start room; evidence `evidence/tutorial-stage-a-2026-11-30/`)

`rolltrace` (the followed player's animation and Actor +0x120): a standing roll with no stick held logs `Idle, 0x0000` ->
`DodgeRoll` or `DodgeRollBack`, **action 0xED4C (DodgeRoll)** -> `Idle, 0x0000` exactly 1.0 s later (0.98-1.00 s; the first two
confirm the data's 1000 ms). Both names appeared with the same press, alternating with the facing (about half each in 15
rolls); no `Move`, `Sprint` or weapon variant was seen (no stick held). At the end of a chained roll the animation stayed
`DodgeRoll` for a sample with action 0x0000. `Animation field: Intact at +0x8B0`.

Press-to-roll latency (virtual pad `press circle` sent at t, the trace's first `DodgeRoll*` sample at t + d): 62, 34, 49,
31, 46, 29 ms and 37, 65, 27, 40, 39, 58, 55 ms: **27-65 ms, median about 40**, which includes the pad pipe and the trace's
own sampling step; so `LatencyMs` = 60 sits at the top of the measured range (a press 60 ms before the blow may roll just
after it; the drill judges the B edge, so "a tiempo" below ~65 ms is optimistic). Each roll moves the character about 10
cells. The mod said nothing at any roll (no "esquivado" feature outside the drill).
