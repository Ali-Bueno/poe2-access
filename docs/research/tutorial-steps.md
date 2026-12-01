# Tutorial steps from the world's state (Act 1 opening, 0.5.5f, 2026-11-30)

Research for [tutorial](../tutorial.md) section 8, items 1 (recognise each step without the objective box's text) and 4
(is there a calm spot at the Riverbank's start). Offline only: the game's bundles (dumped with `tools/research/gamedata/dumper`,
read with `dat.py` and the dat-schema `schema.min.json`), the repo's own evidence (STATUS "Derived facts", `docs/research`,
`dist/.../debug`), the plugin's code. Nothing was run in the game. Tags: CONFIRMED (read from the files or seen live in an
earlier session), LIKELY (follows from the files, unproven), UNKNOWN.

## 1. Areas

| Id | Name | WorldAreas row | Facts | Tag |
|---|---|---|---|---|
| `G1_1` | The Riverbank | 112 | level 1, no waypoint, `Connections` = [G1_town], `FlagOnEntered` = `Visited-G1_1` (flag 2889), boss = SwollenMillerBoss (MonsterVarieties 193), topologies `Riverbed_1..6` = graphs `intro_1..6.tgr` | CONFIRMED (WorldAreas.dat) |
| `G1_town` | Clearfell Encampment | 111 | town, waypoint, `FlagOnEntered` = `Visited-G1_town` (2890), `RequiredFlags` = `MillerDefeated` (2934) | CONFIRMED |
| `G1_2` | Clearfell | 113 | level 2, `ParentTown` = G1_town, needs `MillerDefeated` | CONFIRMED |

The area id is the WorldArea row id the plugin already reads (STATUS "Named places"). Steps 1-8 happen in `G1_1`, step 9 is
"area id = `G1_town`".

## 2. Layout of the Riverbank (what the files say)

The area is built from one of six graphs (`Riverbed_1..6`, picked per instance). In every graph the chain is fixed:
`entrance` (room `entrance_intro`) -> `tutorial1*` room -> `tutorial2*` room -> `arena_*` (Miller). Variants only change the
room kind (`tutorial1`/`tutorial1_river`; `tutorial2`/`_bridge`/`_creekbend`/`_river`/`_stream`; arena crossing/riverside,
fast/regular flow). Placed objects per room (the `.arm` files, `metadata/terrain/gallows/act1/1_1/rooms/`):

| Room | Tutorial objects | Tag |
|---|---|---|
| `entrance_intro` (15x15 tiles = 345x345 cells) | start points `default1` (146,169) / `default2` (159,168); `TutorialBlocker1` at the far corner (318,328); `VisitedQuestFlag` (sets `Visited-G1_1`) | CONFIRMED |
| `tutorial1`, `tutorial1_river` | `Metadata/Chests/GallowsTutorialChest1`, `TutorialBlocker2` | CONFIRMED |
| `tutorial2` and its four variants | `Metadata/Chests/GallowsTutorialChest2`, `checkpoint2` = `Metadata/MiscellaneousObjects/CheckpointTutorial`, `TutorialBlocker3` | CONFIRMED |
| `arena_*` (four) | `TutorialBlocker4` (three pieces), the boss point, `SwollenMiller/Objects/BossRoomMinimapIcon`, `checkpoint1` (plain `Checkpoint`), `NPC/DogTrader_` | CONFIRMED |

Not placed by any room file: the wounded man, the monsters and `TutorialArrow`; the server spawns them. So their positions
are UNKNOWN offline. `Metadata/Chests/TutorialSupportGemChest` (Chests.dat row 39, "Large Chest") is **not** in any Riverbank
room: the Riverbank's two "Large Chest" are `GallowsTutorialChest1/2` (rows 190/191, `InheritsFrom` the `1_1/Objects/TutorialChest1/2`).
The `docs/tutorial.md` section 3 name `TutorialSupportGemChest` should be `GallowsTutorialChest2` (STATUS: Chest2 opened live).

## 3. How the game drives its lessons (where the objective box comes from)

