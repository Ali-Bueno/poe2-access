# Mod tutorial, woven into the game's own

Design agreed with the owner on 2026-11-30. Nothing is built yet; this is the plan and its open research.
Sources studied: the D2R mod's tutorial (`D:\code\c++\diablo 2 access project`, `src/tutorial*.{h,cpp}`,
`docs/tutorial.md`) and PoE1Access's (`D:\code\c#\PoE1Access\PoE1Access\Tutorial.cs`, `AutoTutorial.cs`).

## 1. The idea

The game's tutorial is the spine; the mod adds no second tutorial beside it. The game says **what** to do (its
objective box, already read: `ScreenNarrator.OnTutorialChange`); right after, the mod says **how to do it without
sight**, in one or two sentences, and the step is passed when the player **does** it in the game, never when it has
been heard. This takes from the D2R mod its action-detected steps and its sound audition (name, meaning, then the
sound), and leaves out what went wrong there and in PoE1Access (section 7).

The owner's three decisions (2026-11-30):

1. **The scanner is a last resort.** It is not taught at the start; a stuck player gets a ladder of help that ends
   in it (section 4). Its full lesson comes in the Clearfell Encampment.
2. **Dodge practice against real monsters, only in the Riverbank:** while the tutorial runs there, the dodge
   warning sounds for every monster (as `DodgeWarningsAllMonsters`), not only rares and uniques; leaving the area
   puts the owner's setting back. Plus a safe drill (section 5).
3. **Who gets it:** a new level-1 character is asked at its first entry; any character can run the practices
   (radar, dodge) again from the mod's menu.

## 2. The game cannot be paused: speak in calm windows

The owner (2026-11-30): "no podremos pausar el juego para leer tutorial, así que habrá que detectar bien los
momentos de explicar, lanzar previews de sonidos". So every lesson waits for a **calm window**, and is short:

- **Calm** = in the world (`playing`), no panel or dialogue, no fight (`FightWatch.InFight` false, no enemy within
  the enemy-cue range), the game's own objective line already said (`SpeechFloor` / `Speaking` false), then 1.5 s of
  silence; give up waiting after a cap and drop to the shortest form of the line (D2R's numbers: 1.5 s quiet, 10 s
  patience, 3 s after an area arrival).
- **Sound previews only in a calm window**, and the world's own sounds are quiet while a preview plays (D2R's
  `QuietWorld`), so the lesson's sound is never mixed with a real one.
- **An enemy breaks the lesson**: the preview stops, the speech stops at the end of the sentence, and the lesson
  resumes from that page at the next calm window. A practice is never started with an enemy near.
- **Pages of one or two sentences.** A lesson longer than that is split; the next page comes at the next calm
  window, or at once if the player stands still.
- **The game's own pauses are used, sparingly.** The game itself freezes the character on four lessons (dodge B at
  the Bloated Miller, low mana flask, passive point View, engraving the uncut gem; STATUS "Tutorial lessons that
  freeze the character"). There the game's line comes first and is kept whole; the mod adds at most one short
  sentence after it ("es el sonido que practicaste"), never a preview.
- **Safe places carry the long lessons:** the Riverbank's first moments (before its first enemies) for the radar,
  the Clearfell Encampment for the scanner and the guide.

## 3. Steps (Act 1 opening)

Each step is recognised from the world's state, not from the objective box's text (the client's language varies):
area id (`G1_1` Riverbank, `G1_town` Clearfell Encampment, `G1_2` Clearfell), the tutorial entities
(`TutorialNPCZombie` the wounded man, `GallowsTutorialChest1/2`, `TutorialBlocker1-4`), the Bloated Miller. The
objective box's text can also give a language-free id: its lines are ClientStrings rows (`TutorialTalkToFirstNPCDirected`,
`TutorialExploreArea`), matched against the client's own table in its language. Signals and confidence per step:
[tutorial steps](research/tutorial-steps.md).

| # | Game's moment | Mod adds | Passed when |
|---|---|---|---|
| 0 | First entry, level 1 | The question: tutorial yes / not now / never (section 6) | Answered |
| 1 | Riverbank, "move" | The radar, sound by sound with audition: wall tock, open-floor breath, exit tin, the unexplored pips. Practice: "walk until you hear an exit's tin, and go through it" | The radar sounded a passage and the player crossed it |
| 2 | "Talk to the wounded man" | The NPC tap; find him by ear | His dialogue opens |
| 3 | The Large Chest with the gem (`GallowsTutorialChest2`) | The chest's sound; find it by ear | The chest is opened |
| 4 | Tutorial barrier | The barrier's sound and that the game's step opens it | The barrier opens (`TriggerableBlockage` +0x30) |
| 5 | First zombies | The growl, the magic/rare buzz, the crosshair blip ("attack when it blips") | First kill |
| 6 | Before the Miller (calm, Riverbank) | Dodge drill (section 5) | Drill passed |
| 7 | The Miller's dodge freeze | One sentence: the warning just heard is the one practised | A dodge roll is seen (the player's animation) |
| 8 | Passive point freeze | One sentence on where the mod reads the tree | The point is spent |
| 9 | Clearfell Encampment | Scanner and guide beacon, as the tool for when the ear is not enough | The guide used once |

