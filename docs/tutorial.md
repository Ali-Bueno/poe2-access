# Mod tutorial, woven into the game's own

Design agreed with the owner on 2026-11-30; built the same day (`Services/Tutorial/`, section 9), not yet heard live.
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
2. **Dodge practice against real monsters, only in the Riverbank:** while this character's tutorial actually runs
   there (the `Tutorial` setting on, the character's tutorial neither turned off nor finished) the dodge warning sounds
   for every monster (as `DodgeWarningsAllMonsters`), not only rares and uniques; anywhere else, or with the tutorial
   off, the owner's setting is untouched (pure `TutorialRules.AllMonstersWarn`, unit-tested for the off case). Plus a
   safe drill (section 5).
3. **Who gets it:** a new level-1 character is asked at its first entry (section 6); any character can run the
   practices (radar, dodge) again from the mod's menu.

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
| 0 | First entry, level 1 | The question: tutorial yes / not now / never (section 6) | Answered, or left unanswered (= not now) |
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

- `config/tutorial.txt`, one line per character: `name<TAB>step<TAB>level<TAB>experience<TAB>flags` (flags `later`,
  `off`, `drill`), the `PassiveResume` pattern; the name is the followed player's (`Player.Name`).
- **The start question** (owner, 2026-11-30, replacing an earlier "no question" idea): asked at the first calm window of
  a level-1 character in `G1_1` with no record, said again every 30 s while unanswered. Answer: the left trigger held
  and the right stick flicked **twice the same way** (pure `AnswerFlicks`, L3's flick thresholds): **up** yes, **down**
  not now, **right** never ask again. The first flick says which answer the second confirms; the second must come
  within 2 s (`AnswerFlicks.ConfirmMs`: the owner asked for the double-tap time, 300 ms, but the line said after the
  first flick needs longer to be heard; to be tuned live). Without the trigger, with R3 pressed (LT+R3 is the map
  glance) or another direction, it starts over. The game still gets LT and the aim, harmless in the start room.
  - **yes**: the tutorial runs from the step the world shows (PassedBy);
  - **not now**: flag `later`; asked again the next time this character enters the game while its tutorial is not
    finished (in the Riverbank or the camp; beyond the camp the record is closed as done). Leaving without an answer
    (the start room's barrier opening, or the area changing) counts as not now;
  - **never**: **global**, as in the D2R mod: it turns the `Tutorial` setting off (saved), so no character is asked and
    no tutorial runs; it is turned back on in the mod's menu, Tutorial. Only "not now" and "yes" are recorded per
    character.
- **A character made again under the same name** must not inherit the old record. The server keeps no creation time
  (D2R's key), so the record keeps the level and experience at its last save; on entering, a level or experience lower
  than recorded is a new character: the record is dropped and it is asked again (`TutorialEntry.SameCharacter`). A
  character deleted before its first kill had 0 experience too, so **in the Riverbank the world wins over the record**:
  3 s after arriving (`CalmWindow.ArrivalMs`, the entities in) the step goes back to the furthest the world allows
  (`TutorialRules.WorldCap`): the start room's barrier closed with 0 experience = step 1; a tutorial chest still closed
  = step 3 at most; the Miller alive = step 7 at most. Both are unit-tested (a recreated level-1 character against a
  finished record; 0 experience against a step-4 record with the barrier closed).
- The mod's menu (hold L3 1.5 s) has a **Tutorial** submenu: the `Tutorial` switch (default on; off is "never ask"),
  "this character's tutorial" (on/off, flag `off`; on again it resumes where the world shows), radar practice and dodge
  practice (left or right asks for it; it starts at the next calm window once the menu is closed). The practices work
  for any character, with the tutorial on or off.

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

## 9. What was built (2026-11-30) and what the live test must confirm

Files in `Poe2Accessibility/Services/Tutorial/`, wired by `Poe2AccessibilityCore.Tutorial.cs` (ticked first in
`TickSounds`, fault-isolated); the words in `Announcements.Tutorial.cs`. Pure and unit-tested (`TutorialTests`):
`TutorialGuide` (steps, PassedBy, cap), `CalmWindow`, `HelpLadder`, `DodgeDrill`, `AnswerFlicks`, `RollStance`,
`TutorialRecord`, `TutorialRules`, `TutorialLessons`. Live: `TutorialWorld` (entities, polled every 250 ms in `G1_1`),
`RollWatch`, `TutorialService` (question, pages, help, practices). Existing watchers only expose: `Radar.ExitSounded`,
`LostHint.HintNow`, `ScreenNarrator.LessonSaidAt`, `SoundGlossary.LengthMs`/`SettingGain`, `BossWatch.LeadMs`, the
menu's action entries (`IMenuActions`). No new memory offset: chest `+0x168` and blockage `+0x30` through the host's
`Chest`/`TriggerableBlockage`, the man's `StateMachine` and `Targetable`, the player's animation (+0x8B0) and, for the
dev trace only, the action's type (Actor +0x238 -> +0x120), all already read.

| # | Passes by (event while current) | Passes by (state, own or a later step's) |
|---|---|---|
| 1 | the radar played an exit and the player then walked 250 units (`Radar.OpenWorld`) along that ray | the man awake: targetable or `disabled` = 0 |
| 2 | - | the man's `active` != 0, or a panel/dialogue over the game while he is targetable |
| 3 | - | a `GallowsTutorialChest1/2` opened |
| 4 | a `TutorialBlocker*` closed -> open | `TutorialBlocker3/4` seen open |
| 5 | a monster seen alive is seen dead | - |
| 6 | - | the drill passed or its 3 rounds ran out (flag `drill`), or the Miller seen |
| 7 | a roll seen (animation `DodgeRoll*`) with the Miller alive | the Miller dead |
| 8 | - | `TutorialBlocker4` closed -> open after the Miller died, or the camp reached |
| 9 | the guide set on something | an area past the camp |

Pages wait for the calm window (section 2); step 1's first page also waits for the game's first objective line (up to
120 s from the arrival; it came at 88 s live). Steps 7 and 8 say their one sentence right after the game's next line
(step 7 only in a fight). A preview's sound plays once the reader is done; the radar, enemy, object, left-behind and
trail sounds are quiet meanwhile and while the drill runs. An enemy (`FightWatch` any-enemy) cuts a page being said
(it comes again) and stops the drill (it starts again in calm). Help ladder: 45 s stalls (no new explored block, not
100 units nearer the man or the chest), then the step's sound, the lost hint, the scanner once. Drill: warnings 2.5-6 s
apart, side at random, the blow 500 ms after (`BossWatch.LeadMs`); a roll 60-500 ms before it "a tiempo", earlier
"pronto", later "tarde", none "sin esquivar"; the press is the first of the roll's animation start and the pad's B.
Dev command `rolltrace` logs each change of the followed player's animation and action type.

**Needs the live test** (the Witch `tutoBrujapfcw`, untouched in the start room): the question and both flicks
(and whether 2 s is right); the roll's names and the B-to-animation latency (`rolltrace`); `TutorialBlocker1`'s
blocked bit and what opens it; the man's `active`/`disabled` change on the talk and whether a panel near him passes
step 2 wrongly; step 1's crossing (does an exit sound in the start room before the man); the chests' and barriers'
order; the first kill; the game's freeze lines for steps 7 and 8; whether the enemy-sound range beyond `FightWatch`'s
is muted during the drill; and every line said (AGENTS rule 30).