- The box's lines are **ClientStrings ids** (`Data/Balance/ClientStrings.dat`, column `Id`), the "...Directed" family:
  `TutorialExploreArea` 3031 "Find your way to safety", `TutorialTalkToFirstNPCDirected` 3136 "Talk to the wounded man",
  `TutorialWeaponNotPickedUpDirected` 3137, `TutorialPlayerHasNotAttackedDirected` 3138 "Attack the monster with {0}",
  `TutorialSkillGemNotPickedUpDirected` 3139 "{0} to open the Chest", `...SupportGemNotPickedUpDirected` 3140,
  `...UnsocketedSupportGemInInventoryDirected` 3142, `...SkillGemOnCursorDirected` 3143, `...SupportGemPlacementSuccessDirected` 3144,
  `...NoPassivePointsSelectedDirected` 3145, `...PassivePointsNotAllocatedDirected` 3146, `TutorialFirstOffhandOpenChestTutorial`
  7410 "Open the Large Chest to continue", the freeze lessons `TutorialDodgeRollTitle/Info` 7281/7282, `TutorialLowManaPaused`
  7309, `TutorialSkillPointGained` 7310, `TutorialGamepadPassivePointStartTitle` 7403, `TutorialCheckpoint*` 7311/7312 (CONFIRMED, table).
- **No Tutorial table holds the objective lessons.** `Tutorial.dat` (107 rows) is the F1 **Help panel** (rows 23+: `HelpPanelIntro`,
  `SkillGemBasics`, `SupportGemRequirements`, `PassiveTree`, `Flasks`, `Stash`... unlocked by `QuestFlags` = `Visited-G1_town` 2890 for
  the first six) plus a registry of "completed" flags in rows 0-18 and 77-106 (`QuestFlagComplete`). `MobileTutorial` and
  `AdvancedSkillsTutorial` are for mobile and the advanced skill videos. The trigger logic (which step shows which string) is server
  script, not data: UNKNOWN. `.ot` scripts of the Riverbank hold no lesson text either (checked: blockers, chest, NPC, arrow).
- **No stable id of the current lesson is known in client memory.** The mod reads the box's text from the UI element. A
  language-independent route that needs only data the game ships: **reverse-map the box's text to its ClientStrings `Id`** using the
  client's own `ClientStrings.dat` (the same table in the same language, so the text always matches; placeholders `{0}` and the
  `<normal>{{<n>{{{0}}}}}` markup become a regex). The plugin already ships ClientStrings columns (`tools/Poe2UiExtract/ClientStringColumns.cs`).
  LIKELY, not tried. Whether the box's UI element also keeps a dat key (as the world map's quest buttons do) is UNKNOWN: needs a live read.
- **Quest flags** are the real progress state: `QuestFlags.dat` (6647 rows, `Id`), set by the server. Read today: **no**. Neither
  `host/GameOffsets` nor the plugin reads the player's flag set (grep: only the per-entity `Targetable +0x56 MeetsQuestState` and the
  quest list below). Where the client keeps the set is UNKNOWN (live scan: the flags set by any new character are `Visited-G1_1` 2889,
  later `SamuelZombieAttackSeen` 2787, so a vector holding those row numbers is the target).
- **What the plugin reads of quests today** (CONFIRMED, code): the HUD tracker text (`QuestMatcher`, language-dependent text matched to
  `catalog/quest-goals.json`), and, **with the world map open**, the `quest_selector` buttons, each holding dat keys to its Quest row
  (+0x2C8) and the QuestStates row of its step (+0x2D8; empty when done) - language independent but only built while the map shows
  (`GameLayout.QuestList`, quest-goals.md). Entities: `Targetable +0x69` in play (STATUS).

### The quest `TheMiller` ("Reaching Clearfell", Quest.dat row 0) - states (QuestStates.dat, CONFIRMED)

| Order | Flags present | Flags missing | Tracker (en) |
|---|---|---|---|
| 6 | `SamuelDyingWords` 2801 | - | "The wounded man mentioned his chief Miller went to warn Clearfell..." |
| 5 | `MillerSeen` 2933 | - | "...Kill [the Bloated Miller]" |
| 4 | `MillerDefeated` 2934 | - | "Enter the logging encampment" |
| 3 | `MillerDefeated` | `CompletedPassivePointTutorial` 281, `CompletedAllTutorials` 368 | "You have slain the Bloated Miller and levelled up. Open the Passive Skill Screen..." |
| 2 | `MillerDefeated`, `Visited-G1_town` | - | "Talk to the Blacksmith" |
| 1 / 0 | `MillerRewardSeen` 2935 / `MillerRewardTaken` 2936 | - | reward |

