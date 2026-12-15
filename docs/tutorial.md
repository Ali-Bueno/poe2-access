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

**Its two sounds** (the owner, 2026-12-01: "hazlos igual que los del mod de D2R", so the player notices the tutorial
speaks): D2R's `message` and `step done` (sine partials, peak -9 dBFS), resampled to 44.1 kHz as
`assets/tutorial_message.wav` and `assets/tutorial_step_done.wav`. The message sound plays with the start question and
each lesson's first page (`TutorialService.Chime`), the step-done one with "Hecho", a drill passed and the radar
practice done. Volume: the master's only.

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
- **Pages of one or two sentences.** A lesson longer than that is split. A lesson's first page comes in a calm window
  once the player is where it belongs; **the next pages follow 0.5 s after the reader and the last page's sound fall
  silent** (`TutorialLessons.FollowMs`), with no enemy near (2026-12-02, below). A page cut by an enemy or a game line
  comes again by itself.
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
| 1 | Riverbank, "move", after the game's "find a way to a safe place" (first push of the stick; 45 s for one who never moves) | The radar learnt by walking (`RadarWalk`, the owner 2026-12-01): "Camina a la derecha: hay una pared…", each sound named the first time it plays ("Eso es una pared, a la derecha"; the pips once), wall, open floor, a way out in that order, asked again after 25 s; then the wall tones and how to turn them on in the menu, and "cruza una salida" | The radar sounded a passage and the player crossed it |
| 2 | "Talk to the wounded man" | His tap as it is heard, with his side: "Ese toque que oyes es el hombre herido, arriba a la izquierda", then what the tap is; no preview | His dialogue opens |
| 3 | The Large Chest with the gem (`GallowsTutorialChest2`) | The chest's sound; find it by ear | The chest is opened |
| 4 | Tutorial barrier | The barrier's sound and that the game's step opens it | The barrier opens (`TriggerableBlockage` +0x30) |
| 5 | First zombies | The enemy's footstep, the magic/rare clink, the crosshair blip ("attack when it blips") | First kill |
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
  character, which harms nothing. Passed at 3 of 4 in time. Stopped by an enemy coming near. Before it, a page previews
  the unblockable cue (`CueSynth.Unblockable`, two low brass stabs before the dodge warning; the owner, 2026-12-01): the
  Miller's attacks 10, 11, 12 and 135 are `noblock` in `catalog/hit-times.txt`, so step 7's line names it too. A
  further page plays the game's own warning (`game_unblockable`, extracted by the launcher's sounds step 24; see
  research/game-audio.md), which sounds as the boss flashes red.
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
| 4 | a `TutorialBlocker*` closed -> open | `TutorialBlocker3/4` seen open; any tutorial barrier seen open (its own step only) |
| 5 | a monster seen alive is seen dead | the character has experience (its own step only: kills before the chest close nothing ahead) |
| 6 | - | the drill passed or its 3 rounds ran out (flag `drill`), or the Miller fighting (seen alive, a rare or unique in fight range); its pages and drill wait for the Miller to be seen |
| 7 | a roll seen (animation `DodgeRoll*`) in the Miller's fight (he is seen alive and a rare or unique is in fight range), never a drill's | the Miller dead; its one line is said in calm at his approach, not after the game's freeze |
| 8 | - | `TutorialBlocker4` closed -> open after the Miller died, or the camp reached |
| 9 | the guide set on something | an area past the camp |

Pages wait for the calm window (section 2); the steps after the first also wait for the game's own line (or 10 s);
a page with a sound is never said impatiently (stage A fixes below). Steps 7 and 8 say their one sentence right after the game's next line
(step 7 only in a fight). A preview's sound plays once the reader is done; the radar, enemy, object and
trail sounds are quiet meanwhile and while the drill runs. An enemy (`FightWatch` any-enemy) cuts a page being said
(it comes again) and stops the drill (it starts again in calm). Help ladder: 45 s stalls (no new explored block, not
100 units nearer the man or the chest), then the step's sound, the lost hint, the scanner once. Drill: warnings 2.5-6 s
apart, side at random, the blow 500 ms after (`BossWatch.LeadMs`); a roll 60-500 ms before it "a tiempo", later
"tarde", none "sin esquivar"; a roll before the warning answers nothing and a warning due while a roll runs waits for
its end ("pronto" stays in `DodgeDrill.Judge` for a lead longer than the guard, unused at 500 ms); the press is the first
of the roll's animation start and the pad's B.
Dev command `rolltrace` logs each change of the followed player's animation and action type.

**Needs the live test** (the Witch `tutoBrujapfcw`, untouched in the start room): the question and both flicks
(and whether 2 s is right); the roll's names and the B-to-animation latency (`rolltrace`); `TutorialBlocker1`'s
blocked bit and what opens it; the man's `active`/`disabled` change on the talk and whether a panel near him passes
step 2 wrongly; step 1's crossing (does an exit sound in the start room before the man); the chests' and barriers'
order; the first kill; the game's freeze lines for steps 7 and 8; whether the enemy-sound range beyond `FightWatch`'s
is muted during the drill; and every line said (AGENTS rule 30).

### Live test, stage A (2026-12-01 00:04-00:22, tutoBrujapfcw, start room; evidence `research/evidence/tutorial-stage-a-2026-11-30/`)

Plugin built from HEAD 11ced045 (1231 tests passed). The pad tool gained `chord l2|r2 ... --flicks N` (a trigger held, N flicks).

Checks:

- **Start question: passed.** Spoken at 00:04:46, 6 s after the area line and tagline (it did not wait for the game's objective
  line, which is not a calm-window matter); repeated every 30 s (00:05:16, :46, 00:06:16). Flicks without LT answered nothing.
  LT + flick down: "Abajo: ahora no. Otra vez para confirmar"; LT + flick up twice (0.4 s apart; LT released between the
  two calls): "Arriba: sí. Otra vez para confirmar", then `answered Yes`, "Tutorial activado. Para quitarlo: mantén L3 segundo y
  medio, y Tutorial". LT + R3 still gave the map glance. The 2 s window was never stressed (flicks were 0.4 s apart).
- **Radar lesson (step 1) sentences and previews: passed on the second run, failed on the first.** Second run (menu practice,
  00:22:28): each preview sound began 1.5-2.5 s after its sentence was queued ("Una pared cerca suena así" -> `radar_wall`,
  "Suelo abierto…" -> `radar_open`, "Una salida…" -> `radar_exit`, "Pitidos al final…" -> `radar_unexplored`), one at a time.
  First run (the real one, 00:06:41): the first sentence lacked "Una pared cerca suena así", and `sounds` showed no `radar_wall`
  or `radar_open` preview, only `radar_exit` and `radar_unexplored`.
- **No exit sounds in the start room: confirmed** (three legs of walking: `radar_wall`, `radar_open`, `bump` only).
  `TutorialBlocker1`: no command shows its blocked bit (`entities` lists the entity, "transition: 2 of 2", states absent).
- **Step 1 passed at 00:08:44.686, with no exit crossed.** The game's own line "Habla con el exiliado presionando A…" came at
  00:08:44.669 (the man went targetable, `disabled` 1 -> 0, from 146 cells away, five seconds after the eighth roll of the
  session; the cause is not known: it is not proximity). The mod said "Hecho" and "Cada persona cercana suena con este toque,
  desde donde está" right after the game's line, then at 00:08:53 "Camina hacia el toque hasta que el juego lo nombre, y A
  para hablar". Order and timing right.
- **The game's objective line did not come at 88 s: it came at 00:07:47, 187 s after arriving, with the first stick push of
  the session** ("Encuentra un camino hacia un lugar seguro…"). The lesson's first page waited the full 120 s cap
  (00:06:41) and was said before it; nothing was cut. Failed in the sense that the cap, not the game's line, released it.
- **Roll (`rolltrace`): passed**, see dodge-roll.md "Live read, stage A" (names `DodgeRoll`, `DodgeRollBack`, action 0xED4C,
  press-to-animation 27-65 ms, 1.0 s long).
