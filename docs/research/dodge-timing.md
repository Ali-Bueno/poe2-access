# Dodge timing and gating

Goal: the dodge warning sounds only for an attack that really comes at the player, that reaches the player, that a sighted
player sees, timed by the attack as it really plays. Study of 2026-11-08 (build 26476662, 0.5.5f hotfix) first; the
first study (2026-10-24, 0.5.5e) and the files' hit times follow it, corrected where the new one proves them wrong.

Confidence: **PROVEN** = the game's own code names it (a GEAL getter or a labelled dump) and it reads the same on the five
archived builds (25244054, 25740136, 26261440, 26473991, 26476662), or it was read live and checks itself; **LIKELY** =
code in one build, or live on players only; **UNSURE** = inferred, needs the live protocol below.

## The pipeline before the gate and where it missed

What follows is the warning as it was before the integration below; the misses are what the gate answers.

`BossWatch.Tick` (each frame) walks the awake monsters within `WatchWorld` (1400 world units, a circle) of the followed
player; for an alive, not hidden monster with an Actor it calls `WatchAttack` with the animation id (Actor +0x8B0) and the
body gap (centre distance minus both `Render.ModelBounds.X`). A new animation id is an attack start: the kind from the
skill tables (`DodgeTimings.Threat`, "Kinds from the data" below), else `DodgeThreats` on the animation's name, gives
Melee, Ranged or None; the key `monster path|animation id` gives a delay from `DodgeTimings` (the median of the last five learnt delays from
`config/dodge-timings.txt` and the shipped `catalog/dodge-timings.txt`, else `catalog/hit-times.txt`), plus a projectile's
flight (`TravelMs` = gap ÷ the files' speed). The warning (`CueSynth.Dodge`) plays at start + delay − `LeadMs` (500), at
once when untimed, only for rares and uniques (`Warns`), and a rare's melee only within a 150 gap (`MeleeDangerGapWorld`);
a repeat swing warns again one files' swing later. `LearnFromBlow` turns a ≥4% life drop into a delay for the one attack
under way in reach. `EnemyCues` (presence pulses, the reach ping through `ReachGate`, 40 units) is apart: it does test
`ScreenProjection.InView`, `IsInPlay` and line of sight; `BossWatch` does none of these.

| Miss | Evidence |
|---|---|
| No target: an attack at a minion, an ally, a totem or another player warns like one at the player | `WatchAttack` never reads what the action aims at; the Actor's action was not known (below) |
| Ranged attacks are always "in reach" | `inReach = Threat != Melee \|\| Unique \|\| gap <= 150` (BossWatch.cs) |
| Not "on screen": the 1400 circle reaches far past the 16:9 view, and walls are ignored | the measured camera (`CameraView`) shows about ±1060 units across, 715 up and 900 down from the player; 1400 is 500-700 units past the top and bottom edges |
| Speed 1 assumed: a hasted rare lands earlier than warned, a slowed one later | "hasted or slowed ones are not traced" (below); at +25% speed a 1300 ms hit lands at 1040 ms and the 500 ms lead shrinks to 240 ms |
| One time per action, though an action plays one of several clips | the files' time is "the earliest first among an action's animations"; the Miller's DualStrike: 930 in the files, 781 felt |
| Learnt delays are polluted | `config/dodge-timings.txt` 2026-11-07: FungusBehemoth animation 38 (SpellProjectileChaos) 297, 1406, 110, 578, 1281 ms; animation 35 (SpellProjectileFire, no projectile speed in the files, so its flight is in the delay) 3000, 1844, 2578, 2094, 2578; RaisedBranchMinion Melee 453, 140, 469, 219, 172; in the log's 300 "Dodge timing" lines FungusBehemoth's animation 35 alone went from 125 to 3000 ms over 18 blows |
| Repeat swings assumed one swing length apart | `Attack.Swing` from the files; the real position was not readable |
| 1314 attacks warned of are untimed | the files' events are bespoke (below) |

## Findings of 2026-11-08

### 1. Real playback: the AnimationController (PROVEN)

The clip a monster plays and how far it is live in the **AnimationController** component of its *animated object*, not
in the Actor (which is why the first study found no progress in Actor +0x780..+0xB80):

- `Animated` +0x350 is the animated object: an entity-like object of the `.ao` (details path `Metadata/…/X.ao`, its own
  components `AnimationController`, `Melee`, `ClientAnimationController`, `BaseAnimationEvents`, …). Code: the GEAL helper
  0x18CAFC0 ("Requires an Animated Object (or a Game Object with one)") reads `[GetComponent<Animated>()+0x350]`; live on
  the player, two other players and NPCs. (The host's `AnimatedEntityPtr` at 0x280 is stale, exe-layouts.md.)
- `GetComponent<AnimationController>` is 0x153CC0 (name string). Its fields, from the GEAL getters and the component's
  debug dump 0x1D54F20 (labels in quotes):

| Offset | Field | Code (26476662) |
|---|---|---|
| +0x178 | float global speed, "Global Animation Speed Multiplier: "; taken as 1 while +0x1D4 is set | GetGlobalAnimationSpeed 0x2073320 |
| +0x180 | animation data: the .amd and every clip's events | GetTimeToNextEvent helper 0x2056F20 |
| +0x190 | int current clip index, -1 for none | CurrentAnimationIndex 0x207B5B0 |
| +0x1A4 | float position, seconds into the clip, "Current Animation Position: " | GetCurrentAnimationPosition 0x2073720 |
| +0x1B0 | float clip speed, "Current Animation Speed: " | GetCurrentAnimationSpeed 0x2073530 |
| +0x1B8, +0x1BC | float clip start and end (length = end − start) | GetCurrentAnimationLength 0x2073950 |
| +0x1D4 | byte: global speed off | GetGlobalAnimationSpeed |

- The game times its own events this way (GetTimeToNextEvent, 0x2056F20): `(event time − position) ÷ (global × speed)`,
  a rate at or below 0.001 counting as 1. "Playing Animation Speed (incl global)" in the dump is that product. So the
  attack/cast speed of a hasted or slowed monster is in +0x1B0 (or the global), and the time left to the blow is exact.
  `AttackClock` implements it.
- Live (town, 2026-11-08): the player's clip 47 `idle_relaxed_crossbow_01` at speed 1.0, end 6.4 s, position 3.330 →
  3.627 → 3.924 s at 0.3 s intervals; NPC clips 1.6-6.7 s long ([evidence](evidence/dodge-live-2026-11-08.jsonl)).
  Monsters in an attack, a hasted monster's speed above 1 and a slowed one's below: **UNSURE until the live protocol**.

### 2. The clip's own events, from memory (PROVEN layout, LIKELY content)

- Animation data (+0x180): +0x00 the .amd file object (wide path at +0x08; +0x28 → clip table, a vector at +0x38 of
  0x138-byte clips beginning with a `std::string` name; +0x08 replaces that table when set; name lookup 0x1D46F70 also
  tries two override lists at +0x78 and +0x90); +0x10 a vector of one 0x18-byte vector per clip index, holding event
  pointers (event lookup 0x1D47110).
- An event: +0x08 kind (0 = a named StandardEventType), +0x0C time (s), +0x18 `std::string` name, +0x38 its id, +0x40 the
  next event of its kind (sorted by time). The id is the game's hash of the name (0x1D48E10: `h = h·0x1000193 ^ byte` from
  0 over the name up to '#', folded `(h >> 16) ^ h`, top bit set): `AttackClock.EventId`. Live: the player's clip 0
  `aim_crossbow` holds `DownContact` (id 0x858E) and `UpContact` (0xD10A) at 0.0 s, both equal to the hash. So every event
  read checks itself.
- The client parses the `.ao`'s AnimationController `events` itself (the parser 0x1D408B0 loads `events`, `melee_data` and
  `damage_patterns`), so an attack clip's `contact`, the hit-times extractor's first source, should be in the list:
  **LIKELY** (players' .ao carry no events; to confirm on a monster live). Then the warning reads the blow of the very clip
  playing, at its speed, with no table, and any clip with a `contact` is timed even where `hit-times.txt` is not.
- The five-build check reads the same fields in the helper and the lookup on all five builds: helper 0x190, 0x180, 0x1A4,
  0x178, 0x1D4, 0x1B0; lookup +0x10, +0x18, +0x08, +0x38, +0x40.

### 3. The current action: type, skill, target (PROVEN)

`GetComponent<Actor>` 0x153470 → Actor **+0x238** is the current action (null when idle), **+0x2A0** bit 0x2 "an action
under way" (IsCurrentAction). In the action:

| Offset | Field | Code (26476662) | Live (2026-11-08, another player in town) |
|---|---|---|---|
| +0x120 | ushort action type: the hash of an ActionTypes.dat Id, without the top bit; ActionTypes +0x08 keeps the same value | IsCurrentAction 0x2079580, its factory 0x204B8A0 hashes `action_name` | 0xC266 `Interaction`, 0xED4C `DodgeRoll` |
| +0x148 | target entity pointer (GEAL value type 1, a game object), null for none | GetTarget 0x2074BB0 | the NPC `MarakethMystic` (id 18), the Stash (158) |
| +0x150 | target place, two ints in grid cells (the type GetLocation returns from Positioned +0x444) | GetTargetLocation 0x2074DE0 | (389, 240) beside the player at (389, 261) |
| +0xF8 | the skill instance (its stat sets at +0x128, defaults at +0x170) | the stat accessor 0x1980850 | one pointer per skill used |
| +0x19C | byte: the skill's stat set index for the action's stats | GetCurrentActionStat 0x207A320 | 0 |
| +0xF0 → +0x08 | the initiator entity | GetSwingRange's helper 0x20608E0 | — |
| vtable +0x98 | "is a MeleeAttackAction" | GetSwingRange 0x2086130 | — |

- A player's dodge roll kept (345, 246) as its place while the player moved from 335 to 303: for movement skills the place
  is not a destination. For a monster's attack, the target and place at the player when it attacks the player, at a
  minion when it attacks a minion: **UNSURE until the live protocol**.
- So the mod can tell an attack on the player (target = the player) from one on a minion, an ally, a totem or another
  player, and a ground-targeted spell by its place; a projectile flies from the monster through the place.
- Positioned (Entity +0x98): +0x444 grid place (GetLocation), +0x44C orientation (radians; GetOrientation), +0x1F8 object
  size (GetObjectSize), all three on five builds; +0x1FA targeting size (GetObjectTargetingSize, one build).

### 4. Reach and area (PROVEN data, UNSURE geometry)

- Melee: an `.ao`'s `Melee` section lists per clip `damage_patterns` (shape Circle 1719, Rectangle 1252, Cone 1001 of 3972
  patterns in 2636 clips of 912 monster `.ao`; sweep of 3684 files, 2026-11-08): length, width, angle, offset, key frames
  (the fraction of the clip the pattern sweeps, median start 0.42). The farthest a pattern reaches from the monster's
  centre is median 170 world units (p10 100, p90 333, max 1910), against today's fixed 150 gap. The client keeps them:
  the AO's `Melee` component +0x180 points at the playing clip's patterns, 200-byte records (GetSwingRange 0x20608E0), laid
  out by the parser 0x1D47990: +0x00 shape (in memory 0 cone, 1 rectangle, 2 circle, 3 hourglass, 4 crescent: the parser's
  name table, corrected 2026-11-29; the counts above are the files' names), +0xB0 sweep (0 forward, 1 left, 2 right), +0x08 key frames, +0x20
  width, +0x24 length, +0x28 angle, +0x2C x scale, +0xB4 local offset, +0xBC offset, +0xC4 rotation (one build).
- Blows with a place: 9157 of the 10589 `contact` events carry a position in the monster's frame (median 104 units from
  it, p90 314; the Miller's slam lands 247 in front). That point plus the skill's radius is where an area lands.
- Area radius: GetPrimaryRadius 0x2085BC0 asks the action's stats for stat 17381 `active_skill_area_of_effect_radius`
  (base 17380, `active_skill_base_area_of_effect_radius`; secondary and tertiary follow). Those stats are computed through
  virtual calls, so the mod should take the base radius from the skill's stat set in the files and allow slack.
- Facing: Positioned +0x44C is the orientation, but the model frame's axes (the patterns' offset and the contact's
  position, forward seemingly −Y) are not measured against it, so `AttackReach` ignores facing: a pattern counts all
  around the monster (UNSURE, safe side: more warnings, not fewer).