(The active state is the one of lowest Order whose flags hold: quest-goals.md.) No state before order 6: the first steps live only
in the tutorial strings and flags below.

### Completion flags of the opening (Tutorial.dat `QuestFlagComplete` and the NPC script, CONFIRMED from the tables)

`Visited-G1_1` 2889 (entering) - `SamuelZombieAttackSeen` 2787 (set by the wounded man's dialogue option "Injured", script
`Call(StabSequence, triggerer)`, NPCTalk row 1571) - `CompletedFirstNPCTutorial` 2799 - `SamuelDyingWords` 2801 -
`CompletedFirstWeaponTutorial` 4529 / `CompletedFirstOffhandTutorial` 4554 - `FirstSkillGemTutorialStarted` 4556 - `PickedUpTutorialSkillGem` 4383
- `UsedTutorialActiveSkill` 4384 - `CompletedFirstSkillGemCraftedTutorial` 4555 - `CompletedGamepadAimTutorial` 4561 -
`FirstCheckpointTutorialReached` 4530 / `CompletedCheckpointTutorial` 4766 - `MillerSeen` 2933 - `CompletedDodgeRollTutorial` 4533 -
`MillerDefeated` 2934 - `CompletedPassivePointTutorial` 281 - `CompletedLifeFlaskTutorial` 22 - `CompletedManaFlaskTutorial` 220 -
`CompletedUncutGemTutorial` 4767. Which of them each Riverbank barrier waits for is not in the data.

## 4. Step by step (docs/tutorial.md section 3)

"Today" = readable by the plugin now. Offsets are the repo's (STATUS "Derived facts").

