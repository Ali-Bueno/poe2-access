# Grace Kindred (Elden Ring) — how it sounds enemies (study, 2026-11-29)

Static study of Grace Kindred 0.3.16 (native x64 DLL, MinHook, loaded by ME3, PRISM speech): strings, `locales/en-US.json`
and a Ghidra 12 decompile; nothing run. Addresses are VAs in `Grace Kindred.dll` (base 0x180000000). **PROVEN** = seen in
code or strings, **LIKELY** = inferred. Kept for the design in [enemy awareness ideas](enemy-awareness-ideas.md); Elden
Ring offsets are not relevant here.

## The design in one line

No sound for an enemy that is not attacking. One calm tracking pulse for one target the player chose; every attack
within 20 m gets a short spatial cue, two at most at a time, and the tracking pulse steps back while they play.

## 1. Who makes sound

- No ambient or proximity loop per enemy exists (LIKELY: no code or setting for it).
- Tracking: only the scanner-selected enemy, NPC or object, toggled by a key. Lock-on adds one-shot sounds (acquired,
  changed, lost) and speech (PROVEN, main tick `FUN_180088ab0`).
- Attacks of any enemy, locked or not: an animation-event hook (`FUN_18004f8b0`) fills 24 attack slots
  (`FUN_18005b800`) and 24 projectile slots (PROVEN).
- Range: the nearest point of the attack's hitbox within `[enemy_audio] range`, default 20 m, 5-35 m (`FUN_18005d4c0`).
- Two voices: all slots scored per tick, the best two play (voice array 0x1803a3b40). Events older than 600 ms
  (projectiles 150 ms) are dropped (PROVEN).
- Spoken attack motion ("sweep left", "downward strike", "thrust toward you") only for the locked enemy (`FUN_180059540`).

## 2. Tracking pulse

- Interval (PROVEN, ~0x18008bb0b): `(lerp(3000, 780, smoothstep(clamp((15 - d) / 13))) - 100 * clamp((4 - d) / 3)) * 100 / speed%`
  ms. At 100 %: 15 m and beyond ~3.0 s, 10 m ~2.27 s, 7.5 m ~1.64 s, 5 m ~1.08 s, 3 m ~0.79 s, 1.5 m ~0.70 s, 1 m
  ~0.68 s: at most ~1.5 pulses a second. The near range has hysteresis (on at 15 m, off at 15.7 m).
- Loudness does not follow distance (LIKELY): gain is volume through a soft limiter only. **Distance is in the rhythm.**
- Front/back by pitch (PROVEN): `1.12 + 0.3 * forward / horizontal distance` (1.42 ahead, 1.12 beside, 0.82 behind),
  glided (`FUN_1800857b0`).
- Pan: HRTF through XAudio2 and `HrtfApo.dll` (`[enemy_audio] hrtf` = 1), with elevation; fallback equal-power stereo.
- While attack sounds play (PROVEN, 0x18008bab8): interval 4500 ms × 100 / speed (at least 2400 ms), gain 18 %.

## 3. Attack sounds

- Detection (PROVEN): a hook on the animation-event dispatcher reads attack and projectile events (types 1 and 5) ahead
  of time: when the hitbox opens, its capsule shape and size. Hooks `shape_update`, `dummy_matrix`, `projectile_flight`,
  `hit_hp_apply` keep positions current.
- Windup 260 ms before the hit window, faded in over 240 ms at `0.51 * volume * (1 - d / R)²`; swing at the window's
  start, down to 66 % after 114 ms; slot freed 800 ms after start (`FUN_18005b800`, `FUN_18005c710`).
- Kinds: windup (before the window), large AoE (hitbox extent ≥ 2.8 m, or a projectile-type one ≥ 6 m), thrust (motion
  classifier), swing (the rest). Bigger attacks sound lower: pitch `clamp(0.23 * size / 17 + 1.04, …, 0.6, 1.38)`.
- "Spatial Body-Based": the sound sits at the point of the attack's hitbox capsules (up to 16) nearest the player,
  updated every frame, so it moves with the weapon. "Generic Warning": the same detection with one shared sound (LIKELY).
- Motion speech (`FUN_180058d40`): both ends of the hitbox move ≥ 0.35 m nearly in parallel (cosine > 0.9); vertical
  > 1.6 × horizontal → strike down/up; along the blade toward the player → thrust; sideways → sweep left/right.

## 4. Mixing (`FUN_18005ef60`, PROVEN)

- Score `(1 - d / R) + 0.65`, +0.15 for large attacks, +0.14 if already playing (no flip-flop); under 0.003 or muted dropped.
- The main voice cannot be replaced within 85 ms of a switch unless the newcomer scores ≥ 1.45.
- Master soft limiter above 0.59. Speech ducks combat audio to 60 % for 48 ms per character (350-3500 ms) (`FUN_180008b20`).
- A game-state flag clears both voices and skips events (LIKELY the pause/menu gate).

## 5. Other ways it stays quiet

Lock sounds once per change; "enemy facing away" once or on an interval; distance spoken in bands, each with its own
3-30 s interval; the open-space cue has a single-cue mode; airborne / descending / landed once per change.

## Ideas for PoE2

1. No always-on growl per enemy: a continuous pulse for one target (the nearest threat or the selected one), the rest
   heard through their attacks.
2. Their cadence: ~3 s far down to ~0.7 s near (smoothstep 15 → 2 m), ~1.5 Hz at most, against our ~9 a second.
3. Constant loudness, distance in the rhythm; pitch for "in front / behind" (in PoE2's top-down view: above or below the
   player on screen, where we already lower the pitch).
4. Attack cues with a hard limit of two voices, scored by nearness and size, with a bonus and an 85 ms lock for the one
   playing.
5. Sound the attack at the point of its danger area nearest the player, ahead of the hit, size as pitch.
6. Duck the tracking pulse while attacks play (18 %, slower), and combat sounds under speech.
7. A range cap and hysteresis on every threshold.

Working files (scratch, not kept): the decompile `decomp.c` and `strings.txt` in the session's `gk-re` folder.
