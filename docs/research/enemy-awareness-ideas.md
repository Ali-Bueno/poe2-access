# Enemy awareness without constant beeps (ideas, 2026-11-29)

Status: **first step built on the branch `quiet-enemy-cues`** (the subtle style, [enemy sounds](../enemy-sounds.md#subtle-style-setting-enemycuestyle-default-2026-11-29));
the rest are ideas. The owner finds the enemy pulses useful but tiring ("a veces siento que hay mucho
sonido en pantalla"), and audio demos other players sent have no per-monster beep. This note keeps the options and an
outside suggestion so the next design session starts here.

## The problem with today's cue

[Enemy sounds](../enemy-sounds.md): up to four streams of growl pulses, with nearness carried by tempo (600 ms at the screen
corner, 150 ms beside the player). A pack gives about 9 pulses a second (measured live, "44 pulses in 5 s"). The cue is
loudest and fastest in a fight, when the player already knows the enemies are there from their own hits, the dodge
warnings and the state sounds.

## Options (from the cheapest)

1. **Nearness by loudness and brightness, not tempo.** A slow fixed pace (1-2 pulses a second). Far is quiet and muffled,
   near is loud and crisp. Same information without the rattle.
2. **Engaged enemies go quiet.** An enemy in reach, or hit by the party in the last few seconds, stops pulsing. New
   arrivals, flankers behind the player and distant elites keep sounding.
3. **One sound per pack.** One pulse from the group's centre, its size heard as a thicker sound, not as more pulses.
4. **Events instead of a stream.** Sound only on change: an enemy enters the screen (from its side; `EnemyNarrator`
   already says it), it enters reach (the reach ping exists), one appears behind, the last one dies. Otherwise
   silence, plus an on-demand sweep: one button plays each enemy once, left to right, in about a second (the polar scan
   of `reference/audio-navigation/swamp/navigation-spec.md` §3).
5. **Controller rumble.** Left/right motor for the side, strength for nearness, no sound at all. Unknown: whether the game
   drives the rumble itself (conflict), and which pad the owner uses.
6. **Profiles on a quick toggle.** All / elites and uniques only / events only / off, switched mid-game without the L3
   menu. Today only the settings menu changes `EnemySounds`.

Rumble is ruled out: the game already drives the pad's motors and the two would be confused (owner, 2026-11-29).

### Chosen direction (owner, 2026-11-29)

Goal: far fewer pulses, while the player can still keep a distance and hear that they are getting away. Work happens on
the branch `quiet-enemy-cues`, played with before any release.

1. **One distance stream.** Only the nearest threat pulses, at a slow fixed pace, louder and crisper as it nears
   (option 1). Silent beyond the screen. This carries "keeping my distance" continuously and quietly.
2. **Distance bands as events.** A cue when the nearest threat crosses a band: into reach (the reach ping exists), into
   "close", and back out past "close" (the player got away). Serious timbres, no rising tones (they sound cartoonish).
3. **Everyone else silent until they act.** Arrivals are spoken as today. In fights the second tier of attack classes
   below gives the others a voice only when they attack.
4. **Sweep on demand** (option 4) for a full picture, and the profile toggle (option 6) to go back to today's cue.

Order: 1 and 2 first (cheap, they answer the distance need), then 3, then attack shapes for the main threat, which need
the facing RE. Candidates are auditioned on an Artifact page beside the current growl before any code (AGENTS rule on
new sounds).

## The Elden Ring suggestion (a player, 2026-11-29)

Summary of what was proposed for an Elden Ring accessibility mod:

- Make **weapon movement audible**: a rushing-air sound attached to the weapon's bone, moving in 3D with the animation,
  so the player hears a sword drawn back to one side before a horizontal slash, raised for an overhead or pulled back for
  a thrust. This gives direction and timing, not a generic "dodge now".
- **Different treatments per attack type**: individual swooshes for slow deliberate swings; a quieter sustained sound for
  fast flurries (tracking each strike would overwhelm); own signatures for magic, projectiles and area attacks; existing
  game sounds (Margit's summoned sword and hammer) told apart by pitch or character.
- **Universal, not hand-made**: an offline analyser of animation events (TAE: attack timing, damage windows) and weapon
  movement classifies windups, single strikes and combos; a runtime part tracks weapon positions and plays the sound;
  manual fixes only for odd attacks and bosses.
- Goal: a consistent audio language for enemy attacks that still demands learning movesets, reading delayed attacks and
  timing dodges, so it shows what sighted players see without removing the challenge.

### How it maps onto PoE2

The principle (sound what the sighted player sees, through a universal pipeline from the game's data) is already how
the dodge warnings work: `hit-times` reads every monster clip's contact events and kinds offline, and `AttackReader`
follows the playing clip at run time ([dodge timing](dodge-timing.md)). The difference is the camera. Elden Ring is third
person and close, so the blade's arc decides which way to roll. PoE2 is isometric with small models: a sighted player
reads the **danger area** (the cone, circle or line on the ground and its windup), not the blade. So the PoE2 version
would sound the area's shape, and the data for it is mostly read already:

| Attack | What the data gives | Possible sound |
|---|---|---|
| Melee cone or cleave | `.ao` `Melee` damage patterns: shape, length, width, angle and key frames (the share of the clip it sweeps); kept in memory at `Melee` +0x180 ([dodge timing §4](dodge-timing.md)) | a swoosh panned across the cone's arc over its key frames |
| Slam with a place | contact events with a position in the monster's frame (9157 of 10589) plus the skill's radius | a falling sound landing at that spot |
| Shaped skills, ground markers | `GeometryAttack` / `GeometryTrigger` rows, `GroundMarker` effects with their delay ([attack telegraphs](attack-telegraphs.md)) | a ticking at the marked spot until it lands |
| Projectile, ranged | kind `ranged` from `SkillThreats` | a whistle from the shooter toward the player |
| Flurry | blows close together already merge into one cue ([dodge timing](dodge-timing.md), "One cue for blows together") | the suggestion's sustained sound |

Gaps: the monster's facing against the model frame is not measured (`AttackReach` ignores facing), so a cone's sides
cannot be placed yet. That is the one piece of new RE. Weapon bone positions are not needed and not read.

Limits: in packs this multiplies sound. `DodgeWarningsAllMonsters` stays off because it gave 2-7 warnings a second. The
rich version fits bosses, uniques and rares aimed at the player (the action's target, Actor +0x238). Normal monsters
keep a plain cue or none.

### Group fights (follow-up suggestion, 2026-11-29)

The same players proposed two tiers. The locked-on enemy gets the full spatial system. Every other enemy in the fight
gets a stripped-down warning from its position, one sound per attack class that needs a different response (horizontal
swing, vertical, combo, grab to start with). The player keeps track of the others without losing focus on the main
threat.

For PoE2 this fits, with two changes:

- **Who is the main threat.** PoE2 has no Souls-style lock-on to read. Candidates, in order: the boss; else the rare or
  unique whose current action targets the player (Actor +0x238); else the monster under the aim (`TargetNarrator`).
  The choice must be automatic and stable (no flipping between two rares every pulse).
- **The classes come from the response, as the suggestion says, but PoE2's responses differ.** The data already carries
  them: `hit-times` gives the kind (melee / ranged) and the `noblock` / `noparry` flags, and the attack-telegraph data
  says whether a blow lands on a place (get out of the circle) or a ground marker ticks (move off the spot). Candidate
  generic set: a melee blow (dodge or block), a blow that cannot be blocked or parried, a shot from afar, an area about to
  land. Grabs are rare in PoE2 and not a class in the data.

The second tier is also what would replace the presence pulse in fights (option 2): the engaged enemies are silent until
they attack, and then only their class is heard.

How Grace Kindred, the Elden Ring mod these players use, does it (one tracking pulse, attacks only, two voices): [study](grace-kindred-study.md).

Link to the beep question: if enemies sound when they **act**, the constant presence pulse can become sparse or
event-only (option 4). Presence would come from arrivals, the sweep and the game's own monster sounds.