| # | Step | Language-independent signal | Tag |
|---|---|---|---|
| 1 | Move (Riverbank, new character) | Area id `G1_1`; entity `TutorialBlocker1` (`Metadata/Terrain/Gallows/Act1/1_1/Objects/TutorialBlocker1`, TriggerableBlockage `+0x30` = 1) still closed; character level 1. Flag `Visited-G1_1` is set at once so it says only "in the area". | area id CONFIRMED; blocker1 state LIKELY (same base `.ot` as 3 and 4, which were read live) |
| 2 | Talk to the wounded man | Entity path `Metadata/Terrain/Gallows/Act1/1_1/Objects/TutorialNPCZombie` (NPCs.dat row 657 "Wounded Man"; components NPC, InteractionAction, Targetable, StateMachine). The `.ot` StateMachine has shared states `disabled` (1 -> targetable off), `active` (0 -> 1 on the talk), `prox_trigger`. Current when Targetable `+0x69` = 1; done when `active` = 1 / the dialogue opened. The exact state-bit reads are not proven. Flags `SamuelZombieAttackSeen` 2787, `CompletedFirstNPCTutorial` 2799 mark it, unreadable today. | path CONFIRMED; state fields LIKELY (script text), live read needed |
| 3 | Large Chest | `Metadata/Chests/GallowsTutorialChest1` (room `tutorial1*`) and `...Chest2` (room `tutorial2*`, beside `CheckpointTutorial`). Opened = Chest `+0x168` 0 -> 1 (seen live on Chest2). Chest2 holds the gem (Exhumar, live 2026-10-24); Chest1's content is a server drop: UNKNOWN (the strings suggest the first weapon / offhand: `TutorialFirstOffhandOpenChestTutorial`). | paths CONFIRMED; `+0x168` CONFIRMED live (Chest2); Chest1 content UNKNOWN |
| 4 | Tutorial barriers | Four classes `TutorialBlocker1..4` (all extend `TutorialBlockerBase`: TriggerableBlockage `start_blocked`, Counter, Timer, ProximityTrigger radius 25, Transitionable). Blocked = `+0x30` (1 -> 0 seen live on 3 and 4). Order along the route: B1 (entrance room) < B2 (tutorial1) < B3 (tutorial2) < B4 (arena). B3 opens after the chest gem is socketed and cast (`UsedTutorialActiveSkill` 4384 / `CompletedFirstSkillGemCraftedTutorial` 4555 are the candidate flags), B4 after the passive point is applied (`CompletedPassivePointTutorial` 281). **Bonus:** each blocker, when the player is within 25 units, sets every `Metadata/MiscellaneousObjects/TutorialArrow` within 100 units to state `alert` = 1 (and 0 when it opens): the arrow is the game's own "go here" marker (StateMachine `deleted`/`alert`). Server-spawned, so its entity and state reads need a live check. | B3/B4 CONFIRMED live; B1/B2 LIKELY; arrow UNKNOWN until read |
| 5 | First zombies / first kill | Monster paths in `G1_1` (MonsterPacks 60-62, MonsterPackEntries 423-432): `Metadata/Monsters/Zombies/Lumberjack/LumberingDrowned{Unarmed,UnarmedPhysics,OneHandAxe,OneHandAxePhysics}` (packs `G1-lumberingdrownedsmall` 1-2, `...highrange` 2-5; weights 45/25/20/10) and `Metadata/Monsters/QuillCrab/QuillCrab` (91) / `QuillCrabBig` (9) (pack `G1-quillcrab`, 1-2, +1 Big, on `BlankGround_Flood`). First kill = the first of these with Life 0 / dead; XP flag none. | paths CONFIRMED (tables); "first" = plugin-side |
| 6 | Calm before the Miller | Area `G1_1`, player in the arena rooms or past `TutorialBlocker3`; Miller entity `Metadata/Monsters/SwollenMiller/SwollenMillerBoss` alive and not yet fighting; flag `MillerSeen` 2933 unreadable. The checkpoint seen live in the arena (`checkpoint1`) and `BossRoomMinimapIcon` mark the place. | LIKELY |
| 7 | Miller's dodge freeze | Lesson `TutorialDodgeRollTitle/Info` (7281/7282), registry row `DodgeRollTutorial` 86 -> flag `CompletedDodgeRollTutorial` 4533. The pause comes from the Miller's own script (`swollenmiller.ao` `tutorial_pause`, dodge-timing.md). Start: the Miller's attack animation/state at the pause (fields UNKNOWN); end: the character moves again after B. | flag CONFIRMED (data); readable signal UNKNOWN |
| 8 | Passive point freeze | Quest `TheMiller` order 3 (MillerDefeated present, `CompletedPassivePointTutorial` missing). Plugin signals today: Miller dead, `TutorialBlocker4` `+0x30` = 1 (arena), after the point the passive canvas gets a new state with the node (STATUS "Passive tree": `T+0x1A8`, node `+0x64C` = 1) and B4 opens. Best "done" signal: **B4 opened** (seen live). | CONFIRMED (B4 live; quest order data) |
| 9 | Clearfell Encampment | Area id `G1_town`; flag `Visited-G1_town` 2890. The game then unlocks its Help-panel pages (Tutorial.dat rows 23-26, 30, 31 require 2890). | CONFIRMED |

Answer to "is there a stable id of the objective box's lesson": **no known live field**; the nearest are (a) reverse text -> ClientStrings
`Id` with the client's own table, (b) the player's quest flags, which exist as stable ids (`QuestFlags.dat`) but whose in-memory
home is UNKNOWN, (c) entity states above. (c) is the only set already readable.

## 5. Item 4 - is there a calm spot before the first monsters?

- **No monster is placed by the room files.** The entrance room (`entrance_intro`, 345x345 cells) holds only the start points,
  `TutorialBlocker1` and the quest-flag marker. Monsters come from the server's packs (MonsterPacks 60-62) onto the ground; the
  graph tags `entrance` with `killzone=5` and the arena node with `killzone=0` (tag meaning not documented: LIKELY "no packs around
  the entrance", UNKNOWN for the unit). The nodes named `lumberjack` (`lumberjack_monster_spawner.arm`, ground `BlankGround_Flood`)
  are separate spawner rooms: 3 per graph, 2 in `intro_1`. Their centres from the `entrance` node's centre (graph units are cells,
  23 per tile): `intro_1` ~1120, `intro_2` ~960, `intro_3` ~870, `intro_4` ~610, `intro_6` ~740 cells, i.e. 6600-12000 world units
  (about 60-120 spoken steps of 100 units; 10.87 units per cell). **LIKELY**: the nearest zombies are at least ~600 cells (about
  60 steps) from the start room's centre, and the first room is empty of monsters. The wounded man's own spot is not in the
  files (server-spawned), probably near the start (the intro cutscene `RiverbankIntro` audio param is on his `.ot`).