- **Dodge practice: passed.** Starts when the menu closes (menu closed 00:11:23, help sentences first, round 1 at 00:11:37, 15 s
  later). Verdicts matched the presses: never pressed 4 of 4 "Sin esquivar" (verdicts T + 0.7 s, "Sin esquivar. 0 de 4 a tiempo.
  Práctica terminada"); B 20 ms to 0.4 s after the warning was detected: "Tarde" x3 (a 0.5 s command poll could not do better)
  and "A tiempo. 1 de 4 a tiempo"; continuous rolling every 1.25 s: "A tiempo", "Pronto", "A tiempo", "A tiempo. 3 de 4 a tiempo.
  Práctica superada". The 60 ms and 500 ms edges were not measured (no warning timestamp is logged).
  The world's cues were silent during the rounds (`sounds`: only `dodge` in each window), `friend` came back right after.

Findings (fixed or answered in "Fixes" below, numbered as the coordinator listed them):

1. **"Pronto" can be said for a blow whose warning never sounded.** A roll 0.5-1.5 s before the blow (`EarliestMs` 1500, the
   warning leads 500 ms) closes the trial as early before the warning plays (00:16:24.941: "Pronto", no `dodge` sound in that
   round). The player is told "too early" for a cue he was never given. Either shrink `EarliestMs` to the warning's 500 ms
   (a roll before the warning belongs to no blow) or say nothing for a roll before the cue.
2. **The first page of step 1 waits on a line that may come late** (187 s here, 88 s before: it follows the first movement or
   a timer). The mod's cap lets the lesson go first. Cheap fix: also release it when the player first moves.
3. **First radar lesson of the real start missed its wall sentence and the wall/open previews** (above); the menu run was
   complete, so the difference is in the real start's path (the LT+R3 glance was spoken just before; the page was released by the cap).
4. **L3 pressed or held says "Nada que leer aquí." and the whole controls list before the mod's menu opens** (00:08:54,
   00:13:12, 00:18:01, 00:22:12): not the tutorial's, but it talks over every practice that is started from the menu.
5. **The help ladder runs while the menu practices wait**: "Escucha este sonido" (00:11:25) came in the same breath as the
   dodge practice's sentences, then "Este sonido lleva hacia terreno sin explorar" (00:12:10) and the scanner line (00:12:55),
   all about the wounded man, the ladder rungs 45 s apart while the player was in menus/practices (not stalled by choice).
6. **Rolls move the character about 10 cells each and chained rolling with no stick walked it from (303,1371) to 11 cells
   from the wounded man** (414,1270) in the spam run: any live drill with continuous presses must watch the position. While
   near him "Hombre herido, A" was said again after every roll (about every 4 s), a repeated line.
7. `radar_open` and `radar_unexplored` previews measured an output peak of 0.004 against 0.225 (wall) and 0.302 (exit): the
   open-floor breath and the pips may be inaudible as previews (peak taken over a 0.5 s window, so confirm by ear).
8. The record `config/tutorial.txt` now reads `tutoBrujapfcw 2 1 0`: this character is no longer fresh (answered Yes, step 2;
   the man is awake in the game).

Fixes (2026-12-01, code and unit tests, not yet heard):

1. **"Pronto" with no warning:** a roll before the warning is no answer to any blow, and a warning due while a roll runs
   (1.0 s, `DodgeDrill.RollMs`) waits for the roll's end; every judged blow had its warning heard. Continuous rolling
   therefore gets no warning at all until it stops (`ARollBeforeTheWarningIsNoAnswerAndDelaysIt`).
2. **Step 1 waited on the game's line:** it no longer does; the other steps wait for the game's line (one up to 2 s before
   the step counts, stage A's came 17 ms before) or 10 s (`TutorialLessons.GameLineReady`).
3. **The first run's missing wall sentence and wall/open previews:** the answer and the player's long map glance kept the
   reader busy for the calm window's 10 s patience, and its impatient path said the page's first sentence only and no
   sound, twice. Now an impatient page is queued whole, and a page with a sound waits for a calm window
   (`TutorialLessons.MaySay`).
4. **L3 said "Nada que leer aquí" and the skill bar before the menu:** not the tutorial's (`L3Gestures` fired its hold at
   0.5 s, before the 1.5 s long hold, as always). In gameplay the hold is now reported on release, and not at all once the
   long hold opened the menu (`L3Gestures.HoldOnRelease`; menus keep the hold at 0.5 s).
5. **The help ladder over the practices:** the step's pages and the ladder wait while a practice is asked for, says its
   pages or runs its drill, and the ladder's stall counts in the world only (panels and the mod's menu pause it).
6. **"Hombre herido, A" every 4 s:** not the tutorial's, `ProximityNarrator`'s interact target (forgotten after 3 s
   without it, or 300 units away). Now a target found again within 10 s of last being the target is not named again
   (`TargetRepeat`).
7. **Quiet previews:** left. The preview plays the radar's own samples at the radar's own volume and level (the glossary
   key is the same), and a unit test finds the open-floor and unexplored cues as loud as the wall's in the samples. The
   0.004 is likely the `sounds` command's window: it counts a sound started when queued and its peak when mixed, so a
   0.18 s breath can fall in the next window. To be confirmed by ear.