A player already past a step passes it silently (D2R's `PassedBy`: a state that holds counts; an event counts only
while its step is current). No step waits on something that may never happen (D2R waited for gold that did not
drop): each has a state that ends it.

## 4. Radar first, scanner last: the help ladder

While a "find it" step (1-3) is current and the player makes no progress (no new ground explored, not nearer the
target) for a while:

1. Remind the sound to listen for, and play it once.
2. Later, the lost hint sounds toward unexplored ground (`LostWatch`, already built).
3. Only then: "si no lo encuentras, el escáner: mantén L3…" — said once per step.

The scanner is never blocked or disabled; using it on its own passes nothing and says nothing.

## 5. Dodge practice

- **Drill (safe, no game change):** in a calm window the mod plays the real dodge warning (`CueSynth.Dodge`, panned
  left or right at random) at random intervals; the player presses B (the mod reads the pad: `PadState`); it says "a
  tiempo", "pronto" or "tarde" by the press's time against the blow the warning stands for. In the game B rolls the
  character, which harms nothing. Passed at 3 of 4 in time. Stopped by an enemy coming near.
- **Real monsters:** in the Riverbank, during the tutorial, every monster's attack warns (decision 2).
- **The Miller:** the game pauses the fight 300 ms before the blow (`swollenmiller.ao` `tutorial_pause`,
  dodge-timing.md); the mod's warning leads by 500 ms, so it sounds before the freeze; the mod stays silent during the
  freeze except step 7's sentence.

## 6. Record, start, menu

- `config/tutorial.txt`, one line per character (`name<TAB>step<TAB>flags`), the `KnownPlaces` / `PassiveResume`
  pattern; the name from `semantics.CharacterName`.
- The question at a level-1 character's first calm window: yes / not now (asked again next time) / never. No new
  keys: the answer and "repeat the lesson" go through the existing gestures; the mod's menu gets a "Tutorial" entry
  (turn it on or off for this character, start the radar or dodge practice, the sounds glossary).
- A setting `Tutorial` (default on) turns all of it off.

## 7. Lessons from the two mods

- D2R: the world talked over the lessons (now quiet while one plays); waits guessed from text length (now ask the
  reader whether it still speaks); a step waited for gold that never dropped; the tutorial grew to one 930-line file
  (here: steps, calm-window gate, drill and record as separate services, the words in the phrase layer).
- PoE1Access: lessons were read, not done; navigation was described, never walked; the dodge warning was only
  described. Here every step is done in the game.

## 8. Research (2026-11-30, offline: the owner was using the PC)

Done from the game's files, the exe and the web; what each needs live is listed in the two notes.

1. **Steps** ([tutorial steps](research/tutorial-steps.md)): areas and the tutorial entities CONFIRMED; the wounded
   man's states, `TutorialBlocker1/2` and the game's `TutorialArrow` markers LIKELY; the player's quest flags are not
   read by the plugin (the Miller's `CompletedDodgeRollTutorial` 4533 cannot be seen), so step 7 ends on the roll.
2. **A real dodge** ([dodge roll](research/dodge-roll.md)): the player's animation name `DodgeRoll*` through
   `AnimationNames.Of` (as `ShieldWatch`), cross-checked by `Actor +0x120` = 0xED4C; no new offset. Works for pad and
   keyboard alike.
3. **The drill's window:** the roll avoids hits in its first 528 ms (`ActiveDodge`, `base_dodge_roll.atl`), not area
   damage; "a tiempo" = pressed 60-500 ms before the blow, earlier "pronto", later "tarde" (LIKELY; the 60 ms is a
   latency guess). Some monster skills cannot be dodged by rolling.
4. **Calm start:** the Riverbank's entrance room has no monster placements and is closed by `TutorialBlocker1` about
   25 steps away; the first monsters are likely 60+ steps off: step 1's previews fit there (LIKELY).

**Live, when the PC is free:** an entity dump at a new character's start; the roll's names, press latency and
length; the first monster's distance; then the services.