### 4b. Facing and frames (PROVEN statically, 2026-11-29; build 26476662, signatures also hit once in 26744644)

Traced in the Ghidra project `D:\code\decompilers\projects\poe2-research\ghidra\poe2.gpr` (read-only); not yet checked live.

- **Facing:** Positioned +0x44C, radians (Render +0x188 holds the same, live 2026-11-24). 0x16D130 builds the facing vector
  `(sin r, −cos r)`: the model's forward is local (0, −1), r = 0 faces world −y, r = +π/2 faces +x. Every turn in this
  code is `R(a) = [[cos a, −sin a], [sin a, cos a]]` (helper 0x21A6580), the convention `EffectZone` already uses.
- **Mirror:** Positioned +0x1E4 bit 0x10 marks a mirrored model: local x negated, a pattern's rotation ρ becomes 2π − ρ.
  Not read by the mod (a mirrored monster's contact comes out on the other side; most contacts lie straight ahead).
- **Contact place** (GetLastEventLocation 0x2055E20 → 0x1DF34B0 → 0x1DF3290): the event's Vector3 at event +0x48 (the clip
  event record `AnimationEventOffsets`, after `Next`), x negated if mirrored; world = centre (cell +0x444) + k·R(r)·(sx·lx,
  sy·ly), sx, sy, k = Positioned +0x46C, +0x470, +0x474 × [+0x158]+0x74, which the animation-event path leaves at 1. A Mud
  Golem slam's contact is (0, −204.9): straight ahead. Not used by the mod: a trial on the branch `quiet-enemy-cues`
  placed warnings there, and the owner kept the warnings as they were (2026-11-29).
- **Swing area** (PushSwingRectangle 0x1A1C790, PushSwingCircle 0x1A1D140): the action's SwingInfo at action +0x420,
  +0x430 the origin cell (from Positioned +0x444), +0x438 an int vector D = target place (+0x150) − origin scaled to the
  reach (the facing vector × reach when Positioned +0x1E5 bit 2 is set). φ = π − atan2(D.x, D.y) (equal to r when D is the
  facing), θ = φ + ρ' (ρ' = pattern +0xC4, mirrored 2π − it), scale s = action +0x588 (1 by default). Anchor = origin +
  R(φ)·(m·s·B4) + R(θ)·(m·s·BC). A forward rectangle runs from anchor + R(θ)·(0, −L·f1) to anchor + R(θ)·(0, −L·f2), ±w/2
  across (w = +0x20, L = the virtual +0x800 result in cells × 250/23, f1/f2 the key-frame progress); left/right sweeps run
  along the perpendicular. A circle is a sector of +0x28 around θ (radius from +0x20, LIKELY). No world hitbox persists:
  the shape is built on the stack for the area query 0x1DEEFF0, so a reader would compute it from SwingInfo and the pattern.