8. **"Hecho" when the man woke:** "Hecho" is now said only for a step passed by the player's own event that the game does not
   answer itself (the radar's way out crossed, the guide used: `TutorialLessons.ModConfirms`); a state such as the man
   waking, a talk, a chest, a kill or a roll in a fight is followed by the game's own line, and the mod adds nothing.

### Live test, stage B (2026-12-01 00:34-00:54, tutoBrujapfcw, plugin of HEAD 31d6aaae; evidence `research/evidence/tutorial-stage-b-2026-12-01/`)

Part 1, stage A's fixes in the start room:

- **(a) L3 hold: partly passed.** A hold of 1.8 s opened the menu (00:35:58 "Ajustes del mod. Ayuda, submenú, 1 de 11") with nothing
  before it. A hold of exactly 1.5 s (the pad tool's `--seconds 1.5`) did not open it and said "Nada que leer aquí" plus the controls
  list on release (00:35:40): the release fell just before the tick that sees `LongHoldMs`, so the hold is reported as a plain Hold.
  L3 held + right-stick flick scans categories ("Personajes. Hombre herido, 16 pasos…", 00:36:24), tap L3 repeats (00:36:31): pass.
- **(b) Dodge practice: passed.** Round 1 never pressed: "Sin esquivar" (00:39:47); with six rolls 1.05 s apart: "A tiempo"
  (00:39:57), no "Pronto"; "Sin esquivar. 1 de 4 a tiempo. Práctica terminada" (00:40:03). Only about 6 s of continuous rolling.
- **(c) "Hombre herido, A": passed.** Said once per approach (00:40:32, 00:41:04); a re-approach inside 10 s was silent, rolls
  around him repeated nothing.

Part 2, the real tutorial (the record went 2 -> 3 -> 4, experience 68):

- **Step 2 passed** on the talk (00:41:13-00:41:29 the dialogue played itself, five lines; 00:41:35 "WoundedMan passed silently,
  now Chest": pass). The game then gave "Varita marchita" (A picked it up, inventory X equipped it: Chaos Bolt appeared on RB).
- **Step 3 lesson order: partly failed.** "Un cofre suena así, desde su lado" (00:41:45.157) was queued 4 ms before the game's quest line
  "Misión: Llegar a Sierraclara" and the objective "Encuentra Sierraclara" waited for it and was said at 00:41:50 (after the
  lesson): the game's line came second. Help ladder: sound reminder 00:42:20 ("Escucha este sonido"), lost hint 00:46:25; the scanner line
  never came (the step passed first): order right.
- **Death at 00:45:23**, my error: I stood still reading entity dumps while two Drowned reached me (Vida 50 % 00:45:20, 25 % 00:45:21,
  rule 25). Respawn at the start in a new instance (new monster placements; record kept step 3). No life flask was used.
- **First kills (step 5's signal) came before step 5**: with Chaos Bolt from 60-80 cells seven Drowned died (00:47-00:53) without damage;
  kills only count while step 5 is current, so none passed anything (record step 4, not 5). **Finding:** a kill before the barrier
  opens is lost for step 5; consider counting a kill seen at step 3-4 (step 5 has no state signal).
- **Step 3 passed on the chest** (`GallowsTutorialChest1`, "Cofre grande, A", 00:49:41: "Chest passed silently, now Barrier"). It holds
  the "Cetro traqueteante" (grants Skeletal Warrior, Spirit 100), not a gem; equipped in the off hand (inventory X, right stick right to
  "Mano secundaria", A): two Skeletal Warriors appeared by themselves, "Guerrero esqueleto" (00:52:05). No gem chest (`Chest2`) was found.
- **Step 4:** the previews played (`closed_barrier` 1 in `sounds`; lessons 00:49:51 "Un paso que el juego mantiene cerrado suena así",
  00:49:54 "Se abre cuando haces lo que pide el objetivo del juego"). `TutorialBlocker2` (bridge, about (466,790)) stayed closed (character
  does not pass; transition bytes unchanged) after the wand, the sceptre equipped and 7 kills; the objective box still read "Llegar
  a Sierraclara"; what opens it is not known. Stopped there (before the Miller).
- The dodge warning for every monster could not be checked: all kills were at range, `sounds` counted `dodge` 5 / 1 only.

Other findings: the ground tooltip's "Otorga la habilidad: …" and "Espíritu: 100" is on screen but only "Cetro traqueteante, A" /
"Varita marchita, A" was said (the inventory line has it); "Zona 1" (00:47:19) said with no context; the other players' chat lines on
screen are not read. Left: the Witch beside TutorialBlocker2's bridge, life 42/42, two Skeletal Warriors, nothing hostile near; game quit by
the menu, pad and host stopped. Not committed.

Fixes after stage B (2026-12-01, code and unit tests, not yet heard):

1. **Kills before step 5 were lost:** step 5 now also passes on a state, the character having experience (D2R: experience
   rising outside town is a kill; in the Riverbank only kills give it). It closes its own step only, so zombies killed
   before the chest or the barrier do not skip those lessons (`AKillBeforeItsStepStillPassesIt`).
2. **Step 3's page held the game's lines back:** the page was released by the 10 s patience in the same frame the quest page
   ("Misión: Llegar a Sierraclara…", waiting for the dialogue to close) and the objective ("Encuentra Sierraclara") came.
   Now a step's first page waits 2 s (`TutorialLessons.StepSettleMs`), a quest page waiting to be said counts as the
   reader speaking, and a game line asked for while a page is being said cuts the page: the game's lines since the page
   are said at once (`ScreenNarrator.GameLinesSince`, `TakeFloor`) and the page comes again later (`YieldsToGameLine`).
3. **A 1.5 s hold said the hold's line:** L3 let go on the frame the long hold was due was taken as a hold; now a release
   at or past 1.5 s is the long hold (`ALetGoAtTheMenusTimeOpensTheMenu`).
4. **A ground item's tooltip lines:** for the thing A picks up, the HUD path said only its quality; now it says every
   "label: value" line of the tooltip beside the name (properties, the granted skill, requirements, quality:
   `GroundTooltip.Details`). Which texts the ground tooltip holds was not logged in stage B: LIKELY, to hear.
5. **"Zona 1":** `ForkNarrator`'s numbered open place, said with no ways (open ground lists none). A place with neither a
   name of its own (a named room, a piece standing there) nor ways to tell is no longer said.
6. **The Witch's own line unread:** it is a chat line ("tutoBrujapfcw: No me uniré a los muertos hoy."), not a subtitle. On a
   new character the chat is empty when `ChatWatcher` first looks, so it takes another list of the chat panel that has text
   (LIKELY: the dump of that moment shows the message area with no children). Now, while the list watched never changed, the
   chat panel is looked at again every 2 s and a list that begins to hold up to 5 lines is taken as the chat, its lines said
   (`ChatDiff.NewlyFilled`); the list chosen is logged ("Chat list: …") for the live check.
7. **What opens `TutorialBlocker2`, and the chests:** [tutorial steps](research/tutorial-steps.md) §7. Nothing in the data
   says what opens any barrier (server-side; blocker 2 UNKNOWN, best guess the off-hand lesson's end). `GallowsTutorialChest1`
   (room `tutorial1*`) holds the class weapon, `GallowsTutorialChest2` (past barrier 2) the skill gem;
   `TutorialSupportGemChest` is placed nowhere. Signals kept: step 3 passes on either tutorial chest, step 4 on any tutorial
   barrier opening (its blocked byte); the barrier lesson promises no particular action.

### Live test, stage C (2026-12-01 01:08-01:34, tutoBrujapfcw, plugin of HEAD 1992711c, 1243 tests; evidence `research/evidence/tutorial-stage-c-2026-12-01/`)

Record: it began `4 1 119` (step 4) and ended `7 2 668 drill` (step 7, level 2). Three deaths, all mine (see 7, 8).

Part 1:

- **(a) L3 hold of 1.5 s: not tested** (the character was in the Riverbank's start for 15 s only; the menu was not opened).
- **(b) Chat: partly passed.** `Chat list: 4A8F0160070 with 1 lines, of 5 lists with text` (01:08:49), then `4A9169C6530 began to hold lines` (01:10:02) and
  the Witch's lines were read once each ("¡Creación patética!" 01:10:02, "Esto rezuma oscuridad..." 01:23:43, "Acabo de encontrar mi camino al poder." 01:25:19,
  Mortimer 01:30:53). The other players' lines on screen ("#testit... te invito a party") were NOT read (finding 2). The log line `Chat list` repeats every 2 s (124 lines).
- **(c) "Otorga la habilidad":** no skill-granting ground item seen (the Rattling Sceptre was already equipped). The gem Exhumar on the ground read
  "Nivel: 1. Costo: 7 de maná. Tiempo de lanzamiento… Límite de constructos" queued 47 ms before the name and the name then interrupted ("moved: Exhumar, A", 01:23:24): the details may be cut.
- **(d) No bare "Zona N"**: "Zona 2: sigue a la derecha, explorado a la izquierda" and "Zona 3: sigue abajo" came with ways.
- **(e) Order at step change: not checkable** (steps 4->6->7 changed with no game line at 01:20:37 and 01:22:03). At 01:31:27 the game's "Misión: Llegar a Sierraclara. Mata al Molinero hinchado" came first, then boss lines.

Part 2:

- **TutorialBlocker2 was open on arrival** in a fresh instance (after the previous session: wand, Rattling Sceptre in the off hand, 7 kills, quit by the menu); the character walked through it at (456,793) -> (480,764). The earlier instance kept it closed. So the open is applied on entering an instance after the off-hand lesson, not live. The mod saw it open from the start, so no closed -> open event; step 4 passed on `TutorialBlocker3` seen (01:20:37 "Barrier passed silently, now DodgeDrill").
- **Gem chest:** `GallowsTutorialChest2` at about (721,518), reached past the barrier. A: "Exhumar, A"; the game showed no tutorial text, only the tooltip's "X Engarzar gema" (not spoken by the mod: finding 6). X -> "Selecciona el botón al que asignar Exhumar" -> A on RT; B, B. The game's objective did not change at all (still "Llegar a Sierraclara").
- **Dodge warning for normal monsters in the Riverbank: pass.** `Dodge gate ... LumberingDrownedUnarmed|1 Melee -> timed nominal` (01:11:33.9) and `QuillCrab|63 Snipe -> timed live` (01:14:13.99); `sounds` at 01:17:37 counted `dodge 5`. No melee Drowned came close enough to roll on; the Quill Crab blow passed (01:14:22.3) and its ignite killed the Witch (death 1).
- **Step 6 drill** started 01:20:56 (10 s after the step began, beside the unopened gem chest) and ran: "A tiempo" x2 from continuous B; round 3 with no rolls "Sin esquivar". Three rounds ran out: "DodgeDrill passed silently, now MillerDodge" 01:22:03. Eight B presses moved the character from (718,586) to (886,408), 220 cells (finding 4).
- **Step 7:** the Miller (435 life, at about (1385,515), beside `TutorialBlocker4`) was fought twice. The game gave "Misión: ... Mata al Molinero hinchado y acaba con su furia" (01:31:27) and nothing else: **no dodge freeze appeared** and the mod's "Ese aviso es el que practicaste" was never said (the roll was not seen in a fight). The mod's boss warnings: "¡Arriba a la izquierda!" 01:31:33.9, died 01:31:35.8 (death 2); second: "¡Derecha!" 01:33:14.9, "Vida 50" 01:33:21, "Vida 25" 01:33:22.9, "¡Izquierda!" 01:33:25.3, died 01:33:27.3 (death 3). Steps 8 and 9 not reached; the guide was tried at step 7's walk (L3 + right stick, then L3 + R3: "Guiando hacia Zona sin explorar", 01:28:20).
- Left: the Witch alive at the arena checkpoint (level 2, 54/54), the Miller idle; game quit by the menu, pad and host stopped.

Findings (to fix):

1. The Witch/hostiles: a 3 s scripted shooting loop cannot answer the Miller's charge (85 cells in about 4 s); this is the tester's, not the mod's.
2. Other players' chat lines are not read; `Chat list` logged every 2 s.
3. At the checkpoint the game's popup text ("Los puntos de control rellenan...") was said at 01:21:26.2, cut one second later by the drill's "A tiempo" (01:21:27.25), and said again at 01:25:02 when the panels closed.
4. Rolls move about 20-25 cells each: chained presses (the drill's own advice) carried the player past the checkpoint and the chest.
5. The drill (step 6) began beside the gem chest before its lesson; the game's gem lesson shows no text, so the drill was the only voice.
6. "Engarzar gema, X" (the tooltip's action) was not said; the inventory line gave "Recoger, A. Tirar, Y. Inspeccionar".
7. "Nivel 2" then "tutoBrujapfcw (Bruja) es ahora nivel 2" (01:17:14): two lines for one event.
8. "Esquina inferior izquierda. Ya explorado" / "Borde inferior. Explorado 15 por ciento" (01:11:56, 01:18:57) are said unprompted while walking.
9. No Miller dodge lesson was heard: step 7's sentence is never said if the game shows no freeze; check what the game does for a character that dodges the first blow.

Fixes after stage C (2026-12-01, code and unit tests, not yet heard):

1. **"Chat list" every 2 s:** the re-search logged whenever its best list differed from the one watched. Now the list is
   logged once when found and once when the chat switches to a list that began to fill.
2. **Exhumar's lines before its name:** the HUD tooltip shows before the target settles (200 ms) and is named, so its lines
   were queued first and the name cut them. The tooltip's lines for the thing A picks up now go to `ProximityNarrator`,
   which says them after the name, or at once if the name was said already (`TargetDetails`).
3. **The bridge open on coming back:** any tutorial barrier seen open passes step 4, its own step only, so the start room's
   open barrier does not skip the chest (`AnOpenBarrierPassesOnlyTheBarriersStep`).
4. **The drill:** (a) its verdicts are queued, never interrupting, and a round in progress waits (stops, starts again in
   calm) when the game says an objective or quest line; a round starts only in calm, a quest page waiting counting as the
   reader speaking; (b) the warning's side alternates after a random first and the lesson says to roll away from it ("the
   left stick to the other side, and B"), so the rolls go back and forth; (c) step 6's pages and drill wait for the Miller
   to be seen (`TutorialLessons.PlaceReady`), and the Miller seen no longer passes the step: his fight does.
5. **Step 7 without the freeze:** the game froze nothing at the Miller (LIKELY its dodge lesson is skipped for a character
   that has rolled, [tutorial steps](research/tutorial-steps.md) §7.5). Step 7's line is now a calm page right after the
   drill, before the fight: "Los ataques del Molinero dan el aviso que practicaste: rueda lejos al oírlo". It still passes
   on a roll with the Miller alive, or on his death.
6. **"Engarzar gema, X":** it was said. The full log has it at the end of the gem's long tooltip line (01:24:09.891); the
   evidence excerpt cuts lines at 300 characters. No change.
7. **"Nivel 2" twice:** the second was the game's chat notice ("tutoBrujapfcw (Bruja) es ahora nivel 2"), read since the
   chat fix. With "Level up" on, a local character's own level notice is no longer read from the chat
   (`ChatDiff.IsLevelNotice`); the mod's "Nivel 2" stays.
8. **"Esquina inferior izquierda. Ya explorado", "Borde inferior. Explorado 15 por ciento":** by design, the part of the map
   walked into (`MapPartWatch`, setting "Say the part of the map you walk into", Navigation, on by default; controls.md
   "Glance at the map"). Left.

### Live test, stage D (2026-12-01 01:44-02:01, tutoBrujapfcw, plugin built 01:42 from HEAD 9c11deb3; evidence `research/evidence/tutorial-stage-d-2026-12-01/`)

Stopped on the rule "two more deaths": two deaths (01:57:00, 01:59:25). Steps 8 and 9 and check 5 were **not reached**. Record at the start `7 2 668 drill`;
the step became 8 (`PassivePoint`) at 01:49:56 (see 2) and the log has no later step line. The Witch ends alive (54/54, level 2, 26-27% to level 3) at the
Riverbank checkpoint in a fresh instance; game, pad and host closed by the menu.

Checks:

1. **L3 hold of 1.5 s: pass.** The first speech was "Ajustes del mod. Ayuda, submenú, 1 de 11" (01:45:37.645), nothing before it. The menu has the
   Tutorial submenu (9 of 11); "Práctica de esquiva" (4 of 4) starts with right: "Empieza al cerrar el menú, cuando haya calma", then after closing (L3 twice,
   "Ajustes guardados") the lesson 01:46:43 / 01:46:47 / 01:49:37 / 01:49:41 ("Rueda lejos de él: el stick izquierdo al otro lado, y B"). The side of each warning is
   **not in the log**, so rolling away from it cannot be checked by a script (the mod only judges B's time): eight B rolls with the stick alternating left and right
   moved the character 6 cells in all ((1214,554) -> (1208,554)). Verdicts: "Sin esquivar" x3, "A tiempo", "Tarde"; none over a game line (the game's "Punto de control" came 0.7 s after "A tiempo").
2. **Step 7: partly.** On arrival (01:44:46) the arena checkpoint said only its own lines; the line "Los ataques del Molinero dan el aviso que practicaste: rueda lejos al oírlo"
   came **only after the first drill ended** (01:47:15.023, kept). Then a drill roll with the Miller alive 160 cells away passed the step: "MillerDodge passed by doing
   it, now PassivePoint" (01:49:56.321): any roll passes it, so the practice's own roll skips the Miller's lesson. The fight (4 warnings rolled on, "¡Arriba a la izquierda!",
   "¡Derecha!", "¡Izquierda!", "¡Muévete!") showed no game freeze, again. The Miller's blows: slam 1.7 s after "¡Izquierda!", 2 s after "¡Derecha!".
3-4-5. Not reached.

The fights (my scripted tester): level 4 was not reachable: about 12 Drowned died (mostly to the skeletons) for 1% of level 3 (26 -> 27% by L3 double tap, 01:51:59 and 01:52:35).
Death 1: the Miller (reached from 85 cells with Chaos Bolt, he closes 85 cells in about 4 s) hit 54 -> 11 in one blow and the tester stopped reading life (the tester's fault).
Death 2: with a reactor rolling on every warning and a flask on life < 60% the Miller fell to 29% (about 125 of 435) before the 6 flasks ran out ("Frasco de vida menor vacío"
01:59:02, "Sin frascos" 01:59:11); two blows kill a 54-life Witch. A third try with the refilled flasks (they refill on respawn) would likely finish him.

Findings (rule 30):

1. **Map opened while the mod menu was open:** D-pad down toggled the game's map ("Mapa. La orilla del río…" 01:45:48, "Mapa oculto" 01:45:49, again 01:45:51-55); the menu does not take the D-pad (the menu reads the right stick).
2. **Quill Crab repeated:** "Cangrejo puercoespín, abajo a la izquierda" at 01:45:43.4, 01:45:46.2 and 01:45:47.1 (three times in 4 s), "Inflamabilidad" twice (01:45:44, 01:45:56); the Witch dropped to 15/54 while the menu was open (menus do not pause the game; the tester's fault, but the repeats are the mod's).
3. **Step 7 passes on the drill's roll** (above): the lesson on the Miller's warning is skipped by the drill itself; and the step's line only comes after the drill, never on arriving at the arena.
4. **Verdict late:** the roll at 01:49:56.3 got "A tiempo" at 01:49:58.17 (1.8 s later).
5. **Map parts and landmarks in the boss fight:** "paso estrecho", "Barrera cerrada" (01:58:34-35), "puente"/"Puente" (01:59:09, 01:59:15), "Esquina inferior derecha. Explorado 79 por ciento" (01:59:17.5, Witch at 21 life, Miller at 29%), "Borde derecho. Explorado 92 por ciento" (01:59:44.5, at respawn): a sighted player is not told those mid-boss-fight.
6. **The radar practice cannot end in the arena:** started by mistake at 01:48:32 ("Camina hasta oír una salida, y crúzala", 01:48:49) it said nothing more for the 30 s that followed and coexisted with the next drill; the tutorial submenu reopens on its last item, so a flick down lands on a different one each time.
7. **XP:** minion kills and level-1 Drowned give almost nothing at level 2; "level her up to 4 first" is not practical in the Riverbank.
8. Game menu lists "Resucitar en el punto de control, botón, 7 de 9" while alive (the game's own item, not the mod's).

Fixes after stage D (2026-12-01, code and unit tests, not yet heard):

1. **D-pad down opened the game's map with the mod's menu open:** pre-existing and by design: the mod's menu moves with the
   right stick only, and the mod cannot keep a press from the game (it reads the pad, it does not own it), so the D-pad
   stays the game's. The tester's script pressed the D-pad. Now written in controls.md (Settings menu).
2. **Repeated enemy and buff names:** pre-existing. `EnemyNarrator` names each new monster once by id, so a kind coming
   into view one by one the same way was said each time: now the same kind and side within 10 s is said once
   (`RecentLines`). `HarmfulBuffs` named a buff again when it came back after 2.5 s gone: now not within 15 s of being named
   (`HarmfulBuffs.RenameMs`).
3. **A drill roll passed step 7:** new (stage C's step 7 counted any roll with the Miller alive). A roll passes it only in
   his fight (seen alive, a rare or unique in fight range) and never while the drill runs (`TutorialRules.FightRoll`); the
   Miller seen no longer counts as a fight. Step 7's line waits for the Miller to be seen, so a record already past the
   drill hears it at the arena. The first time the Miller is seen alive in a visit, a record past his fight goes back to
   step 7 (the world wins; once a visit, so a roll in his fight that passes the step while he lives is not undone).
4. **"A tiempo" 1.8 s after a roll:** not a delay. The roll at 01:49:56.3 came before the warning, so it answered nothing
   and held the warning back for the roll's 1 s (the stage A rule); the warning then played and the next roll, at 58.17,
   was judged at once.
5. **Place lines in the Miller's fight:** pre-existing. Non-urgent place news (a place's name, a fork, a part of the map, what
   stands near) is now skipped, not queued, in a fight with any enemy (`SpeechPriority.QuietInFight`, `FightWatch`), as
   ground items and local chat are; a map's hint, a discovery and a trail still speak; the Trial of Chaos, all fight, keeps
   its way lines. **2026-12-15, at the owner's word:** a fork, the ways left pending, a way that opened and what stands
   near (checkpoints, exits, shrines, characters; loot by its own setting) are said in a fight again, waiting their turn
   (`SpeechPriority.Say`, `inFights`): skipped, a fork was taken for told and never heard. A place's name, a part of the
   map and a trial's room stay skipped.
6. **Practices:** new. One at a time: asking for one stops the other with a short line, and the entry of a practice that
   runs says "en curso" and stops it. The radar practice's waiting line is its last page, said once. The Tutorial submenu
   reopening on its last entry is how every submenu behaves (each reopens where it was left, `SettingsCursor`): kept.

### Live test, stage E (2026-12-01 02:10-02:29, tutoBrujapfcw, plugin of HEAD 7fe5f1a9 built 02:07; evidence `research/evidence/tutorial-stage-e-2026-12-01/`)

Stopped on the rule "two deaths" (02:25:12, 02:27:53). Steps 8 and 9 were **not reached**; record at the end `8 2 938 drill` (PassivePoint), the Witch alive at the
Riverbank start in a fresh instance, game, pad and host closed by the menu. `tools/computer_use/pad.py` gained a `multi` request (both sticks and several controls held at once, for
a roll with the stick pointing and for a volley); the bot (`lib.py`, `walk.py`, `fight.py`, `grid.py` in the evidence folder) reads memory only, walks by the terrain dump's walkable grid.

Where things are (the instance's layout is the same each time): the character enters at cell (1214,554); the Miller (435 life, SwollenMillerBoss) stands about 170 cells east, at (15060,5592) world,
beside `TutorialBlocker4` (15179,5571). The checkpoint to the west (cell 815,467) is across the river; nothing there. Chaos Bolt (RB with the right stick aimed) hits from 1000 world units; the life
flask is D-pad left, the mana flask D-pad right, B is `circle` in `pad.py`.

Checks:

1. **Arrival: pass, with one finding.** Seeing him alive (02:24:15.114) logged "the world shows tutoBrujapfcw at MillerDodge, not PassivePoint" (record 8 back to 7); the game's "Punto de control"
   and "Arena" came at 02:24:15.2-.5 and the step's line "Los ataques del Molinero dan el aviso que practicaste: rueda lejos al oírlo" at 02:24:25.114 (10 s later, calm, before any fight). In the fight
   (02:26:57-02:27:54) there was no map part, place or landmark line. Dodge warnings sounded (`sounds`: dodge 35). Step 7 passed on the first roll in the fight (02:27:06.553), not before.
   Warnings spoken: "¡Derecha!" (slam, 02:27:09.0), "¡Arriba a la izquierda!" x4 (slams), "¡Muévete!" (the summon, 02:27:45.9).
2. **Step 8: not reached** (the Witch died to the Miller at 336 of 435, 77%, with the six flasks drunk).
3. **Step 9: not reached.**
4. **Rechecks: partly.** Enemy kinds gated: "Cangrejo puercoespín, izquierda" 02:13:47, "…2, arriba a la izquierda" 02:24:03, "…izquierda" 02:26:09 (never twice within 10 s, each with another side or count);
   "Inflamabilidad" and "En llamas" once each (02:13:49, 02:13:53). A picked-up gem and a level-up did not occur: not tested.

Deaths: the first (02:25:12) was the bot's: its first roll sent an unknown control name and the script stopped while the Miller charged (ChargeStart 135 from 840 units); the second (02:27:53) after 53 s of
fight: 14 rolls, 8 flask presses (6 uses), 18 bolts; he reached melee at 141 units and stayed there, so each blow (43-54 life) came while rolling away did not part them.

Findings (rule 30, times as in the log):

1. **Melee and charge give no dodge warning:** the gates for `71 HeavyStrike` (02:27:21.9), `77 Backstab`, `62 DualStrike` (02:27:52.99) and `135 ChargeStart` (02:25:0x and 02:27:05.4) logged "timed nominal"/"wind-up"
   but no spoken warning came; only slams (`13`) and the summon (`153`) warned. The life lines "Vida 50 por ciento" (02:25:09.6) and the death 2.7 s after "¡Arriba!" (02:25:10.4) show what a blow costs. Whether melee is meant unwarned is for the owner (dodge-timing doc); the charge from range kills the Witch unwarned.
2. **"Frasco de vida menor recargado, 6 usos" before "En juego"** on respawn (02:26:08.84 / 08.97): a refill said before the game's "playing" line; minor.
3. **The game's "Presiona RT para usar tu nueva habilidad" tip** stood on screen at the start (02:11, not spoken by the mod); the mod's speech has no line for it (stage C finding 6 was the gem tooltip, the same class).
4. **Tutorial lines while walking in calm are plentiful** ("Cruce 1: sigue abajo a la derecha…", "Dejas un camino pendiente…", "Esquina inferior derecha. Explorado 79 por ciento" 02:20:29) during a test of other things: place news in calm, kept as designed; the owner may find the stream heavy.
5. **"Mortimer: ¡Mujer oscura! ¡Asístenos!"** (02:27:02, the game's) arrives over the first seconds of the fight; not the mod's.
6. The `StopPad`/ `pad.py quit` then `serve` while in game does not disconnect the game (it stayed in the Riverbank), and a `key enter` sent afterwards opened the chat ("Chat… Editar mensaje", 02:12:44): a tool pitfall, not the mod's.

Next: a third try needs a plan against the Miller's close blows (he stays at 141 units; the mod's melee warning, finding 1, would help a blind player and a bot alike); not repeated here (two deaths).

Answers and fixes after stage E (2026-12-01, code built and tested, not yet heard):

1. **The Miller's melee and charge "without a warning":** the dodge warning is a sound (`CueSynth.Dodge`), never speech; the
   spoken "¡Derecha!", "¡Arriba a la izquierda!", "¡Muévete!" are the boss mechanics' guidance, another feature. The gate's
   reasons "timed nominal", "timed live" and "wind-up" are its warn verdicts (`DodgeGate.Decide`: `Due`), "blow passed" and
   "out of reach" its silent ones, and each reason is logged once per attack kind, so the log cannot show every blow. For
   the logged ones: ChargeStart 02:25:03.189 "wind-up" warns at once, about 1 s before the charge lands (the Charge clip's own
   "timed nominal" at 04.170 had its blow 100 ms later, so its second cue came at once, too late to help); Backstab
   02:25:07.354 (blow 07.970), HeavyStrike 02:27:21.903 (blow 22.520, 618 ms learnt) and DualStrike 02:27:52.986 (blow
   53.753) were "timed nominal" with their blow 600-770 ms ahead: due 100-270 ms later, past the 600 ms gap since the
   Miller's last cue, and a lesser monster's cue never covers a unique's (`DodgeCueMerge`). Each play was logged only at
   Debug, so the log cannot prove it; the session's sound tally (02:28:34) counts 35 `dodge` cues. Conclusion: LIKELY played,
   no fault found in the gate. Now each warning of a rare or unique is logged at Info ("Dodge warning: monster …") so the next
   fight shows every one with its time. The first death came 2 s after the GroundSlam (spoken "¡Arriba!", life 50 % since
   02:25:09.6), not from the charge. A unique warns wherever it is seen, by design: the charge from range is warned at its
   wind-up.
2. **"Frasco de vida menor recargado" on respawn:** a respawn reloads the same area without an area change, so the flask
   watch's silent first read was not reset (pre-existing). The loading state now resets it, as it does the barriers.
3. **"Presiona RT para usar tu nueva habilidad":** blocked on a live read. The text never reached the screen watcher (no
   "Screen" log line holds it in the whole session), so it is not in a layer the mod reads: likely a world-anchored tip
   (`world_ui_layer_parent` is skipped by prefix) or the HUD's `tutorial_popup` drawn apart (ui-layers.md). No UI dump of that
   moment exists. Next live step: when the tip shows, dev command `dump visible` (or F6) and search the dump for the text;
   then read that element once, like the objective box.

### Owner's run of 2026-12-01 (friorin) and its fixes

1. **Previews cut short (all of them, since the start):** a preview hushes the world, and the enemy sounds, told "not
   active", stopped every voice (`AudioCueService.StopAll`), the preview just started among them. That is the near-silent
   `radar_open` and pips measured above. Now a tutorial hush only stops new enemy cues (`EnemyCues.Tick(active, hushed)`);
   a menu or dialogue still stops everything.
2. **The radar lesson came before the game's first objective** (06:29:28, the objective at 06:30:05 on the first push of
   the stick). It now waits for that line in this visit (`GameLineReady`'s `arrivedAt`), at most 45 s; the activation line
   ends "Camina con el stick izquierdo para empezar".
3. **The radar by ear, not by previews** (the owner: "camina hasta oír una pared, luego una salida… que leas el mapa y
   digas camina hacia tal dirección, ahí hay una pared"): `Radar.WallAhead` (an open ray whose wall is 260-500 units off),
   `Radar.ExitAhead` and `Radar.Sounded` feed `RadarWalk`. Open floor has no way to point at (it sounds only where a wall
   ends), so it is asked for as "camina junto a una pared hasta que se acabe".
4. **Wall tones offered** (the owner): a page after the walk, with the menu path; said before step 2's pages instead when
   a way out was crossed first.
5. **The wounded man:** no preview; his tap named as heard, with his side (`TutorialWorld.TargetSide`).
6. **A deleted Huntress made again as friorin kept the old record** (level 1, experience 0 both: the level and experience
   check cannot tell them apart), so no question. Now the game entered from character creation (`GameStateService.FromCreation`,
   `CreateCharacterState` straight to the game, not through the list) drops the record of that name for a level-1
   character, and going back to the list or creation makes the tutorial enter whoever comes next anew (`LeftGame`), so
   a delete and remake in one session counts too.
7. **Second run (06:54): "it jumped straight to the chest".** The walk named open floor, a wall and the pips in 10 s, then
   the man woke (his proximity trigger, a few steps from the start) and step 1 passed silently; the wall tones page took
   step 2's first slot, the player talked to him before "Ese toque que oyes…" came, and the chest's pages were the next
   heard. Now the walk goes on through the first steps (stopped at the drill), its requests wait for the step's own pages,
   and the wall tones come when the walk ends (beside the step then, without "cruza una salida"), not before step 2.
8. **The owner's notes after that run:** (a) the start room's objective "Encuentra un camino hacia un lugar seguro" comes
   only on the first push of a stick, and nothing tells a player who waits: after the first line alone for 8 s the mod
   says "El juego espera a que te muevas: mueve el stick izquierdo para empezar"; (b) the question asks plainly ("¿Quieres
   el tutorial del mod?…") right behind that objective (a visit without lines asks after a minute); (c) the man's page
   follows the game's "Habla con el exiliado" at once (`AfterGameLine`); (d) the game's order after the man is the weapon
   equipped (TutorialBlocker1 opens), the first drowned, then the first chest: the first-kill step now comes before the
   chests (enum order changed: 3 first kill, 4 chest, 5 barrier) and its pages wait for the start barrier open
   (`StartBarrierOpen`, 60 s at most); the barrier step counts only barriers past the start one; (e) a ground item says its
   name only (the tooltip's stats were read after it; `TargetDetails` removed).

### Live run of 2026-12-01 07:24-08:02 (tester, Witch tutoBrujaqzvn, the game's tutorials on) and its fixes

Reached the Miller (five deaths, best 29%); the passive point and the camp left to the owner. Findings and what was done:

1. **The question came on the minute's patience, before the objective** (a push while the character got up did not
   count), then again only on its 30 s timer: now asked again right behind the objective when it comes after a patience
   ask; the move hint repeats every 20 s while the game waits; the patience is 2 minutes.
2. **"Sigue caminando hasta oír una salida" nine times through three steps:** the start room has no radar exit (as found
   in stage A). The walk now asks for a wall and open floor only, twice each at most and only during step 1; a way out
   is named when heard; the walk ends at the first kill; "cruza una salida" dropped; the radar practice ends when its
   last page is said.
3. **The man's page had no side** (the poll that woke him ran for step 1): `TutorialWorld.ManSide`, whatever the step.
4. The gem chest has no page of its own: by design, one chest lesson.
5. **The barrier page came with no closed barrier ahead:** it waits for a closed barrier past the start one within 700
   units (`ClosedBarrierNear`), 60 s at most.
6. **The passive-tree page came mid-fight** (the step passes on a roll in the fight; the after-line rule's patience let
   it in): it now waits for the Miller dead and a game line after that, no patience.
7. **"…gema de habilidad [A]", "…abrir los menús. [View]" and "Presiona RT…" unread:** the game makes its lesson box
   anew and the mod looks for it every 0.4 s; what showed meanwhile went to another reader. The box found at a new
   address now has its texts read (`ScreenNarrator.LessonLayerFound`).
8. "0 de 4 a tiempo. Otra ronda en un momento" then no round (the Miller engaged): left as it is.
9. **The Miller's line waited 95 s beside him** (no calm with enemies near): said as soon as the reader is silent,
   and not cut by the enemies there (`TutorialLessons.SaysNearEnemies`).
10. **The wall-tones page held "Punto de control, A" 12 s:** shortened, and it now comes after the walk in step 1 or
    before the first kill's pages.
11. **The checkpoint tip read three times in two minutes:** a lesson that names no button (`LessonReminder.AsksAButton`)
    is said again during play only after 10 minutes; one that does, after 5 s as before.
12. "Guerrero esqueleto", "¡Abajo!": the minion and boss-mechanics features, by design. The drill's warnings are now in
    the log ("Tutorial: drill warning left/right"), so a tester can time the presses.

### Second live run of 2026-12-01 08:18-08:40 (tutoBrujawkxe, to the Miller) and its fixes

Confirmed: the move hint and its repeats, the question right behind the objective, the walk without "salida" requests,
the man's side, the enemy pages after the start barrier, the checkpoint tip once, the Miller's line beside him, the
fresh record of a remade character. Fixed after it:

1. **"…gema de habilidad [A]" and "…abrir los menús. [View]" still unread:** a text paired with its button glyph is a
   legend and was set aside before any reader saw it; in the game's lesson boxes it is now the lesson's text.
2. **The barrier step passed without its page:** TutorialBlocker2 opens the moment the sceptre is equipped. The step is
   now taught at the gem's barrier (TutorialBlocker3, closed until the skill is used): its page waits for that one near,
   its event is that one opening (`LateBarrierOpened`), and the start-room question still ends on any barrier opening.
3. **The drill waited for the Miller in sight and he cut it after two warnings:** it now runs anywhere calm once the
   gem's barrier opened (the checkpoint before the arena stood calm for minutes).
4. **The radar's first request had no side:** a wall 20 units past the closing distance is enough to point at (60 found
   none in the start room).
5. **"Oro." alone on opening the inventory:** with the gold counter not among the panel's texts, a lone unit word beside an
   amount of it is still the gold's header.
6. Left as they are: speech stopped when B closes a panel (the panel's own reading stops with it, a world line queued
   behind it too) and the map parts' "Completado… Falta…" during lessons (the owner keeps those).

### Third live run of 2026-12-01 08:47-09:11 (tutoBrujalvzg, to the Miller) and its fixes

Confirmed: the radar's first request with a side, the step passing when the gem's barrier opens, the drill starting in
calm ten seconds after it (round 2 passed, 3 of 4 "A tiempo"), no lone "Oro.", the Miller's line in sight of him.
Fixed after it:

1. **"…gema de habilidad [A]" and "…abrir los menús. [View]" still unread:** a box whose only line is paired with a
   button is taken for a hint bar (`ScreenWatcher`: every text a legend) and went to the hint-bar reader, which says
   nothing in play. The game's lesson boxes now never count as a hint bar.
2. **The barrier page came early, far from the gem's barrier** (the 60 s patience): it now waits for that barrier shut
   within the object sounds' range (`ObjectSounds.RangeWorld`, where its sound is heard), with no patience; a barrier
   never seen shut passes the step on being seen open.
3. **"¡Has recibido un punto de pasivas! Para abrir los menús., View":** a lesson line that goes on from its glyph is read
   button first, "View para abrir los menús".
4. Left as they are: "Se abrió el paso…" cut by the game's next lesson (lessons cut in); "Inflamabilidad" (the ignite
   buildup on the player, a status of the alerts feature).

### The owner's order of the combat lessons (2026-12-01, after the third run)

"El tutorial de esquiva no debería de venir antes de los primeros ahogados? junto con la explicación de tipos de
monstruos con sus respectivos sonidos, el crosshair y el sonido de que estamos en rango? luego sí al llegar cerca del
molinero, explicar lo de los ataques que no se pueden bloquear y separar la explicación de sonido de jefe para esa parte."
So step 3 is now the combat lesson, before the first drowned (once the start barrier opens): the enemy and the magic or
rare enemy's sounds, the crosshair, the reach ping, then the dodge warning, how to roll, and the drill. Step 4, the first
kill, has no pages. Step 7 at the Miller's approach (him in sight): the boss's sound, the unblockable attack's two
warnings (the mod's stabs and the game's own `game_unblockable`), then his line; the line alone may be said with enemies
near. The menu's dodge practice keeps the unblockable pages. Enum: 3 drill, 4 first kill, 5 chest, 6 barrier, 7 Miller
as before. The gold in the inventory is still said ("Inventario. 85.252 oro…"): only a lone "Oro." header was dropped.

### Fourth live run of 2026-12-01 09:28-09:46 (tutoBrujaxqmtd) and the owner's last asks

Confirmed: the combat lessons and the drill (4 of 4) between the start barrier and the first drowned, both lone-glyph
tips spoken ("A para recoger la gema de habilidad", "View para abrir los menús."), the barrier page before the gem
chest with the gem barrier shut ahead, the boss pages in order. Changed after it:

1. **The boss lessons at the arena's checkpoint** (the owner: not at the Miller's sight, he may attack): step 7's pages
   wait for the player within 300 units of the arena's plain `Checkpoint` (`ArenaCheckpointReached`).
2. **"¡Esquiva!" with the dodge warning** in the tutorial's Riverbank fights (the owner), at most every 1.5 s
   (`BossWatch.SayDodge`, `TutorialRules.SaysDodge`); the drill stays sound only.
3. **The man's page was replaced by "Hombre herido, A":** pages said right behind the game's line are now kept.
4. **"Oro." alone again:** the amount's unit came after a no-break space; any space now.
5. **The drill came back silently** after "Práctica detenida": "Sigue la práctica" first.
6. Not a fault of the mod: the inventory opened for the gem reads "Vacío, columna 10, fila 1" because the game's cursor
   starts there (the item's actions "Recoger, A. Tirar, Y…" show only once it reaches the gem at 1,1; all four runs).
   The owner left it as it is. The chest page is said again when an enemy cut it before its sound (the page is the sound).

### The owner's run of 2026-12-01 10:00-10:08 (fraiorin)

1. **"Camina a la derecha: hay una pared" was an exit.** The wall asked for now needs no exit (area transition) in its
   ray's quarter within 8 openings and no doorway on the two rays beside it (`Radar.WallAhead`, `Beside`).
2. **Pages with no message sound:** only a lesson's first page had it. Now any tutorial line after 12 s of none
   (`TutorialLessons.ChimeGapMs`), the walk's requests and hints included.
3. **The cursor waited behind the game's lesson box** ("Presiona X para equipar el objeto", 5 s of moves held while
   equipping): a move now cuts a lesson heard for 1.5 s (`SpeechFloor.LessonHeardMs`); the panel's first focus still waits.
4. **"Escudo agotado" / "Escudo 50" on equipping gear with energy shield:** a vitals warning now needs the value itself to
   fall (`VitalAlarm.Update(silent)`); a new maximum marks the thresholds silently.
5. **The chest's page never came** (the drowned stayed around it, calm never came; the chest opened 32 s after the kill):
   it is now "Ese sonido que oyes es un cofre, {side}…", said once the chest is within its sound's reach, enemies or
   not, with no preview (`ChestHerePage`, `TutorialWorld.TargetHeard`).
6. **"No pareció seguir" after the Miller:** the camp's step began in the Riverbank with nothing said, and its pages
   could have been said there. Now "Las últimas lecciones del mod, en el campamento…" as it begins, and its pages only
   in the camp. In the camp the owner opened the map 10 s in, before the pages' calm.
7. **The walk never named the way on** (second owner's run, 10:37): the wall left was right, then "suelo abierto que
   sigue, abajo" and nothing about the start room's way out to the right. The walk now asks for a way out last: "Camina
   {side}: hay una salida…" where the radar has a ray leading out (`Radar.ExitAhead`), else "El camino sigue {side}"
   toward the wounded man, and done. A kind asked twice and still unheard 25 s later is left to the ear (`RadarWalk.Expire`).

### The owner's third run of 2026-12-01 10:48-10:57 (friorin)

1. **"Camina a la izquierda: hay una pared" was a doorway again** (3 s later "Eso es una salida…, a la izquierda"): the
   doorway lay beside the ray's end, outside its lane. The wall asked for now needs the fan either side (±15°, ±25°,
   ±35°) to stop where a flat wall would, within half an opening (`Radar.SolidWall`). The start room is generated anew.
2. **The passive page said the right stick:** the tree moves node to node with the left stick (the right one pans).
3. **The combat lessons came amid the fights** (start barrier open 10:49:05, enemy page 10:49:08, the drill page only
   10:49:48 after kills) and **the barrier page at the third barrier, with no sound of a way opened.** New order:
   Move 1, WoundedMan 2, **Barrier 3** (lesson-only: the closed barrier's sound, then the opened way's `opened_way`
   sound, then how it opens; passes once said, `BarrierTaught`), **DodgeDrill 4** (opens with "Antes de seguir, quédate
   aquí un momento…"; both said right after the man, before the way on), FirstKill 5, Chest 6, MillerDodge 7 as before.

### The owner's fourth run of 2026-12-01 11:14-11:24 (fraierin)

1. **Slow transitions** (barrier lesson done 11:15:25, the combat lesson 11:15:48 behind "Ahogado, 3"; pages apart
   while drowned stood past the opened barrier): the lessons were held by any enemy within the item sounds' range
   (1300). Now only by one within 600 (`TutorialRules.EnemyNearWorld`, `FightWatch.ClosestEnemyWorld`); the drill's
   "Práctica detenida" follows the same rule.
2. **The boss lessons at the arena's checkpoint** now begin within 500 units of it (300 before).
3. **A level gained before the Miller** (11:19:35, monsters around the arena): the game said "¡Has recibido un punto de
   pasivas!" and the mod nothing until after the Miller. Now a level gained before the passive point's step brings its
   lesson at once (`PointGained`, a side lesson ahead of the step's); the step, when it comes, has no page left.

### The owner's fifth run of 2026-12-01 11:40 (the barrier page and the drill)

1. **The barrier page mixed with the quest update** (page 11:40:56.8, "Misión: Llegar a Sierraclara…" 0.3 s later, both
   4.5 s after the barrier opened as the bow was equipped): no page begins within 6 s of a barrier opening
   (`TutorialLessons.AfterBarrierMs`).
2. **No dodge drill in the tutorial** (the owner: "con poner el sonido y decir que sigamos avanzando ya basta"): step 4 is
   the combat lesson alone, ending "Este es el aviso para esquivar", how to roll, and "En las peleas del tutorial, el mod
   dirá además «¡Esquiva!» con él. Ya puedes seguir avanzando"; it passes once said. The drill stays in the mod menu's
   practice; the step's drill code (rounds, resume) is gone.

### The owner's ask of 2026-12-02: tap to go on, and the map glance

1. **"Se tarda mucho entre lección y lección… presiona x botón para continuar, como en el mod de PoE 1"**: the calm
   window between pages (1.5 s of quiet, a sound's length, patience) is gone for every page after a lesson's first.
   `TutorialService.NextPage` takes L3's tap in gameplay (`ModCommands.LessonNext`, before the scanner's own tap) while
   the lesson in hand has pages left: a page waiting for the tap, or a first page not yet said whose place is reached
   (`PlaceReady`). The page is said at once with `Keep(..., interrupt)`, its sound after it even with enemies near, and a
   tap during a page's words skips its sound. A page with more after it ends "Toca L3 para seguir" until the player has
   turned two pages in the session. The menu's practices page the same way. As in the PoE 1 mod (`AutoTutorial.cs`).
2. **The map glance with the scanner** (LT + R3): the camp's lesson is now `town_safe` ("las últimas herramientas"),
   `map_glance`, `scanner`, `guide`, `guide_try`. `miller_dodge` no longer says "el aviso que practicaste" (no drill in
   the tutorial since the fifth run).
3. **"Pared a la derecha, pero ahí había salida" again** (log 09:09:43: "Camina a la derecha: hay una pared", then at
   09:09:47 "Eso es una salida a otro espacio, a la derecha"): the radar's exit was a doorway (`PassageScan.Doorway`, found
   only on the centre ray), and a narrow gap just off the centre, between it and the fan's 15 degrees, passed every check
   of `WallAhead`; walking there the player drifted and the ray went through it. Now `WallAhead` also rejects a ray when
   `PassageScan.DoorwayBeside` finds a doorway on any parallel ray a cell apart, an opening either side over open ground
   and an opening past the wall (`Radar.DoorwayNearRay`, computed only when the tutorial asks). Test
   `WallAheadKeepsClearOfANarrowGapBeside`.
4. **The first barrier's sound waits for the lessons** (the owner: "callase el sonido de barrera abierta hasta terminar toda
   la explicación de barrera y enemigos, cuando dice lo de puedes seguir"): while the tutorial is at the Barrier or the
   DodgeDrill step, no opened way sounds (`TutorialService.QuietsOpenedWays` → `ObjectSounds.QuietOpenedWays`); the
   barrier page's own preview still plays. The step passes on "Ya puedes seguir avanzando" (or silently, by a later step's
   state), and the way sounds from then on: an opened way stays until walked to.
5. **The step-done sound on the man's talk** ("el sonido de completado no sale al interactuar con npc"): the arpeggio,
   without "Hecho", when the wounded man's, the chest's or the passive point's step passes by its own state or event and
   its lesson spoke (`TutorialLessons.DoneSound`, `TutorialGuide.DoneByOwn`).
6. **No L3 tap after all; a reminder instead** (the owner: "si hallamos alguna cosa que alerte al jugador: aún sigue sin
   completar, podríamos quitar lo de pulsar L3… al menos hasta la parte de los ahogados"): item 1's tap is gone (L3's tap
   is the scanner's again). A lesson's later pages follow 0.5 s after the reader and the last page's sound fall silent,
   no enemy near (`TutorialLessons.FollowMs`), instead of the calm window's 1.5 s quiet. A step's lesson under way whose
   player walks 300 units from where its last page was said gets the message sound and "Espera: quedan N páginas de esta
   lección. Quédate aquí para oírlas", between pages only, again every further 300 units and 8 s at most
   (`TutorialService.RemindIfLeaving`, `TutorialWorld.PlayerWorld`).
7. **The camp's lesson** (the owner: "que se apunte a renli… enseña el pitido… solo avance hacia la parte del escáner después
   que el usuario haya pulsado lt más stick derecho"): `town_safe`, `map_glance` (ends "Pruébalo ahora"), then the lesson
   waits for LT + R3 in the camp (`ModCommands.MapGlanced` → `TutorialService.MapGlanced`; "Prueba antes el mapa…" after
   30 s of no tutorial line, `TutorialLessons.MapTryAgainMs`), then `scanner`, `quest_sound` with the quest ring
   (`npc_quest`), `guide`, and `guide_try` naming Renly as the scanner names him (`TutorialWorld.RenlyPath`
   `Metadata/NPC/Four_Act1/Renly`, `EntityName`). The step passes when the guide is set on Renly (`GuideCounts`; on
   anything when he is not seen).
8. **The way into the camp** (the owner: "explicar brevemente que el sonido que se escucha al pasar la barrera es… una
   salida de transición hasta otro mapa… cuando Mortimer hace que podamos pasar"; then "tienes que atarlo a la apertura,
   después que sale el diálogo de please come inside"): log 10:21:40.977 "Barrier opened: …/EncampmentSpikeLadder", 10:21:52
   "Mortimer: ¡Bien hecho! Por favor, pasa." from the local chat, 10:21:54 A on `AreaTransition_Animate`. At the
   PassivePoint or Encampment step in the Riverbank the target is the nearest area exit (`ExitEntities.IsExit`). Tied
   first to the spiked ladder and Mortimer's line, then, at the owner's word ("cuando suene el sonido de salida, como
   hiciste con lo del cofre"), to the exit's own sound: `ObjectSounds.Sounded` → `TutorialService.ObjectSounded("exit")`,
   and within 6 s of it, the reader silent: "Ese sonido, {lado}, es una salida a otro mapa: por ella se llega al
   campamento" (`TeachCampWay`, `ExitSoundRecentMs`), once.