- Distance to the first **barrier**: start points to `TutorialBlocker1`: hypot(318-152, 328-168) = ~230 cells = ~2500 world units
  (~25 steps). The player cannot go further until it opens, so the entrance room is a closed pocket: its whole route is the
  safe window for the radar lesson (step 1) until step 2 opens it. CONFIRMED geometry; "closed until step 2" LIKELY.
- No Riverbank entity dump exists in `dist/.../debug` (the 2026-10-24 test logs were not kept; only `tiles-G1_1-20261108-*` and
  `terrain-20261108-13*`), so no measured distance to the first monster: **UNKNOWN**. STATUS (minimap.md "Live (Riverbank checkpoint)")
  only says the client knew a checkpoint, a large chest and, after walking, monsters up to ~200 cells.

## 6. Still needs a live read (later, with the test character, no play-planning)

1. A fresh level-1 character: dump entities every few seconds from the start (the wounded man's component list and `StateMachine`
   state bits; `TutorialArrow` entities and their `alert`/`deleted` bits; `TutorialBlocker1/2` `+0x30`; first monster path and
   distance; the box's UI element for any dat key beside its text).
2. Find the player's quest-flag set in `ServerData`/area memory (scan for the row numbers 2889, then 2787, 2801, 2933, 2934).
3. Which flag opens `TutorialBlocker1` and `2`, and what `GallowsTutorialChest1` drops.
4. The pause's own state for step 7 (Miller animation `tutorial_pause`).

## Provenance

Dumped with `tools/research/gamedata/dumper` (`BIN=1 EXTS=.datc64` for `data/balance/{tutorial,queststates,quest,questflags,
worldareas,npcs,npctalk,clientstrings,chests,topologies,monsterpacks,monsterpackentries,monstervarieties}`; `.ot/.arm/.tgr` of
`metadata/terrain/gallows/act1/1_1/`, `metadata/miscellaneousobjects/{tutorialarrow,checkpointtutorial}`), read with `dat.py` and
`schema.min.json` (dat-schema latest). The dumps and the scratch lister of every bundled path were kept in the session's scratch only.
Row layouts: `Dat(name).ok()` true for all of them on 0.5.5f.

### Live read at the start of a new character (2026-11-30, tutoBrujapfcw, Witch level 1, The Riverbank)

Evidence: `docs/research/evidence/tutorial-start-2026-11-30/` (`entities-20261130-232955.txt` at arrival,
`entities-before-roll-233037.txt`, `entities-after-roll-233055.txt`, `ui-tree-InGameState-20261130-233005.txt`,
`speech-since-entering.txt`, `objective-box-screenshot.png`).

- Start cell **(308,1372)**; area level 1. The awake entity list holds **only three things**: the player, `TutorialNPCZombie` and
  `TutorialBlocker1`. No `TutorialArrow`, no `GallowsTutorialChest1/2`, no `TutorialBlocker2..4`, **no monster at all** in the
  awake set (CONFIRMED). The first monster is therefore farther than the dump's range; the nearest terrain feature of the
  later route (Lumbermill tiles) was ~1000 cells away: the start room is calm (item 4/5, now CONFIRMED for the start).
- `TutorialNPCZombie` ("Hombre herido", id 49): dx 114, dy -111 = **159 cells** from the start; hostile flag, **untargetable**;
  components Animated, BaseEvents, Functions, InteractionAction, NPC, Positioned, ProximityTrigger, Render, StateMachine,
  Targetable. StateMachine `states: disabled=1, active=0, prox_trigger=0` at arrival and still the same 90 s later, with the player
  at 141 cells. So step 2's "current" signal (disabled 1 -> 0 / targetable on) is NOT present while far: the man wakes only on the
  proximity trigger (not reached; not tested, by design). `disabled=1` + untargetable is the "not yet" state (CONFIRMED).
- `TutorialBlocker1` (id 23): dx 159, dy -172 = **234 cells**; components TriggerableBlockage, Transitionable, Counter,
  ProximityTrigger, Timer; `transition: 2 of 2`. The dump does not print the blockage's `+0x30` blocked bit (only the
  transitionable counters): still **needs a read** with a dedicated field (value 1 = closed expected). Distance matches the
  offline 230 cells.