- **Geometry attacks** (0x199E470): row pointer action +0x548 (the raw dat row), centre mode byte +0x2C (2/12 self, 3 contact
  point, 4 a place at action +0x474, 5 target entity, 6 in front, 10 bone, 11 the action's place +0x150), centre + scatter
  (row +0x6B) + R(r)·(row +0xF8, +0xFC) cells; direction Toward (+0x39) − From (+0x3D), else the facing, turned by row
  +0xF4 degrees. Its ServerEffect's own Positioned (+0x444, +0x44C) is already world (LIKELY).
- Grid and world: world = (cell + 0.5)·250/23 (0x21A30B0), grid = world·0.092; Positioned +0x490 the float world place.
- Re-finding: the lambda type names `PushSwingRectangle@MeleeAttackAction@Actions` / `PushSwingCircle`, the strings
  "GetLastEventLocation must be called in response to an animation event." and
  `GeometryAttackBase::CalculateCentrePosition`. Signatures (^ the field): facing +0x44C `F3 0F 10 81 ^ ?? ?? ?? ?? 48 8B DA
  E8`; event transform +0x44C `0F 29 74 24 ?? 49 8B F1 F3 0F 10 B1 ^ ?? ?? ?? ?? 4D 8B F0`; swing D +0x438 `48 8B 85 ?? ??
  ?? ?? 48 89 87 ^ ?? ?? ?? ?? EB ?? F3 0F 5E F7 0F 28 D6`; pattern rotation +0xC4 `F3 44 0F 10 15 ?? ?? ?? ?? F3 0F 10 8B
  ^ ?? ?? ?? ?? F3 44 0F 5C D0`; geometry rotation +0xF4 `49 8B 86 ?? ?? ?? ?? 49 C1 EC ?? 8B 88 ^ ?? ?? ?? ?? 85 C9 0F
  84`; scale +0x588 `F3 0F 59 82 ?? ?? ?? ?? F3 0F 11 87 ^ ?? ?? ?? ?? C6 87`.
- Live checks to run: π − atan2(D) from action +0x438 matches +0x44C on a monster swinging at the player; a Mud Golem
  slam's contact read at event +0x48 is (0, −205) and lands where the hit lands; a rhoa's forward rectangle lies in front of it; a
  geometry attack's ServerEffect sits at the computed centre; a mirrored monster flips sides.

### 5. On screen

- `ScreenProjection.Draw` (the camera's own matrix, `CameraView.Draw`) gives any world point's place in screen heights;
  `CameraView.InView` is the 16:9 screen around the player (camera-view.md). Reused, nothing new measured.
- Rule (`AttackSight`): an attacker is seen when any of its body (centre ± its radius drawn) is on the 16:9 screen. From
  off screen, what a sighted player sees first is its projectile entering the screen (a fraction of the flight from
  `AttackSight.EntryFraction`), or the ground telegraph of an area on the player (the telegraph study,
  [attack-telegraphs.md](attack-telegraphs.md)); with neither, nothing shows until the hit, so no warning.

### 6. The game's own warning moment

- No animation event names a warning: the 34,867 events of all monster `.ao` (2026-11-08 sweep) hold `contact` 10589,
  `footstep` 4451, `move` 3903, `start_target_update` 1284, `start_face`/`end_face`, `poise`, `lock_cancelling`,
  `interrupt_skill`, bespoke names (`fireball`, `proj`, `zap`, `slam`, `tele` = teleport), and no `warn`, `telegraph`,
  `indicator` or `windup`. The visible tells (red glow, ground marks) come from the `.ao`'s client effects, the telegraph
  study's subject.
- The tutorial's own dodge moment: only `swollenmiller.ao` (the Bloated Miller, the dodge tutorial) has `tutorial_pause`.
  Its `slam_01` tracks the target (`StartTargetUpdateEventType` 0.0-1.500 s), pauses at 1.504 s and lands its `contact` at
  1.803 s (live 1781-1828 ms): the game pauses the fight **300 ms before the blow, as the monster stops turning to follow
  the player**. `charge_start_01` pauses at 0.96 s, `charge_01` every 0.1 s of the charge.
- Target tracking ends before the blow: of 519 clips with both a `contact` and a target update, the contact comes a median
  105 ms after the tracking ends (p25 −508 for long multi-hit clips, p75 282, p90 497). A roll before the tracking ends is
  followed; a roll after it escapes. 500 ms before the contact (today's lead) falls before most tracking ends; the tutorial
  chose 300. Lead tuning is for the live test.

## Design: gating and timing

Pure, in their own files, tested (`DodgeGateTests`, 32 tests):

- `AttackClock`: `Rate`, `IsPlausible`, `MsToNext(reading, events, "contact")`, `MsToNominal(reading, files' hit ms)` (a
  table time from the clip's real position and rate), `NewSwing`, `EventId`, `ActionId`.
- `AttackAim.Of(aim, playerId, player, playerRadius, attacker, areaRadius, projectile)`: Player when the target is the
  player; PlayerArea when the place (or another body's place) is within the area radius + the body + 40 of slack, or, for a
  projectile, the player stands on its path; Elsewhere otherwise; Unknown when nothing was read.
- `AttackReach`: `Farthest(patterns)` from the clip's damage patterns, `MeleeReaches`, `AreaCatches`.
- `AttackArea` / `AttackAreas`: a skill's danger area from its `telegraph-skills.txt` line (`geometry`: circle, cone,
  rectangle, donut, triangle; `trigger`: a circle) and `Catches`, oriented from the monster to the action's target place.
- `AttackData`: the three catalogs (`attack-reach.txt`, `telegraph-skills.txt`, `action-types.txt`) by `ao path|clip`,
  skill id and action id.
- `AttackSight`: `BodySeen`, `EntryFraction`, `SeenAt`.
- `DodgeGate.Decide(facts, leadMs)`: the decision order under "Integration" below; every verdict carries its reason.
- `AttackFieldCheck`: the live checks below, with an Unjudged → Intact/Lost verdict after 20 comparable readings.
- GameOffsets: `AnimationControllerOffsets`, `AnimationDataOffsets`, `AnimationEventOffsets`, `AmdFileOffsets`,
  `AmdClipTableOffsets` (AnimationController.cs), `ActorActionOffsets` (ActorAction.cs), `ActorOffset.CurrentActionPtr`
  0x238 and `ActionFlags` 0x2A0, `AnimatedOffsets.AnimatedObjectPtr` 0x350, read by `AttackReader`.

## Protections and what a patch does

Every new field has a live rule; four also have the game's code:

| Field | Live rule (`AttackFieldCheck`) | From the exe |
|---|---|---|
| Animated +0x350 | the object's details path ends in `.ao` and its name map holds `AnimationController` | — (2,564 code sites; a signature can be made) |
| AnimationController position, speed, global, clip | the position advances at the rate between readings at least 200 ms apart (`ClockBaseline`, `ClockAdvances`, 25% slack) on 20 pairs (frame to frame it was judged lost live in Clearfell on 2026-11-08: the game steps a monster's clip coarser than the host's frames and the ms clock ticks every 15.6 ms; 200 ms apart it was intact with the same imps and hags); `IsPlausible` | `semantic`: index ×2 (geal CurrentAnimationIndex, GetCurrentAnimationLength), speed ×2 (geal, label), global ×2 (geal, label), global off (geal), position (label "Current Animation Position: ") |
| clip events (+0x180 → +0x10; +0x0C, +0x18, +0x38, +0x40) | each event's id equals the hash of its name (`EventLayoutHolds`; a chain's end marker, no name and id 0, says nothing), on 6 events (`EventSamples`: a chance match is 1 in 32768) | — (five-build helper check above) |
| Actor +0x238 | readable pointer while acting; its type known (below) | `semantic`: geal GetTarget, GetTargetLocation, GetCurrentActionStat (all 0x238) |
| Actor +0x2A0 | bit 0x2 set while +0x238 is set | `semantic`: geal IsCurrentAction |
| action +0x120 | one of ActionTypes.dat's +0x08 values (`ActionTypeKnown`) | five-build GEAL check |
| action +0x148 | null, or an entity whose id (+0x88) is in the awake map at that same address | five-build GEAL check |
| action +0x150 | a place within a few screens of its monster (`TargetPointPlausible`) | five-build GEAL check |

The twelve `semantic` rules read the right value on all five builds with the host's own reader
([evidence](evidence/dodge-semantic-rules.txt)). They ship in `catalog/semantic-fields.txt` with struct targets
(`AnimationControllerOffsets:CurrentClip` and so on, `ActorOffset:CurrentActionPtr`, `ActorOffset:ActionFlags`), so
`PlaceFromCode` moves a field a patch shifted before the first frame reads it; `AttackReader` reads every field through
`HostStructs.Follow`. A field judged Lost is not read again that session and its part falls back: no clock → the files'
time from the animation id's change at speed 1; no events → `MsToNominal`; no action → aim Unknown and the old reach rule;
no animated object → the old behaviour whole. Each part goes to the compatibility report like the other parts
(`dodge: animated object`, `dodge: attack clock`, `dodge: clip events`, `dodge: action types`, `dodge: action targets`,
`dodge: action places`), so a patch that moved one is said, not heard as silence or false alarms.

## Integration (2026-11-08, offline)

The design above is wired into the live dodge warning and was run in the game on 2026-11-08 ([live results](#live-results-2026-11-08-055f)), which fixed three misses (steps 3 and 4 below say how it works now).

**Files.** `Services/Combat/AttackReader.cs` (memory: one `AttackSnapshot` per monster and frame, the six live checks),
`Services/Combat/BossWatch.Dodge.cs` (the gate: per frame facts, decision, cues, logs; the telegraph hook), `Services/Combat/BossWatch.cs`
(the tick calls it; learning cleaned), `Services/Combat/DodgeGate.cs`, `AttackAim.cs`, `AttackArea.cs`, `AttackData.cs`,
`DodgeTimings.cs`; the setting `DodgeWarningsAllMonsters` (`AccessibilitySettings.cs`, `SettingsMenu.cs`,
`Announcements.Gameplay.cs`); `Poe2AccessibilityCore.Gameplay.cs` (hands the gate the setting and the catalog folder and
sends each check's verdict to the compatibility report); the twelve rules in `catalog/semantic-fields.txt`.

**Per frame**, for each monster `BossWatch.Tick` already watches (awake, alive, within 1400 world units, with an Actor):

1. Kind: the files' threat (`DodgeTimings.Threat`), else the animation's name; None is calm.
2. Reading (`AttackReader.Read`), only for an attack that can warn, while the parry cue is on, or while a live check is
   still unjudged (about a dozen reads per monster):
   - the action at Actor +0x238: its type (+0x120, checked against `action-types.txt`), target entity (+0x148, its id
     checked in the awake map), target place (+0x150 × world per grid cell, checked within 3000 units), skill (+0xF8, the
     GrantedEffects id);
   - Animated +0x350: the `.ao` path and its AnimationController, the clock (clip, position, speed, global, global off),
     the clip's name and events cached per (animation data, clip).

   Each part is handed out only once its check says Intact; a part judged Lost is not read again that session.
3. Swing: a new swing (the clip restarted or changed) re-arms the warning, and so does a further `contact` in the same clip.
4. Blow time: the next `contact` ÷ the real rate (Live; a contact in the clip's first 50 ms marks a cast, not a blow:
   `AttackClock.IsBlow`); else the files' (or learnt) hit time at the swing's clip and rate (`MsToNominal`, Nominal), for
   the clip the attack started with, the same clip started over, or another clip while the action is still under way (an
   alternate swing, `AttackClock.LeftStartClip`); else the start plus the files' or learnt delay on the wall clock (Nominal).
   A projectile adds its flight (gap ÷ the files' speed).
5. Facts: the aim (`AttackAim.Of`); the reach: for melee, the clip's reach from `attack-reach.txt` (the larger of its
   damage patterns and its impact place) against the centre distance with the body and 40 units of slack; a skill area
   from `telegraph-skills.txt` that catches the player (telegraph path B) sets it true, never false, until the area units
   are measured; the old rule as the fallback (`Threat != Melee || Unique || gap <= 150`); the sight (the body drawn on a
   16:9 screen, else when the projectile comes into view); the telegraph hook.
6. `DodgeGate.Decide`, in this order:
   1. calm → silent, **calm**;
   2. the reach is the telegraph's `CatchesPlayer` if it has one, else the facts' reach; aimed elsewhere with a reach not
      known true → silent, **aimed elsewhere** (a sweep that reaches the player warns whatever it aims at);
   3. unknown reach: a ranged attack with a known aim reaches; a melee blow or an unknown aim takes the fallback; no reach
      → silent, **out of reach**;
   4. neither the body nor a telegraph on screen, and no projectile coming into view → silent, **off screen**;
   5. timed (live or nominal, else the telegraph's hit time): the blow already landed → silent, **blow passed**; seen only
      at or after the blow → silent, **seen too late**; else warn at `max(blow − 500 ms lead, when it comes into view)`,
      **timed live**, **timed nominal** or **timed by its telegraph**;
   6. untimed: at the wind-up, or when the projectile comes into view, **wind-up**.
7. Cues: the unblockable cue at the wind-up of a threatening attack; the warning when the verdict is Warn (a repeat swing
   with no live clock is still warned a files' swing later); the parry cue follows the live blow when the clip is timed
   live.
8. Learning (`LearnFromBlow`): only from a threatening attack that is not timed live, and only a delay within
   max(300 ms, 25%) of the files' hit time (a ranged attack whose projectile speed is unknown has no upper bound). The
   learnt delay is the median of the believable samples only, so the polluted samples already in
   `config/dodge-timings.txt` (FungusBehemoth 110-3000 ms, above) are ignored on load, not deleted.

**Normal monsters.** A setting, `DodgeWarningsAllMonsters` ("Dodge warnings for every monster"), off by default: rares and
uniques only, as before. A pack of normal monsters can warn several times a second, and the files' reach and the aim do not
yet tell a normal monster's hit that matters from one that does not. The live protocol's recall and false-warning figures
for normal monsters decide whether it should be on by default.

**Telegraph hooks.** Path B (the skill's GeometryAttack or GeometryTrigger area, oriented from the monster to the target
place) is wired, as above. Path A (a ServerEffect or spawned entity whose `.ao` the telegraph catalogs know) is a hook:
`BossWatch.Telegraph` (`Func<uint, AttackTelegraph?>`, by monster id) returns `AttackTelegraph(Seen, CatchesPlayer,
HitInMs)`. `Seen` makes a telegraph on screen count as seeing the attack, `CatchesPlayer` replaces the reach (and can
silence it), and `HitInMs` times an attack with no other timing. It returns null until a source is written.

**What is logged** (`logs/accessibility.log` beside the plugin; `Info` always, `Debug` with `VerboseLogging`):

| Line | When |
|---|---|
| `Dodge gate: N clips with a reach, M skill areas, K action types` | once, when the catalogs load |
| `Dodge gate: <monster path>\|<animation id> <animation> -> <reason> (aim …, reach …, seen …, timing …, clip …, action …, skill …)` | once per (monster, animation, reason) |
| `Dodge warning: monster <id> <key> animation <name> (<threat>, <reason>, gap …, aim …, reach …, blow in … ms[, … ms of flight], clip …)` | each warning (Debug) |
| `Dodge timing: <key> hit after <ms> ms (learnt <ms> ms)` / `… not believed (the files say <ms> ms)`, then `, clip time at rate <r> (<ms> ms real)` or `, real time (no clock read)` | each blow it learns from, or rejects; a blow whose clip was read is learnt as its place in the clip (`AttackClock.NominalMsAt`), which is how learnt times are replayed |
| `Layout: dodge: <part> where measured` / `Layout: dodge: <part> NOT FOUND (game update?)…` | each check's verdict, once |
| `Semantic fields: 64 of 64 read in … ms; moved: …` | at attach (the twelve dodge rules among them) |
| `Dodge kind from the animation's name`, `Unblockable attack`, `Parry cue` | as before |

## Live protocol

Read-only throughout: nothing writes game memory. `tools/computer_use/fight_trace.py` records per frame each monster's
animation id, action (type, target id, place), clip (index, name, position, speed, global) and place, each clip's events
once, and the player's life and place, with `t` and `wall` (UTC ms) stamps.

1. Setup:
   - Deploy the plugin to the dev host as usual (`dotnet build Poe2Accessibility/Poe2Accessibility.csproj -c Release`;
     `DeployToHost` copies the DLL and the catalogs, `attack-reach.txt`, `action-types.txt`, `telegraph-skills.txt`,
     `telegraph-effects.txt` and `semantic-fields.txt` among them).
   - In `config/settings.txt` set `VerboseLogging` to true (the `Dodge warning` lines). For the normal-monster run, also
     set `DodgeWarningsAllMonsters` to true (or switch it in the settings menu).
   - The game windowed 16:9, in front.
   - Start both recordings together:
     `py -B tools/computer_use/fight_trace.py --seconds 120 --out fight.jsonl --shots shots --shot-ms 100` and
     `ffmpeg -f gdigrab -framerate 60 -i title="Path of Exile 2" -c:v libx264 -preset ultrafast fight.mp4`. The trace's
     first line holds `start_wall` and ffmpeg logs its start, which lines them up.
2. At attach, check the log: `Semantic fields: 64 of 64 read`, `Dodge gate: … clips with a reach` with non-zero counts,
   then within the first fight six `Layout: dodge: … where measured` lines. Any `NOT FOUND` names the part to study first.
3. Fights (each at least 20 attacks of a kind): the Bloated Miller (Riverbank; on a new character its tutorial pause is a
   ground truth for the 300 ms), a pack with a hasted rare (mod "Hasted"), the player slowed (a chill or slow), monsters
   fighting the player's minions or companion, archers firing from beyond the screen's edge, a boss with ground slams, and
   one normal pack with `DodgeWarningsAllMonsters` on.
4. Per attack, from the trace: its start (new action or clip position near 0), its target id and place, its contact (clip
   start + contact ÷ rate), the hit (life drop), whether the attacker was on screen (`ScreenProjection.Draw` of its place);
   from the video, the first frame where the wind-up is visible (marked by hand on a sample of 50).
5. Field checks to read off: positions advance at speed × global; speed > 1 on the hasted rare and < 1 when slowed;
   attack clips list a `contact` matching `hit-times.txt` where one clip plays; the target id is the player's for attacks on
   the player and a minion's otherwise; ground spells' places near the player; the life drop 50-150 ms after the contact
   (network); a skill area's size against the distance its hits land at (the unit of `telegraph-skills.txt`).
6. Audit the gate from the log:
   `grep -E "Dodge gate:|Dodge warning:|Dodge timing:|Layout: dodge" logs/accessibility.log`. Each `Dodge gate` line names
   one (monster, animation, reason) once; set them against the trace: every **aimed elsewhere** should have a target id
   that is not the player's, every **off screen** an attacker outside the view, every **out of reach** a hit that did not
   land. `not believed` lines show blows the learning refused.
7. Metrics: recall = warned attacks at the player on screen ÷ such attacks (goal ≥ 95%); false warnings = warnings for
   attacks aimed elsewhere, out of reach, off screen or calm ÷ all warnings (≤ 5%); timing error = warning − (contact −
   lead) (p90 ≤ 50 ms), warning vs the visible wind-up and vs the life drop, split by the reason's timing (timed live,
   timed nominal, timed by its telegraph, wind-up). The same figures for normal monsters decide the setting's default.
8. Then tune `LeadMs` (the tutorial says 300 ms before the blow; today 500), the 40-unit slack, and whether path B may
   also silence an attack (once the area units are measured).

Steps 4, 6 and 7 are automated: `py -B tools/computer_use/dodge_audit.py fight.jsonl [--start HH:MM:SS] [--end HH:MM:SS]
[--rarity 2,3] [--detail]` reads the trace and the plugin log and prints recall, false warnings and the timing error per
timing source. The video is not needed for the wind-up: the clip position the trace reads is the animation drawn, so the
wind-up starts at the clip's start (`gdigrab` records the DX12 window black; `ddagrab` works if a video is wanted).

## Live results (2026-11-08, 0.5.5f)

Character yarkey (level 22 Mercenary) standing still among Act 1 packs (area level 2-3) in Clearfell and the Mud Burrow,
`DodgeWarningsAllMonsters` on, `VerboseLogging` on, `fight_trace.py` beside the host, audited with `dodge_audit.py`
(attacks = swings aimed at the player, attacker within 700 units, of a kind the gate judged threatening).

**Attach.** `Semantic fields: 64 of 64 read in 465 ms; moved: none`, `Code fields: 51 of 51`, `Dodge gate: 7309 clips with
a reach, 1997 skill areas, 964 action types`, then within the first fight the six `Layout: dodge: … where measured` (the clip
events only after the first fix below).

**Three misses found and fixed** (commit "Fix the dodge warning's misses found live"):

| Miss | Seen | Fix |
|---|---|---|
| The clip events never judged | every chain of named events ends with an end marker (no name, id 0, at the clip's end; the hag's attack_01: `contact` 0.697, marker 1.5), counted as broken: about half kept, so the check stayed unjudged and no attack was ever timed live | the marker says nothing; six events settle the check (`EventSamples`) |
| Back-to-back swings unwarned | the hag's attack_01 restarts under the same animation id (1.5 s apart); skeletons and golems alternate attack_01/attack_02; any restart or other clip set `ClipMoved` for good, the files' time stopped and every later swing was "blow passed" | the files' time holds for the start clip, its restarts, and another clip while the action is under way (`LeftStartClip`) |
| The hag's DelayedBlast silenced once timed live | spellcast_01 holds its `contact` at 0.0 (the cast); the blast lands 1453 ms later (life drops 1465, 1486 ms after the start, about 30 ms of network) | a contact in the clip's first 50 ms marks a cast (`IsBlow`); the delay ships in `catalog/dodge-timings.txt` |

**Recall, false warnings** (normal monsters: hags, imps, urchins, flesh larvae, mud golems, skeletons):

| Window | Attacks at the player | Recall | False |
|---|---|---|---|
| Clearfell, before the fixes (hag) | 50 | 52 % | 0 of 27 |
| Mud Burrow, restart fix only | 376 | 85 % | 2 of 323 |
| Mud Burrow, all fixes (19 min) | 1558 | **98.4 %** | **0.9 %** (16 of 1763) |

The remaining misses are larvae (`HuhuGrubLarvaeEmergeSummoned1_`) and false ones mostly larvae with no target read: spawned
larvae took a dead one's address and the trace kept its old components (fixed in `fight_trace.py` afterwards), so both
figures are bounds. Six skeleton and golem warnings matched swings the audit placed 1200-1800 units away: the trace writes
the player's place only when life changes, so after a walk that distance is stale (likely, not verified).

**Timing** (error = warning − (contact − 500 ms); contact = the swing's start + the clip's `contact` ÷ its rate):

| Source | n | median | p90 of \|error\| | vs the earliest possible, max(contact − 500, wind-up start): p90 | blows ≥ 500 ms after the wind-up: n, p90 |
|---|---|---|---|---|---|
| timed live | 1228 | +45 ms | 66 ms | 33 ms | 74, **35 ms** |
| timed nominal | 138 | +46 ms | 72 ms | 41 ms | 15, **48 ms** |

Most blows of these monsters land under 500 ms after the wind-up (larvae 430-466 ms, skeletons), where the warning comes with
the wind-up's first frame: a median 14-17 ms after the clip starts (one host frame). Where the full lead fits, the warning is
a median 22 ms (live) / 34 ms (nominal) late, within the 50 ms goal at p90. The blow's estimate itself is close: "blow in"
against the real contact, median −4 ms live, −11 ms nominal. The life drop follows the contact by a median 31-41 ms
(network and server). The clip start is taken as the visible wind-up, since the trace's clip position is the animation the
game draws (inferred, not checked frame by frame: the video was black, see the protocol).

**Not covered by this run.** The trace's rarity column read 0 for every monster (a wrong offset in `fight_trace.py`, fixed
the same day: Beira read normal), so whether rares were among these packs is unknown; the bosses came in the afternoon (below).
No hasted rare, no minion of the player's (the Mercenary has none), no archer firing from off screen. Mud golems' ground slams
were among the attacks.

**Knobs.** `LeadMs` stays 500: no run measured a reaction need (the tutorial's 300 ms needs a new character); the 40-unit
slack stays (no blow landed from beyond the clip's reach plus 40 in this data); path B still never silences (area units
not measured: no skill area hit the player at a known distance).

**`DodgeWarningsAllMonsters` stays off.** The precision would allow it (98 % recall, under 1 % false), but a pack warns
densely: in seconds with any warning, 2.3 a second on average, 5-7 a second in 49 seconds of a larva swarm (620 of 804
warnings were larvae), for blows of a few life points each. Rares and uniques keep the dodge cue meaningful.

### Rares and bosses (2026-11-08)

The same protocol in the afternoon, audited with `--rarity 2,3` (the ritual with `--rarity 3`), every fight on yarkey (level 22
Mercenary). Two audit fixes first: a swing is "at the player" by the player's id of its own time (the trace's last id, the town's,
had read the whole Manor run as aimed elsewhere: 92.7 % false), and warnings given at the wind-up ("blow in ?") are counted.

| Fight | Attacks at the player | Recall | False | Timed live: n, median, p90 of the error |
|---|---|---|---|---|
| Beira, Clearfell, standing still under her (script) | 22 | 100 % | 0 of 46 | 46, +44 ms, 87 ms |
| The Devourer, the Mud Burrow, two fights standing still (script) | 93 | 97.8 % | 0 of 94 | 88, +13 ms, 39 ms |
| Ogham Manor rares (`BloodCourtesan1`, `TendrilSentinel1__`), walking (script) | 37 | 97.3 % | 0 of 41 | 33, +22 ms, 41 ms |
| The user's ritual, four uniques, by hand (Devourer, Thorn Horror, Rotten Druid, Beira) | 84 | 98.8 % | 0 of 121 | 46, +24 ms, 50 ms |

- Beira's 87 ms: her five-spear `ice_spear_combo_01` warned its third and fifth spears as the second and fourth landed (each
  contact too close behind the last warning for a sound of its own); fixed after (the covered contact passes the turn to the next,
  test `AContactCoveredByTheLastWarningPassesTheTurnToTheNext`). The ritual's Beira, after the fix: 13 of 13 warned, 0 of 38 false,
  but only 3 blows timed against a contact (p90 73 ms): too few to say the fix holds; her spear combo was not among them.
- The Devourer's two misses: `bite_vomit_01` hit at 354 and 375 units, read "out of reach" because the table's sizes were taken as
  world units; they are grid cells (`AttackAreas.InWorld`, test `TheTablesAreaSizesAreGridCells`). The ritual's one miss: the
  Devourer died 265 ms into the swing. The Manor's one: the player walked out of reach and no blow landed (the gate was right).
- Life drop after the contact: a median 24-190 ms (network and server; the Devourer's slams the longest).
- The goals (recall ≥ 95 %, false ≤ 5 %, p90 ≤ 50 ms) are met on every fight but Beira's timing before its fix.
- Still not covered: a hasted rare, the player slowed, the player's minions (a Witch, `acceso_prueba`, was created for the Bloated
  Miller but not taken there: see boss mechanics §7), archers off screen. `LeadMs` stays 500.

### Evening checks (2026-11-08, yarkey, `DodgeWarningsAllMonsters` on)

Traces `fight_trace.py` + `dodge_audit.py` in a new Clearfell instance, Ogham Farmlands and the Cemetery of the Eternals.

- **Beira's five-spear combo** (`ice_spear_combo_01`, standing back, not attacking for a minute): 63 warnings, every one timed
  from the clip's own contacts; recall 26 of 26 casts (`--rarity 3 --screen 900`: she casts from 823 units), 0 false, error p90
  39 ms (it was 87 ms before the covered-contact fix). Each spear has its own warning about 480 ms ahead.
- **The leap rule** (urchins' Puncture, `melee_launch_01`, skill `UrchinLeapGeometryAttack`): the third leap logged "Dodge:
  MeleeUrchin1|106 carries its user to its target". The two leaps before were warned 32-95 ms before landing (out of reach until
  close); every leap after was warned 128-161 ms before its blow, which is the whole wind-up (the clip's first contact is at
  0.145 s, rate 0.9). The audit's one miss and one false at 14:37:13.9 are the same swing read with a target, then without.
- **A crossbow monster's attack clip.** The game's tables put crossbow monsters in Ogham Farmlands, Ogham Village and the
  Manor Ramparts (Decrepit Mercenary, `InfectedMercenaryCrossbow`, pack and WorldAreas +0x60 links), Act 2's Vastiri
  Outskirts, Traitor's Passage, the Lost City, Buried Shrines and Titan Grotto; none in the Riverbank or Clearfell. In the
  Farmlands the skill `Snipe` (`snipe_01`, contact 1.83 s) was warned 479-487 ms ahead, but the **basic attack** (`attack_01`,
  action Melee, skill `MeleeAtAnimationSpeed`) is the crossbow's bolt: it hit from 400-585 units while the melee reach gate called
  it out of reach, 14 of 24 shots unwarned. The `hit-times` extractor typed every monster's basic attack as melee; it now reads
  MonsterVarieties +0x154 (the main hand's ItemClasses row, the schema's `MainHand_ItemClass`; every campaign archer and crossbow
  monster holds "Bow") and types the basic attack of a Bow or Crossbow holder as ranged: 52 lines changed, all archers
  (the Cemetery's `GraveSkeletonBow` among them). Step "hit times" v4. Live after the fix: "GraveSkeletonBow|1 Melee (Ranged,
  timed live, gap 440, aim Player, … blow in 477 ms, clip attack_bow_01)", skill `MeleeAtAnimationSpeedBow`.

### One cue for blows together (2026-11-08)

Several monsters swinging together gave a burst of cues where the player needs one roll (packs; the Trial of the Sekhemas,
where each hit costs honour). `DodgeCueMerge`: the warnings of a frame are collected, the rarer and then the nearer first; a
cue played for a blow due at T covers a later warning whose blow falls within 250 ms of T (a wind-up warned before its time is
known merges by when it is issued); a rare's, unique's or boss's warning is never covered by a normal or magic monster's cue.
A covered warning is logged "Dodge merged: … covered by monster N"; `dodge_audit.py` counts it as warned, not as a cue
(`--replay-merge` applies the rule to a log written before it). Counterplay words ("¡Sal!") are not merged.

Replayed on the day's traces (cues per second over the seconds with any warning; recall unchanged by design):

| Trace | Warnings → cues a second | Most in one second | Seconds with 3 or more | Covered |
|---|---|---|---|---|
| Mud Burrow, all monsters (larva swarms), 980 s | 2.87 → 1.66 | 7 → 4 | 500 → 117 | 1379 of 2816 |
| Clearfell morning, all monsters | 3.89 → 2.11 | 10 → 3 | 57 → 33 | 150 of 323 |
| Clearfell evening, all monsters | 1.55 → 1.33 | 5 → 4 | 35 → 11 | 56 of 373 |
| Ogham Manor rares, the user's ritual (uniques) | 1.05 → 1.03 | 2 → 2 | 0 → 0 | 0-2 |
| Cemetery, live with the rule, all monsters | 2.32 → 1.55 | 4 → 2 | 10 → 0 | 17 of 51 |

Cues still played keep their timing (Mud Burrow error p90 34 ms against the earliest feasible moment, the Cemetery 49 ms).
The window on the Mud Burrow trace: 150 ms leaves 144 seconds with 3+ cues, 250 ms 117, 400 ms 81; most covered blows fall
within 150 ms of each other, so 250 ms (about one roll) stays.

**In a trial every monster warns** (`DodgeWarningsAllMonstersInTrials`, on): the trial is known by its HUD, the game's own lines
(the Sekhemas' honour, a Trial of Chaos round), held 3 s across a missed frame; leaving it returns to the general switch.
Not seen live (no character has entered a trial). The tables tie the Sekhemas' floors to WorldAreas (`SanctumFloors` +0x8:
`Sanctum_1..4`; the foyers are in no table) and the Trial of Chaos' rooms only to `G3_10`'s terrain folder (`UltimatumRooms`
ARM paths), so the HUD is the surer sign.

## First study (2026-10-24, 0.5.5e, Mud Burrow)

### What memory shows (dev command `trace [seconds]`, `ActorTrace`)
Every frame, for each monster within a screen that is acting, the Actor bytes +0x780..+0xB80 that changed, the object
at Actor +0x8B8 (0x300 bytes) and the skills' use stages, beside the player's life. Mud golems, flesh larvae and
ranged larvae traced through Melee, GroundSlam, SpellProjectile and SpellAreaOfEffect:

- An attack start writes +0x8B0 (animation id), +0x8B8 (pointer), +0x8BC, +0x8C0/+0x8C4; nothing in the window changes
  again until the next animation. +0x850 is a float clock (+0.033 per frame), not the attack's progress.
- The object at +0x8B8 is a set of std::vector triples (event lists of the animation?); it does not change during the
  attack either. Its contents were not decoded.
- ActiveSkillDetails use stage (+0x08) and cast type (+0x0C) stayed 0 on these monsters.

No readable attack progress was found, so the timing is learnt instead. (Wrong place, 2026-11-08: the progress is in the
animated object's AnimationController, finding 1; the action is Actor +0x238, finding 3.)

### Learnt timing (`DodgeTimings`, `BossWatch`)
- Every monster within a screen is watched (rarity does not matter: a rare uses its kind's animations). When the
  player's life falls by 4% of its maximum in one frame and exactly one monster in reach has an attack under way (or
  ended within 300 ms), that attack's delay is recorded: key = monster metadata path without "@level" + animation id.
- The median of the last five delays is the attack's timing; saved in `config/dodge-timings.txt` after each blow learnt,
  so it carries across sessions.
- A rare's or unique's attack warns 500 ms before its learnt blow (at once when the blow comes sooner), at the wind-up
  while unknown. A rare's melee warns only if it is within reach when the warning is due.

Seen live: MudGolemWetEncased1 GroundSlam 1156 ms twice; HuhuGrubLarvaeEmergeSummoned1_ Melee 437 / 453 ms.
Melee samples of the golem varied (391 / 2203 / 2641 ms) with a 2% threshold (damage over time, later swings).
The Bloated Miller (SwollenMillerBoss, Riverbank, 2026-10-24, won with the scripted fight): GroundSlam (13) 1828 / 1781 ms,
DualStrike (62) 781 ms, HeavyStrike (71) 625 ms, ChargeEnd (11) 344 ms, Charge (10) 360 / 78 ms — a charge lands when
it arrives, so its delay follows the distance and the warning comes at once.

The timings measured in development ship as `catalog/dodge-timings.txt`, loaded before the player's own
`config/dodge-timings.txt`: a tester's first Miller fight is already timed, and their own blows push the shipped
samples out of each list of five.

### Hit times from the game files (2026-10-24)
The +0x8B8 object turned out to be the parsed `.act` entry of the action, static and shared by every monster using that
`.act` (same pointer for all larva Melee); it holds no time. A repeat swing writes nothing: the animation id stays and
the blows come one animation length apart (golem melee 661, 2125, 3656… = 661 + k × 1500).

The game's files do hold the hit frame (`tools/Poe2UiExtract hit-times` → `catalog/hit-times.txt`):
- The Actor's animation id (+0x8B0) is the row of `Animation.datc64` whose Id names the action (1 Melee, 13 GroundSlam,
  62 DualStrike, 71 HeavyStrike).
- `MonsterVarieties` +0x00 Id, +0x28 ACTFiles, +0x38 AOFiles, +0xD0 GrantedEffects; `GrantedEffects` +0x71 the skill's
  Animation row (inferred from 8 rows). Actions: Melee plus each skill's animation. Other offsets below are the community
  dat-schema's (poe-tool-dev, `schema.min.json`, 2026-10-25), whose row sizes matched every table read; the extractor
  stops using a table whose row size moves.
- `Animation` (0x6A-byte rows): +0x0A (schema "Mainhand_AnimationKey") is the action played when an `.act` lacks one,
  a chain ending at the generic action (SpellAreaOfEffectFire → SpellProjectileFire → SpellProjectile →
  SpellAreaOfEffect; ChargeEndLeft → ChargeEnd; LeapAttack → Melee); +0x2B / +0x34 the actions before and after
  (Charge: ChargeStart, ChargeEnd), +0x3C others it plays (Charge: ChargeEndAlt; LeapSlam: LeapSlamNear, LeapSlamMoving).
  The Miller's charge skill names ChargeStart and showed Charge (10) and ChargeEnd (11) live, so these follow-ups are
  timed too. Which id the Actor shows for a fallback is not traced: both get the time.
- `.act` (UTF-16LE) maps an action to its animations (`GroundSlam = "ground_slam_01";`, `@Alias`, `:options`, stance
  blocks). The hit of an animation, earliest first among an action's animations:
  1. `contact` in the `.ao`'s AnimationController (the client parses it too, finding 2), seconds; parents (`extends`) followed;
  2. else the `.ao`'s Melee section `damage_patterns[].key_frames` first value, a fraction of the animation (settings
     such as `offset_scale` may precede its list);
  3. else a `contact` baked into the `.amd` (each animation: name, once/loop, length ms, event count, then name / ms /
     position per event; versions 1–5 alike). The `.amd` and `.ao` contacts almost never overlap (15 animations of all
     `.ao`); the baked one agrees with the damage pattern's start where both exist (60 of 76 within 100 ms, median +59).
- Projectile speed (`/speed` on the line): the skill's main stat set (`GrantedEffects` +0xA8 → `GrantedEffectStatSets`
  +0x28 ConstantStats / +0x38 values) gives `monster_projectile_variation`, the Id (+0x00) of a `MonsterProjectileSpell`
  row for a spell or of a `MonsterProjectileAttack` row for an attack (`ActiveSkills` +0x40 types, via `GrantedEffects`
  +0x4F), whose Projectile (+0x04) row of `Projectiles` holds ProjectileSpeed (+0x38). Checked: 577 of the 599 skills
  with the stat share a name with their projectile (SnipeFallenKaruiArcher → FallenKaruiArcherSnipe), spell values are
  only found among spell rows and attack values among attack rows. The unit is taken as world units a second, that of
  the `.act` run speeds (Character.act 333–600) and the walk the radar measured (about 400); not timed live. A
  projectile with UseTargetLocation (+0x3C, mortars) gets no speed: its flight is not the distance at that speed. An
  action gets a speed only when every skill playing it fires one (the fastest is kept).
- Checked against blows timed in game: golem GroundSlam 1169 (1156–1172 seen), golem Melee 661 (672), larva Melee 430
  (437–469), Miller GroundSlam 1803 (1781–1828), HeavyStrike 578 (625). Miller DualStrike says 930 against 781 seen: the
  measured seed wins over the files.
- Coverage (2026-10-25, 0.5.5e): 6771 of 8919 monster attacks with an animation are timed (was 6019 of 8552): 3994 by
  an `.ao` contact, 2372 by a damage pattern, 405 by an `.amd` contact; 352 reached through a fallback action, 360 with
  a projectile speed; plus 258 follow-up actions (charge, leap and channel stages). Of the 7398 the mod warns of
  (`DodgeThreats` not calm) 6084 are timed. Untimed: 1314 warned of (280 animations with no server event, 1034 whose
  events hold no contact) and 834 calm ones (dodges, buffs, turns); 939 actions have no animation in their `.act`, even
  through fallbacks (skills cast without one, Rogue Exiles on the player's wildcard `Character.act`).
- Why the rest stays untimed: their server events are bespoke (`slam1`, `proj1`…`proj3`, `skull1`…`skull8`,
  `geotrigger`, `hit_ground`, `swipe`) and nothing in the client binds them to the damage: the names are in no dat table
  and in no `.ot`, and the AI scripts (MonsterVarieties AISFile) are not shipped. A name rule was tried and rejected:
  where an animation has both, the earliest hit-like event lies within 150 ms of the contact only 44% of the time
  (`hit_ground` 67%, `slam` 35%, `proj` 16%). The Miller's ChargeEnd (`swipe` 215 ms) was felt at 344 ms. These keep the
  wind-up warning until a blow is learnt. (2026-12-03: views, landings and a clip's sole event moment now time part of them, section "Untimed
  boss attacks".)
- Lines may end in `;noblock` / `;noparry` (or both): the player cannot block or parry that attack (`SkillFlags`,
  [parry notes](parry-and-stun-bar.md)); an untimed attack with flags is written as `=-;…`. 7117 lines on 2026-10-28,
  191 flagged; the timings themselves did not change.
- `catalog/hit-times.txt` had 7042 lines; the mod keeps 6929: 111 hits under 50 ms (mostly a contact at 0) are not
  believed, and a hit past 4000 ms only within its own swing (41 long boss attacks kept, 2 without a length dropped;
  before, every hit past 4000 ms was dropped, which with the hits under 50 ms made 5866 of 6019). Normal monsters play at
  speed 1.0; hasted or slowed ones are not traced (a learnt blow corrects them). (Their speed is AnimationController +0x1B0,
finding 1.)

The mod: `DodgeTimings.Delay` is the learnt median, else the files' hit; `Swing` the animation length. An attack that
keeps its animation warns again one swing later, and a blow felt in a later swing is learnt modulo the swing. A
projectile attack (`ProjectileSpeed`) lands its flight later: `TravelMs` = the gap between the bodies at the attack's
start ÷ speed, added to the release before the 500 ms lead; the warning still sounds after the monster turns away while
the projectile flies (`CanStillHit`), and a blow is learnt as its release (the flight taken off), since the flight
differs with each distance.

## Kinds from the data (2026-11-08, 0.5.5f)
Until now the *kind* of an attack (a blow beside the monster, a hit from afar, or nothing) came only from English words
in the animation's name (`DodgeThreats`), and the files only timed it. Now `hit-times` also asks the game's skill tables
what each monster skill does (`SkillThreats`), and the mod reads the name only where the tables are mute.

- Sources, all read-only and regenerated after a patch: `MonsterVarieties.GrantedEffects` → `GrantedEffects.ActiveSkill`
  (+0x4F) → `ActiveSkills` Id and ActiveSkillTypes (+0x40); the main stat set's implicit (+0x18) and constant (+0x28)
  stats. The ActiveSkills Id is the game's own kind of skill: `melee`, `geometry_attack` (a shaped blow beside the
  monster: slams, cleaves), `geometry_spell`, `monster_projectile_spell`/`_weapon`, `monster_mortar`, `table_charge`,
  `dash_to_target`, `teleport`, `monster_dodge`, `summon_specific_monsters_*`, `empty_action_spell`/`_attack`… (244 kinds
  among monster skills). No `ActiveSkillTargetTypes` table exists in PoE2, the `.ais` AI scripts are not shipped, and
  the ActiveSkillTypes of monster skills are too sparse to tell a buff from an area attack (both plain `Spell`).
- Verdict per skill, in this order: a projectile stat (`base_is_projectile`, `monster_projectile_variation`) or a known
  projectile speed → **ranged**; a Movement/Travel/Blink type on a melee or damaging skill (charges, leaps) → **ranged**;
  the `melee`/`player_melee*` kind → **melee**; a damage stat (`is_area_damage`, `spell_minimum_base_*_damage`,
  `base_chaos_damage_to_deal_per_minute`) → **melee** for `geometry_attack*`, else **ranged**; `base_deal_no_damage`/
  `deal_no_damage` → **calm**, except on carrier kinds (mortar, projectile, trigger, invoke, beam, geometry, channel,
  execute: their payload is another skill's, the Ram Giant's wheel throw and Volatile Dead's detonation among them);
  a calm kind by the game's own name (`teleport*`, `monster_dodge*`, `dodge_roll`, `change_to_stance*`, `transform`,
  `summon_*`, `revive*`, `raise_*`, `*_warp`, `add_buff*`, `unload_ammo`, warcries) → **calm**; anything else → **mute**.
  An action combines its skills: ranged wins, then melee, calm only when every skill is calm, mute otherwise; the basic
  Melee action (no granted skill) is melee; follow-up actions (Charge, ChargeEnd) inherit the kind as they inherit the
  block flags. The mute kinds are mostly `empty_action_*` (an animation whose damage the AI triggers through skills with
  no animation of their own, `…TriggerGA`), `execute_geal`, `geometry_trigger` and dashes whose landing slam is a
  separate skill (55 of 68 LeapSlam dashes have one): the name decides there, as before.
- A "contact" event is not a blow by itself: 473 actions the name calls calm have one (DodgeForward, Teleport, SpellBuff,
  Revive, RaiseSpectre, SummonMinion), so "anything with a hit event warns" would have brought the grub's Submerge back.
  A calm action is written `=-;calm` without its time.
- `hit-times.txt` lines now carry `;melee|ranged|calm[,noblock,noparry]`; 9025 lines (was 7117: untimed attacks with a
  kind are written too; launcher step "hit times" v3). `DodgeTimings.Threat(key)` gives the kind; `BossWatch` takes it
  before the name, and logs each attack it had to read by name once ("Dodge kind from the animation's name: … -> Melee";
  `NamedThreats` counts them). An animation id with no name at all now stays quiet instead of warning as ranged.
- Counts on the current files (monster attacks with an animation in their `.act`, 8967): kind from the data 5604 (62 %,
  5162 of them timed), calm by the data 218, left to the name 3145 (2139 the name warns of, 1006 it calls calm). Before,
  the name decided all 8967 and warned of 7692. Bosses (406 varieties with "Boss" in the path, 3011 attacks): data 1590
  (1414 timed), calm 80, name 1341. `hit-times <game> <out> <audit.tsv>` writes every disagreement with the name (668).
- Judged from the audit: the data **adds** 160 warnings the name missed and they look right: the Giant Starfish's four
  tentacle attacks play `SpellBuff*` animations with the `melee` kind; the Chimera's lightning breath plays `SpellBuffCold`
  and is a projectile; `RollingMagma`, `MagneticSalvo`, `FreezingSalvo`, `Spearstorm`, `WindstormLance`,
  `DoryaniHumanBossLightningZap` carry projectile or damage stats; Quadrilla's commando roll (`DodgeForward`) and the
  Mutewind spear flicker (`Teleport`) are `melee` skills. The data **silences** 66: summons on `SpellAreaOfEffect*`
  animations (Lachlann's swarm and wife, the Rust King's skeletons), Balbala's flicker clones (`teleport`), the
  Ancestral Turtle's bubble (`add_buff_to_target`). Kind swaps: 288 melee by the data (mostly `geometry_attack` slams on
  `SpellAreaOfEffect*` names: a rare's slam now needs it within 150 units, a unique's still carries) and 166 ranged
  (slams with `is_area_damage` through `empty_action_attack`/`geometry_spell`, the Hag's ice shard `Puncture`, the Risen
  Arbalest's basic shot on the `Melee` animation).
- Needs a live check: the Devourer's and Mud Burrower boss heads' `Submerge` (`minotaur_burrow`, `is_area_damage`,
  "MudBurrowerBurrowSpam": the data says the burrow hurts and warns every dive); geometry attacks as melee on rares
  (a far cleave may now go unwarned); the `melee`-kind dodge rolls and teleport strikes (warn only within reach).
  The grub's Submerge/Hide are not skills of its row: no data, the name keeps them calm.
- Agreement with blows timed live (363 "Dodge timing" log lines, 60 attacks, plus `dodge-timings.txt`): the files time
  53 of 60; median error 156 ms, 25 within 150 ms, 34 within 300 ms. Many live samples are a life drop attributed to
  the one attack in reach (values under 100 ms, a FungusBehemoth multi-hit at 125–3000 ms): on attacks with two or more
  samples of 100 ms or longer the median error is 86 ms (23 timed, 14 within 150 ms). Untimed yet felt: the Miller's
  Charge and ChargeEnd (bespoke events), FungusBehemoth 36/38, RustedSoldierBow 448.
- The per-patch news (`GameNews`, `GameNewsNotes`, `config/game-news.txt`) now says, for each new monster, its boss mark
  and `DodgeCoverage` ("7 attacks: 5 timed, 6 kinds from the data, 1 from the name"); for a buff its rule or hazard;
  for an area whether `area-names.json` names it; for a minimap icon its kind; for a screen whether the UI catalog has
  it; and counts the unclassified per table in the spoken line ("monstruos 12, todo cubierto; efectos 9, 3 sin
  clasificar").

## Per-skill verdicts, 2026-12-03

Found from the owner's play log: the Bloated Miller warned six times for `GTSwollenMillerZombieSummon` (a trigger whose
only skill summons zombies), Vase Monsters and Swarm Hosts warned on their summons, and unblockable children never
reached the parent the monster plays. The action-level verdict (all skills of one animation combined) stays; each
skill now also gets its own line, `skill|<GrantedEffects Id>=-;[melee|ranged|calm][,noblock][,noparry]`, which the
runtime looks up by the acting skill's id (`AttackReader.SkillId`). Code: `tools/Poe2UiExtract/SkillLinks.cs`,
`SkillVerdicts.cs`; launcher step "hit times" version 8. Research scripts were run on the dumped tables (`tools/research/gamedata/dat.py`).

### How a skill sets off another (from the tables)

| Channel | Data | Count |
|---|---|---|
| Geometry trigger | `GeometryTrigger` row (Id = the skill's SkillID) → `GrantedEffect` (+0x04) | 376 triggers name a skill; 151 name none |
| ExecuteGEAL text | `TriggerSkill( X …` / `DoAction( X …` in ScriptCommand, MoreCommand, Script; the GEAL is reached by an `execute_geal` skill (GEAL Id = SkillID) or a geometry skill's `GeometryAttack.ExecuteGEAL` | 34 GEAL rows name a skill |
| Generic skill trigger | stat `generic_skill_trigger_skills_with_id = N` on the parent (58 `trigger_beam`, 1 projectile) sets off the same monster's skills with `generic_skill_trigger_id = N` | 59 parents, 14 with no child on their monster |

Checked and not a link: `GrantedEffectStatSetsPerLevel.GrantedEffects` (only the skill itself on monster skills);
`TriggerBeam`, `EffectDrivenSkill`, `SuicideExplosion`, `MonsterMortar`, `SpawnObject`, `TableCharge`, `MoveDaemon`
hold no GrantedEffects key; `dash_to_target` landings and `empty_action_*` contents are chosen by the AI (no table);
summons (`alternate_minion` → SummonedSpecificMonsters) bring a monster, whose own attacks are its own. The clip-event
children of `BossEventChildren` are a guess from effect art made in the boss-mechanics step (after hit times): not used.
In all, 456 skills set off 464 others.

### Rules

- A skill's own verdict is `SkillThreats` as before (projectile/damage stats, melee kind, calm kinds, no-damage stat).
- Recursion (cycle-safe): harm anywhere below wins (ranged over melee); a skill with no data of its own that sets off
  others is what they are; calm only when all is calm, unknown otherwise. Flags union over the skill and everything below.
- A geometry trigger: the skill it names decides (the Miller's summon → calm, 58 actions); when it names none, or only
  unknown skills (the Hags' ice spikes are `spawn_object`), the old guess "sets off hits" (ranged) stays.
- Flags: `base_skill_cannot_be_avoided_by_dodge_roll_or_blocked` (28 skills) now means `noblock`; every flag stat counts
  as an implicit stat or a constant other than 0. 225 skill lines are noblock: 27 only by the new stat, 16 only from a child
  (`GTBirdStorm` ← `GAMutantBirdBirdStorm`, the Rust King's GT cascades, `GTTitanBossFlameWalkFire`…).
- Words: a skill still unknown is calm when its Id holds a whole CamelCase word of summon, spawn, revive, raise,
  resurrect, buff, teleport, heal, emerge, submerge, stance, hide, disappear, enrage, and no word the animation lists call
  a blow (`DodgeThreats`: Slam, Strike, Dash…), except for kinds that are a hit's shape or a blow the AI times
  (`spawn_object`, `geometry_attack`, `geometry_spell`, `empty_action_attack*`, `dash_*`, `detach_dash*`): about 170 skills.
  Whole words because `Run` would match `DjinnFireRune`.

### Numbers (0.5.5 files, 2026-12-03)

5368 monster skills and skills they set off: melee 1046, ranged 2205, calm 528, unknown 1589; 3802 `skill|` lines.
Against the 2026-11 file: 288 action lines changed verdict or flags (untyped → calm 121, ranged → calm 58, ranged →
melee 28, untyped → ranged 19, untyped → melee 1, ranged → untyped 1; 64 gained noblock), 118 new lines (115 calm
actions now written, 2 lead, 1 ranged). The false positives fixed: the Bloated Miller's SummonMinion; Swarm Host's
`EASSwarmHostDroneSpawn` (its SpellAreaOfEffect action is now calm); summoning triggers of Asinia, Avelyne, Beira,
Gelida, Isolde, Rael, Riona, Saphira, Lady Elswyth (RaiseSpectre), Colm, Murtagh, Tierney (SummonMinion), Gozen and the
Rust King (RainOfArrows), Grudgelash and Rootdredge (spell buffs), the Raven Trickster's mirrors, the Dredge Fiend
shaman's zombie walls. `EASSummonScarabs` shares its SpellProjectile action with the mortar `MMSSummonScarabs`
(projectile): the action stays ranged, the skill line tells them apart.

### Lead-in stages (`lead`)

The Animation table chains a cast's stages: a row's `AnimationStart` (+0x2B) comes before it, its `AnimationEnd` (+0x34)
after (Charge: ChargeStart → Charge → ChargeEnd, ChargeEndAlt in its other list). An action that a later stage follows and
whose clips carry no blow (no contact, damage-pattern key, baked contact or impact) is written with `lead`: 108 lines,
ChargeStart 48, Charge 45, ChannelStart 6, Kosis's DeliriumBossFire/LightningStart and Loop 9. The Miller's charge,
from `SwollenMiller.ao`: `charge_01` fires six `trample` events (0.01–0.5 s; `SwollenMillerChargeTrample`, a
geometry attack with knockback, hurts only who it runs through), `charge_end_01` a `swipe` at 215 ms
(`SwollenMillerChargeEnd`), the blow the log measured at ~330 ms. `TableCharge` (row 34: speed 600, 0.53) names no
skill. So the Charge stage can hit on contact but has no blow to dodge: lead. Kosis's fire and lightning loops are
channels whose damage the clips do not mark: a lead there is a guess. Seed `dodge-timings.txt`: `SwollenMillerBoss|10`
(Charge) is a lead stage; its delays (360, 78) are not a blow.

Open: `TCSwollenMillerCharge` and other `table_charge` skills carry no damage stat, so their lines give flags only
(the runtime falls back on the name "Charge"); 151 triggers name no skill (still guessed ranged, unless their words
are calm); `empty_action_*` skills stay unknown unless their words are calm.

## Untimed boss attacks, 2026-12-03

An attack the files do not time warns at its wind-up, heard as "the dodge sound at the wrong moment". On the 2026-12-03
`hit-times.txt` the 409 bosses (`boss|` lines of `boss-mechanics.txt`) had 3878 action lines, 720 of them harmful and untimed
(`=-`, not calm; 47 already `lead`). Each was classified from its clips' server events and its skills' kinds (a research
script over a dump of the extractor's inputs: classes by event names are a reading aid, not code). Code:
`tools/Poe2UiExtract/ClipView.cs`, `ClipHits.cs`, `MonsterAnimationFiles.cs`; tests `ClipHitTests`; launcher step
"hit times" version 9.

| Cause (before) | Lines | Now timed by | Left |
|---|---|---|---|
| Named events only (slam, swipe, stab, hammer…), no contact | 138 | view 18, landing 17, sole event 46 | 57 |
| No clip: Rogue Exile on the player rig (`Character.act`) | 129 | | 129 |
| No clip: basic Melee the boss has none for | 103 | | 103 |
| No clip: follow-up stage the monster has none for | 91 | | 91 |
| No clip: skill cast without an animation of its own | 79 | | 79 |
| Lead stage (no blow of its own) | 47 | | 47 |
| Events, none a blow (markers, dialogue, rig) | 37 | view 5, sole event 7 | 25 |
| Clip with no server event | 37 | view 19 | 18 |
| Channel or beam (continuous, no single blow) | 26 | view 1, sole event 2 | 23 |
| Projectile or wave let go at named events (`proj1`…`proj3`, `skull1`…) | 24 | view 1 | 23 |
| Mortar (lands after its flight) | 9 | | 9 |
| **Total** | **720** | **116** | **604** |

Besides these, 332 boss actions with no kind and no flags (not written before, the name decides) are now written timed:
boss timed lines 2696 → 3144. All monsters: 9758 action lines (was 9205), no previously timed value changed (162 gained a
swing length through a view).

### New timing sources, in order after contact, damage pattern, baked contact and impact

1. **Views** (solid, the controller's own definition). An AnimationController may define a clip as a span of another:
   `view_of = "combo_01"` / `view_name = "holy_combo_01"`, optional `view_begin`/`view_end` (ms) and `view_exclude_event`
   kinds (1957 views in the 1297 monster `.ao` controllers; 440 drop `"StandardEvent"`, the kind of every named event: idle poses). A view is
   in no `.amd`, so its clips had no length and no marks. Now a clip the `.amd` lacks takes its source's events, damage key
   frames and baked contact, cut to the span and moved to its start, each kind it does not list itself (the reactor
   centipede's `storm_ball_02` lists its own contact at 1.0 s over its source's 0.9 s); its length is the span. Example:
   Brakkus (`TwilightOrderGuardBossMap`) `MeleeCombo` (749) plays `holy_combo_01` = `combo_01`, whose damage pattern
   starts at 0.2165 × 3266 ms = **707 ms**; learnt live 759 ms (log 2026-12-02).
2. **Landing** `hit_ground` (solid: a rig event, beside `leave_ground` at the take-off, also baked into `.amd` clips).
   In the 43 clips that have both, a contact lies within -50/+250 ms of it in 30 (median 55 ms after). Brakkus `LeapSlam`
   (14, `holy_leapslam_01` = `leapslam_01`: leave 334, land 815, `slam` 840) → **815 ms**; learnt live 858 ms. A lead
   stage with a landing is timed (the Spirit of the Cat's charge, 2677 ms): 104 lead lines, was 108.
3. **Sole event**: a clip with none of the above whose named events, rig events aside (footstep*, move*, audio,
   start_target_update, tutorial_pause, *_step, leave_ground, pick_end), all fall within 50 ms (`ClipHits.OneMomentMs`)
   is timed at that moment: it is the only hook the AI has in the clip. Of the monster clips with no blow mark, 801 hold
   their named events at one instant and 43 within 50 ms (the Quadrillas' `rect_slam` 1162 / `sunder` 1167); the next
   spans are the player rig's `slow_begin`/`slow_end` pairs. Not for a lead stage (its event hands off to the next stage).
   The Miller's `ChargeEnd` (11): `swipe` **215 ms**, learnt 330–344 ms (seed 344 still wins); the swipe sets off
   `SwollenMillerChargeEnd`, a geometry attack whose GeometryAttack delay is 60 ms, so ~275 ms by the data, the rest
   latency. Also the Titan's `hammer` 1160, the Quadrillas' slam 1162, the Ezomyte Reaper's `slash` 750, Faridun Olroth's
   `chop` 394, the Mutant Bird's `ground_peck` 806, the Trialmaster's element bolts 776. Known misses: Kosis's barrage end
   (`get_weapons_back` 506: the cue sounds about when the stage starts, as before), the Arbiter's orbit totem
   (`spawn_spawner` 2133: the totem's bolts come later), Tangmazu's mirror beam (`beam` at 0, below the mod's 50 ms floor).

The live reader needs no change: `BossWatch.Dodge` times Live only from a clip's contacts (`AttackClock.IsBlow`), and a
clip timed by a view, a landing or a sole event has none in memory, so it is timed Nominal from the files' time on the
clip's clock (`AttackClock.MsToNominal`, rate-aware), as a damage pattern always was.

### What stays untimed, and why

- **No clip (402):** 91 follow-up stages and 103 basic Melee actions the monster's `.act` has no clip for, even through the
  Animation table's fallbacks: never played, so never warned (their lines only carry flags). 79 skills whose action has no
  clip (BlackJaw's `MPSBlackjawFireball` plays `SpellProjectile`, in no stance of `BlackJaw.act`): the AI casts them
  from another action's clip or with none, and nothing in the tables says which. 129 Rogue Exile actions use the player's
  `Character.act`, whose clips depend on the weapon set: not resolved.
- **Several named moments (57 + 23 + 25):** the AI picks which event sets off what; the names are in no table and the
  `.ais` scripts are not shipped. Where a clip also has a contact the same names rarely sit by it (`slam` 2 of 19, `proj`
  2 of 27, `slash` 0 of 12, against `hit_ground` 30 of 43), so a name rule stays rejected (section "Hit times from the
  game files"). Zolin (`VaalBloodPriestBoss_`): `teleport_wall_01` (`tele` 650, `reappear` 850, `stab` 3012; learnt 3066)
  and `blood_volley_01` (`proj1` 3068, `proj2` 3617, `proj3` 4696; learnt 3652 with the flight) show the right name is
  often obvious to a reader, not to the data.
- **Channels and beams (23):** damage over time, no single blow to dodge.
- **Mortars (9):** they land after a flight the files do not time (no speed for a target-located projectile).
- **No server event (18):** e.g. Zolin's basic `attack_01`/`attack_02`, with no contact and an empty Melee section.
- **Child delays:** a child skill's GeometryAttack/GeometryTrigger delay would add to its parent's event, but no table
  links an event to the child it fires (`BossEventChildren` guesses it from effect art for the boss census only).

## Attack names, 2026-12-03

The game names none of its monster attacks: in `ActiveSkills` the `DisplayedName` of monster skills is only "Basic
Attack", "Table Charge", "Dash" or empty. So when a rare or boss starts an attack marked unblockable, the mod speaks a
name it carries itself, `Poe2Accessibility/catalog/attack-names.json` (`{ language: { skill id: name } }`), looked up by
the acting skill's GrantedEffects id. The brass cue already says "unblockable"; the name says what is coming.

How they were made, by hand: the 225 `skill|<Id>=…noblock` lines of `hit-times.txt`, each named from the skill id's
words without the kind prefix (GA, GS, GT, GPS, EDS, MAAS, MPS, TC…), the animation and monster names of the 120 skills
the monsters actually play, and, where unclear, the shape and effect in `telegraph-skills.txt` and `boss-mechanics.txt`.
Names are 1-3 word noun phrases, no boss name; ids that are the same attack (Delirium death-zone explosions 1-8, left and
right hand slams, Triggered variants, Rust King combo/cascade ranges) share one name. Spanish follows the game's own
Spanish skill vocabulary where one fits ("Tormenta de huesos", "Ciclón", "Ola de frío"). All ten languages have the
225 ids; a language or id missing from the file falls back to English.

After a patch that adds unblockable skills, they appear in `hit-times.txt` as `skill|…=…noblock` lines with no entry in
this file: they are spoken with no name (the cue alone) until a name is added here for each new id in every language.

Checked against the owner's Atlas session of 2026-12-03 ("the bosses' unblockable attacks don't seem to be named"):
the game marks few map-boss skills unblockable, and each one cast in reach was named. Karash (`ShakariMap_`) has only
`MAASScorpionBossTailSlam` (named once), Brakkus (`TwilightOrderGuardBossMap`) only `MAASTwilightGuardBossComboHoly`
(named on all six casts), Vorrik (`RudjaDreadEngineerMAP`) only `GSRudjaSuicideExplode` and the Serpent caster only
`GASerpentCasterBossTailSwipeDetonation` (neither seen in the log); the salt golem boss, the Sanctum sentinels, Elvara and Rael
(`…HagBattleMap2`) and the Chimera have none. The four flag stats of `SkillFlags` are the only ones on any monster skill
(`base_main_hand_attacks_cannot_be_blocked`, `projectiles_cannot_be_avoided` and the like are on none), so
`hit-times.txt` holds every unblockable skill and all 225 have names. One process (20:15-21:47) read no monster skill at
all: the skill level key was taken at +0x1F0 from two skills not filled in at an area's load, so every `Dodge gate` line
showed `skill -` and the player's skill list held only supports; `DatKeySite` now tries the measured place first and
takes it back (docs/compatibility.md, skill level key). Still by design: a name is said only with the cue, at the first
frame the attack threatens the player, and only when its skill has been read by then.