- `TutorialArrow`: **not spawned** at 234 cells from blocker 1 (its proximity radius is 25), so the arrows are created only
  near a blocker or later (REFUTES "arrows exist from the start"; still UNKNOWN when they appear).
- Objective box: nothing shown on arrival; it opened about 88 s after entering (23:30:54, after the intro; the player had not
  moved yet apart from the dodge test) with "Encuentra un camino hacia un lugar seguro | stick izquierdo para moverte, stick derecho
  para apuntar" (Screen LayerOpened layer 13), spoken by the mod as "Encuentra un camino hacia un lugar seguro. Stick izquierdo
  para moverte, stick derecho para apuntar". The popup `skip_all_tutorials_message` ("Presiona Menú para saltar todos los
  tutoriales") exists in the HUD but was hidden (`vis=-`) and unspoken.
- Speech since entering: "Área: La orilla del río, nivel 1. Mapa variable. Borde izquierdo." then the tagline "Los ahogados
  observan entre las lodosas ramas.", then the objective line above. Possible gaps for rule 30: the character's own chat line
  "No me uniré a los muertos hoy." (on screen, from the Witch) was NOT spoken, and the hidden skip-tutorials prompt is not offered.
  Nothing spoken was wrong. `Maná, 64/64` appeared as a text layer, unspoken.

## 7. What opens each barrier, and the tutorial chests (offline, 2026-12-01)

Question: what opens `TutorialBlocker2` (the Riverbank's bridge barrier, still closed after the wand, `GallowsTutorialChest1`'s
Rattling Sceptre equipped and 7 kills), and what each tutorial chest holds. Method: every `.ot/.otc/.ao/.act/.ecf` under `metadata/`
(93,958 files), every `.arm/.tgr` under `metadata/` (16,273) and every `data/balance/*.datc64` (2,996 files, all languages) dumped
with `tools/research/gamedata/dumper` into the session scratch, then a byte search (UTF-8 and UTF-16) for `TutorialBlocker`,
`GallowsTutorialChest`, `TutorialSupportGemChest`, `TutorialChest1/2`, the tutorial quest-flag names and `Rattling Sceptre`.
Nothing was run in the game.

### 7.1 What opens the barriers: not in the shipped data

| Fact | Tag | Source |
|---|---|---|
| `TutorialBlocker1..4` `.ot` are empty subclasses (`extends TutorialBlockerBase`); all logic is in `TutorialBlockerBase.ot` | CONFIRMED | `metadata/terrain/gallows/act1/1_1/objects/tutorialblocker{1..4,base}.ot` |
| `TutorialBlockerBase`: `TriggerableBlockage { start_blocked = true; save_as_diff = true }`, `Transitionable {}`. Its **client** `Counter` / `Timer` / `ProximityTrigger` (radius 25, players) only play the force-wall animation and set `TutorialArrow` `alert` 1/0 within 100. `Transitionable.on_transition` / `create_transitioned` only call `DisableProximityTrigger()`. Nothing in the file sets a quest flag, counts kills, reads items or calls a transition: the open is a **server-side transition** of the Transitionable | CONFIRMED (file text) | `tutorialblockerbase.ot` |
| No other `.ot/.ao/.act`, no dat string and no `.arm` link names a blocker (the room placements carry no variables or links) | CONFIRMED (byte search of all of the above) | `metadata/`, `data/balance/` |
| The flags of the opening (`SamuelZombieAttackSeen` 2787, `CompletedFirstNPCTutorial` 2799, `SamuelDyingWords` 2801, `CompletedFirstWeaponTutorial` 4529, `CompletedFirstOffhandTutorial` 4554, `FirstSkillGemTutorialStarted` 4556, `PickedUpTutorialSkillGem` 4383, `UsedTutorialActiveSkill` 4384, `CompletedFirstSkillGemCraftedTutorial` 4555, `CompletedPassivePointTutorial` 281) appear **only** in `QuestFlags.dat` (names) and `Tutorial.dat` (`QuestFlagComplete`, rows 78, 79, 82, 89...). No table or script ties any of them to a blocker. The wounded man's dialogue (NPCTalk row 1571) only runs `Call(StabSequence, triggerer)` and sets 2787; `NPCTalkDialogueSteps` carry audio, not flags | CONFIRMED | `QuestFlags`, `Tutorial`, `NPCTalk`, `NPCTalkDialogueSteps`.dat |

So **which condition opens each barrier is UNKNOWN offline** (server script). The data does give an ordering that fits every barrier
seen so far:

| Barrier | Room (placement) | Opens when | Tag |
|---|---|---|---|
| `TutorialBlocker1` | `entrance_intro`, far corner | after the wounded man's talk (2787 `SamuelZombieAttackSeen`, or 2799 / 2801 later in the dialogue); seen open after the talk | LIKELY (live observation, no script) |
| `TutorialBlocker2` | `tutorial1`, `tutorial1_river` (the bridge) | end of the weapon + off-hand lessons (`CompletedFirstOffhandTutorial` 4554) is the best candidate: the room holds exactly that lesson's chest. NOT sufficient on the live run: wand held, sceptre picked up and equipped in the off hand, 7 kills (all at range), barrier still closed | UNKNOWN (candidate LIKELY; "sceptre equipped" alone refuted) |
| `TutorialBlocker3` | `tutorial2*`, beside `CheckpointTutorial` | after the gem lessons (socket and cast: 4384 / 4555) | opened live (CONFIRMED); the flag LIKELY |
| `TutorialBlocker4` | `arena_*` (three pieces) | after the passive point is applied (281) | opened live (CONFIRMED); the flag LIKELY |

"Each room holds one lesson and its barrier opens when that lesson completes" is LIKELY. Lesson order by flags and strings: man
-> weapon (3137, 4529) -> off-hand chest (7410, 7411, 7412, 4554) -> gem chest (3134-3144, 4556, 4383, 4384, 4555) -> checkpoint
(7311/7312, 4530, 4766) -> dodge (4533) -> passive (3145/3146, 281). What completes the off-hand lesson is not given; the strings
`TutorialFirstOffhandToSlot` 7411 ("Place the Item in the Offhand slot with {0}") and `TutorialFirstWeaponCloseInventory` 7283
("Press {0} or click Here to close your Inventory") hint that it may also need the **inventory closed** (the stage B log does not
show whether it was closed before the stop): LIKELY at best, unproven.

### 7.2 The tutorial chests

| Chest (Chests.dat row) | Where | Content | Tag |
|---|---|---|---|
| `Metadata/Chests/GallowsTutorialChest1` (190), "Large Chest", `InheritsFrom` `.../1_1/Objects/TutorialChest1` (extends `Metadata/Chests/Chest`, `StateMachine define_checkpoint_state = "open"`), AO `Chests/TutorialChest.ao` (model `TemplarChest03Tutorial`, sounds `.../G1_1/TutorialChests/`) | placed once in `tutorial1` and `tutorial1_river` | **Rattling Sceptre** (`Metadata/Items/Weapons/OneHandWeapons/Sceptres/FourSceptre1`, BaseItemTypes row 2217; grants Skeletal Warrior, Spirit 100), live 2026-12-01 | CONFIRMED (content live, placement from `.arm`); the row itself names no item |
| `Metadata/Chests/GallowsTutorialChest2` (191), identical definition (`TutorialChest2`) | placed once in `tutorial2` and its four variants, beside `checkpoint2` | the tutorial **skill gem** (Exhumar, seen live 2026-10-24); the "gem chest" | CONFIRMED (earlier live read, room from `.arm`) |
| `Metadata/Chests/TutorialSupportGemChest` (39), "Large Chest", `InheritsFrom` `Metadata/Chests/Chest`, same AO | **placed in no `.arm`** (all 16,273 searched), named by no script, table or `.ot`; its `.ot` is an empty `extends Chest`. Not spawned by any visible data | not used in G1_1 | CONFIRMED (not placed); "unused leftover" LIKELY (a server script could still spawn it) |

No chest row, `.ot` or table lists the loot: Chests.dat `BaseItemTypesKey`, `ModsKeys`, `TagsKeys` are empty on rows 39/190/191; the
drop is server script. The rows differ only by `Id`/`InheritsFrom` and column `unk38_14E` (1 on 190/191, 0 on 39).

Lesson strings (ClientStrings, the "Directed" family of section 3):

| Id | Text | Belongs to | Tag |
|---|---|---|---|
| `TutorialFirstOffhandOpenChestTutorial` 7410 | "Open the Large Chest to continue." | the **off-hand** lesson (4554, row `FirstOffhandTutorial`; with 7411 "Place the Item in the Offhand slot", 7412 "Pick up the Item") = `GallowsTutorialChest1` (sceptre) | LIKELY (names + live content) |
| `TutorialSkillGemNotPickedUpDirected` 3139 | "{0} to open the Chest" | the **skill-gem** lesson (4556 `FirstSkillGemTutorialStarted`) = `GallowsTutorialChest2` | LIKELY |
| `TutorialSupportGemNotPickedUpDirected` 3140 | "Pick up the Skill Gem and open your Inventory" | the same gem lesson once the chest is open (the "Support" in the id is a leftover; same run as 3134 socket, 3135 bind, 3141 "Open the chest with {0}", 3142 hold on cursor, 3143 matching socket, 3144 close inventory) | LIKELY |

### 7.3 For the mod (step 3 chest, step 4 barrier)

- **Step 3 (chest):** two Large Chests come in order, `GallowsTutorialChest1` (room `tutorial1*`, off-hand sceptre) then
  `GallowsTutorialChest2` (room `tutorial2*`, past barrier 2, the gem). Match the path prefix `Metadata/Chests/GallowsTutorialChest`,
  opened = `open` state / Chest `+0x168` 0 -> 1, the target is the nearest unopened one. Never wait for `TutorialSupportGemChest`.
  `docs/tutorial.md` should say the first Large Chest holds the sceptre (off hand) and the gem is in Chest2 after barrier 2.
- **Step 4 (barrier):** take the signal from the blocker entity itself (closed `+0x30` = 1, open 0), not from a predicted flag.
  The box text ("Llegar a Sierraclara") does not change while it is closed, so say only what is true ("the barrier is closed")
  and, as a help, the LIKELY unblock (sceptre in the off-hand slot, inventory closed), marked as a guess. If it stays closed with
  both done, that is the data point for section 6 item 3: read B2's `+0x30` and the transition right after each action.

### 7.4 Live (2026-12-01, stage C): TutorialBlocker2 open on arrival

After stage B's actions (Rattling Sceptre in the off hand, inventory closed, 7 kills, quit by the menu) a **new instance** of the Riverbank had `TutorialBlocker2` open: the Witch walked through it at (456,793) -> (480,764) with nothing asked by the game (the objective stayed "Llegar a Sierraclara"). In the stage B instance, with the same actions done, it stayed closed. Best reading: the off-hand lesson's completion (4554) is applied to the barrier when the area is entered, not live; **the opening needs a re-entry** (LIKELY, one data point). `GallowsTutorialChest2` (gem Exhumar) lay beyond; `TutorialBlocker3` was crossed (rolled over) with no lesson text, `TutorialBlocker4` stands at the Miller (435 life), closed.

### 7.5 Live (2026-12-01, stage C): no dodge freeze at the Miller

The fight with the Miller showed no `TutorialDodgeRollTitle/Info` lesson and froze nothing. LIKELY the game skips its dodge lesson
for a character that has already rolled (this one had rolled many times in the drill and before; the flag
`CompletedDodgeRollTutorial` 4533 may be set by any roll); UNVERIFIED, one data point. The mod's step 7 no longer waits for that
freeze (docs/tutorial.md §9, stage C fixes).
