# 1.0.0 (Full Release) against the plugin: preparation (2026-12-07)

The owner, on the day the notes came out: "destrincha hasta no más poder el parche y mira qué es lo que puede afectar el mod,
qué podemos ir preparando y cómo prepararse para parchear con la pre-descarga del viernes; quiero que el mod esté impecable
para la 1.0". What the 1.0.0 notes change, where the plugin depends on it, and what to do in the window the patch gives. The
day's steps are in [patch day](../patch-day.md#the-10-window-2026-12-11).

## Sources
- **Patch notes:** "Content Update 1.0.0 — Path of Exile 2: Full Release", Stacey_GGG, 2026-12-08 01:14 UTC, about 37,700
  words. From 1.0 on, PoE2's notes are posted on the new forum on `pathofexile2.com`, not on the old forum 2212 (its thread
  4023062 only links there). The new forum is a JavaScript app: curl gets an empty page, but its data comes as JSON from
  `https://pathofexile2.com/internal-api/community/posts/<id>` (the notes are post 683; `content` is a ProseMirror tree of
  headings, paragraphs and bullet lists). Read with curl and a small converter, so the whole text was read, not a summary.
  `pathofexile2.com/news/683` is the same post. GGG edits it in place: on 2026-12-08 it gained an "Updated Patch Notes"
  section (four uniques renamed before release, two more renamed or reworked, Herald of the Dreamer for the Acolyte of
  Chayula, Arc and Snap for the Gemling, Contagion's wording, Supercharged Slam's stages): nothing the plugin depends on.
  Read it again on Friday for later updates.
- **Times:** GGG's "1.0 Full Release FAQ", Steam news of 2694490, 2026-12-07
  (`store.steampowered.com/news/app/2694490/view/698783137904199598`).
- **Passive tree data:** `github.com/grindinggear/poe2-skilltree-export`. The notes say the tree JSON comes "shortly before
  release"; the repo's last tag was 0.5.5, and it has posted "preview" commits before past launches. The plugin does not need it
  (the tree comes from the game's files in every language), but it is an independent check of the `passive-tree` step:
  `tools/research/tree/compare_tree.py` compares the two. On 0.5.5 (GGG's data.json against today's catalog) they agree on
  all 5,152 nodes, their Ids, kinds, English names, links and class starts; GGG blanks the nodes of ascendancies not out yet
  (Templar, Marauder, Duelist, Shadow, Druid3, Ranger2: 17 each), so in 1.0 Duelist's and Shadow's become comparable.
  The export marks the multiple-choice nodes that 1.0 turns from radial to a list: in 0.5.5 five, all in ascendancies
  (Implanted Gems, Gemling Legionnaire; Lucid Dreaming, Acolyte of Chayula; Projectile Proximity Specialisation, Deadeye;
  Brew Concoction and Path Seeker, Pathfinder) with 15 options. Not yet done: telling the owner that a Build Planner file
  made for 0.5 names nodes 1.0 removed (the `.build` files name PassiveSkills Ids; the two exports' Ids give the list).
- Not readable: `pathofexile2.com/fullrelease` and its pages (a JavaScript app whose text is not in the content API),
  poe2wiki (it blocks automated fetches), SteamDB (403). No list of the Act 5-6 area names exists outside the game's files.

## GGG's tree and item filter post (read 2026-12-11, before the patch)
**The tree:** the export's commit "1.0.0 preview" (2026-12-11 00:09 UTC) against its 0.5.5h one. 5,592 nodes (5,152 before):
587 added, 147 removed, no graph id given to another PassiveSkills Id, 437 nodes renamed in place. Still twelve classes on
six starts, none moved. 67 jewel sockets (19 before; the old 19 stay sockets), keystones + Indomitable Will, Trarthan
Ingenuity, Withering Disintegration, Emergency Aid, Arcane Archery and Embrace the Night, - Dance with Death. Ascendancies
out: Master at Arms, Knight, Assassin, Infiltrator; blank still: Templar, Marauder, Druid3, Ranger2, Duelist3, Shadow3.
What to check the `passive-tree` step for: 67 jewel sockets, each with a PassiveJewelSlots row (the table's order may have
changed: its known row is jewel_slot1961), and the choices. The export drops its `edges` list and gives a choice as one
node with `isMultipleChoiceVariant` and `variantEffects` (15 nodes: Implanted Gems, Lead the Crusade, Bannerlord, Infernal
Covenant, Lessons in War, Defensive Styles, Formative Years, The Grand Heist, Target: Cadigan's Forge, Into the Shadows,
Projectile Proximity Specialisation, Brew Concoction, Path Seeker, Threads of Chaos, Lucid Dreaming), no longer a parent
with a node per option; only Duelist's Traditions of Combat keeps that form. These 15 are the list screens to try live.

**The item filter post** (`pathofexile2.com/internal-api/community/posts/1420`, "Full Release Item Filter Information"):
the Shield class becomes Tower Shields, Crest Shields and Targes (display names; the Ids are not given); swords, daggers
and traps become obtainable; new classes named there are Augment, Pinnacle Keys and Coin (Prospero's Coin); about 60
renames, most of them support gems that lose or gain a tier ("Brutality III" → "Pure Brutality"), so a build plan of 0.5
names gems and bases that 1.0 calls otherwise. Fixed for it: the `item-bases` step
named Shield alone and would have dropped 151 shields without failing (the count stays over its quarter).

## The announcements around the notes (read 2026-12-08)
The notes are not all GGG said about 1.0. Also read: the Early Access announcements forum
(`pathofexile.com/forum/view-forum/2211`: threads 4021629 Death Recap, 4022238 hotswapping and pause, 4022317 Mac client,
4022314 couch co-op, 4019737 ExileCon panels), the press release (`view-forum/poe2-press`, 4013917), the new site's news
(`pathofexile2.com/internal-api/news`: only the FAQ and the forum's move) and the Full Release pages, whose text is in the
site's translation files: `internal-api/content/league-announcement?lang=en_US` names each page's bundle and its
`es_ES.<hash>.json`, whose `translations[""]` keys are the English text (`msgid`) and whose values the Spanish. Not done: the
videos (the Death Recap, hotswap, pause and ExileCon panels are on YouTube, mostly without narration that says the layout).

What they add for the mod:
- **Hotswapping:** "the game's interface automatically adapting to your preferred input as you play", and a mouse usable on
  controller panels. The mod reads the controller UI and its keys are keyboard keys (F6, F7, F8, Ctrl), as are the screen
  reader's own: if any key press turns the game's UI to the keyboard one, the mod loses the screens it reads. **First live
  check on Friday:** press the mod's keys and NVDA's in town, then open the inventory and the passive tree: is the UI still
  the controller one? If not: find the game's option for it (the new ClientStrings will name it), set and say it in
  the README, controls and the mod's first-start line, and consider announcing the UI kind when it changes. Measured on 0.5.5 (2026-12-08): at the login screen a key sent by `desktop.py key enter` already switched the game to keyboard input (log: "Método de entrada configurado para Haz clic para moverte | Control desconectado"); the unattended tests must drive with the pad only, and use a key only as the check itself.
- **Active pause:** Escape (Start on a pad) pauses and the inventory, character, skills and buff tooltips open while
  paused. The cues already go quiet in pausing menus (CLAUDE.md §9); check they come back on unpause.
- **Death Recap:** each damage type taken with the share mitigated. A text panel: read it in order, type, amount, mitigated.
- **Shadow:** Stealth (monsters cannot see the player until close; kills reset its cooldown), Darkness (a resource), Shades
  (copies of the player that distract and repeat its attacks: the scanner and the enemy cues must not take them for
  monsters), traps thrown in stealth that go off in order. Worth saying: entering and leaving Stealth.
- **Duelist:** Stances: Sand (entered by stunning), Blood (by parrying), Ready (empowers sword skills). Worth saying: the
  stance changes. The Knight's Squire (an equipped companion), War Banners, a Mounted Charge; Master-at-Arms later.
- **Other classes:** the Acolyte of Chayula's companion clone, the Infernalist's demon and up to three Infernal Hounds,
  the Mercenary's background reload.
- **Conquerors of Wraeclast:** over 20 missions in the campaign (defend villages, assault forts, break gates; "position
  your troops"), 23 campaign battles, 70+ points of interest, a stronghold with 20+ buildings per faction (barracks,
  taverns, archery ranges), up to three commanders sent to the Atlas with troops, Waystones or Tablets (Towers too), the
  Sanguar storyline and the Blood Lord (Severa), Reforging with fractured modifiers, 100+ castles in the faction war.
- **Engine:** "up to 25% additional CPU performance, reduced memory usage": expect more structs moved than in a usual
  patch, so more of the live part (section 3 of patch day) than the exe checks can foresee.

## 1.0 content already in the 0.5.5 files (measured 2026-12-08)
GGG shipped part of Acts 5 and 6 early, but not the maps. Measured in the snapshot of build 26744644 (English tables):
- **In the tables:** `Topologies` names the acts' graphs (`metadata/terrain/gallows/act5/5_town`..`5_16`: slumsharbour,
  oriathslums, cistern/icecistern, pleasureden, plaza_01..06, gladiator_arena, temples, blighted graveyard and crypt, gardens,
  estates, dominus_estate, tunnels, cradle, procession, domes, oriath_square; `act6/6_town`..`6_6_2`: pathofexile,
  trialofworship, aggorat, jadepalace, countess, bellyofthebeast, nexusofthebeast). `Quest` has 52 `act5*` quests and
  `QuestStates` their English texts; `NPCs` 22 `four_act5` NPCs (Cedrus, Tibbs, Tullina, Doryani, the Countess, Lily Roth)
  and `NPCTextAudio` their lines; `GrantedEffects`/`MonsterTypes` the bosses' skills and types (midwife, harbour boss,
  Twilight Order high priest, graveyard knight, Queen of Filth, worm and rat kings, Phanos/fallen gods), about 2,000 boss
  effect files under `monsters_effects/act5_four`; `Characters` and `Ascendancy` the Duelist and Shadow with three
  ascendancies each.
- **Not yet:** no Act 5-6 `WorldAreas` row, no graph (`.dgr`/`.tgr`) or room (`.arm`) of those acts, most of the bosses'
  `MonsterVarieties` rows, the NPCs' object files, and nothing at all of the league (Varek, Sanguar, Severa, Death Recap,
  hotswap: no ClientStrings or NPCTextAudio line).
- **Already used by 0.5 and not new:** `metadata/terrain/oriath/procession` (the endgame map Mezzanine), the `act5/theopolis`
  doodads (hideouts), `art/models/terrain/act5` and `metadata/terrain/theopolis` (PoE1's Act 5).
So the area, room and boss names the mod speaks come only with 1.0's files; what the data steps make from tables (quest
goals, boss mechanics, telegraphs) will pick them up by itself on Friday, and what the mod names by hand (map hints,
landmarks: `map-hints.json`, `landmarks.json`) has to be written for the new areas after the snapshot, from the rooms.

## What the 1.0 files changed for the data steps (2026-12-11, build 27308842)
Steam's 1.0 (108.6 GB) was on disk at 06:34 local. Eight data steps failed on it; all are fixed and exit 0:

| Step | What 1.0 changed | Now |
|---|---|---|
| hit times, cull skills, boss mechanics | `monster_projectile_variation` left the stat sets for a column of GrantedEffects (+0x9C) | `ProjectileColumns.SkillVariation`; the boss step fails instead of writing a catalog without its census |
| shrines, spectres | rows grew at their end (0x12A, 0x416) | a least row size, not an exact one |
| map mod texts, mod stats | Stats keys moved; six new text handlers | read from the file; the handlers known |
| game names | `DevourerBossDuoTail` removed | out of the list |
| sounds | the `Breakables` bank removed | `G4_2_2_StatueBreak` in its place (`SoundExtractor`); the owner heard it beside four others and kept it (2026-12-11) |

The passive tree read from the files equals GGG's export of 1.0 (5,592 of 5,592 nodes). Of the 494 new BuffDefinitions two
read as ailments of the player and are none (`shrine_vampire_bleed`, `weapon_drenched_in_poison`): `StatusAilments.NotTheState`.
Seven new shrines, Romira's, are said by the game's name with what they do. The unavoidable mark of skills is gone
([boss mechanics](boss-mechanics.md)). A shipped catalog made by a start step is now the 1.0 one, so a first start whose
step fails still has 1.0's names.

## The window
| When (UTC) | The owner's time (UTC-3) | What |
|---|---|---|
| Fri 2026-12-11 07:00 | Fri 04:00 | Realms close. Steam and the standalone client get the patch ("pre-download": the FAQ's only one, there is no earlier Steam pre-load). GGG gave no size for an update; outlets say 35-40 GB, and the full game is about 150 GB. |
| Fri 07:00-19:00 | 04:00-16:00 | The 1.0 files are on disk and the game cannot be played: everything the mod reads from the files can be done and fixed. |
| Fri 19:00 | 16:00 | Servers open: live checks (memory, UI) become possible. |

What the window does not give: memory. Struct offsets, UI element offsets and the UI tree are judged only by a running game
past login. The exe's code catalog (`code-fields.txt`, `semantic-fields.txt`, static patterns, `exe-names.txt`) is read from
the exe on disk, so most of the memory layout is still checked in the window; the struct sweep and `layout` wait for 19:00.

## What the mod does by itself
- **Catalogs:** every data step reruns on a changed install (`Poe2Access.exe data <game folder>` runs them without the game;
  a start runs them after the game is up). New areas get their place banners, new monsters their dodge data and telegraphs, new
  buffs their names, new items their bases and mod texts, all in each game language. Columns that moved are searched for.
- **Game news:** on the first attach, `config/game-news.txt` lists every new key (areas, monsters, skills, buffs, map icons,
  screens, `maphints`) with what the mod will make of it. In 1.0 this will be long (24 areas, 18 bosses, 20+ champion rares,
  two classes, 120+ item bases, a league).
- **Things removed:** a rule whose name is gone from the game's files logs `game names failed … gone` and stays silent.

## Impact, by area
"Breaks": something said today stops or goes wrong. "Unread": new content a sighted player sees and the mod does not yet
tell. "Fine": handled by the generic pipeline or by the catalogs.

### Campaign
| Change | Where the plugin depends on it | Impact | Prepare |
|---|---|---|---|
| Acts 5 and 6: 24 areas, 18 unique bosses, 20+ champion rares | banners (`rooms` step, automatic); `catalog/map-hints.json`; boss mechanics and hit times (data steps); `MapContentIcons.cs:25`, `UiSemantics.WorldMapPins.cs:300` (world-map pin art by act) | unread: map cues, pins | in the window: `game-news.txt` → `tools/research/topology/cues.py` on each new area ([map hints, patch day](map-hints.md#patch-day)); check the new bosses' skills in `boss-mechanics` and `hit-times` (rule 26: from the files, before the owner meets them); world-map pins for Acts 5-6 |
| Interludes removed; quests Recruit the Ezomytes/Maraketh/Vaal, Clearing the Way, Howling Winds, Siege of Oriath disabled; characters inside moved to Kingsmarch | `Cinematics.cs:15,24` and `Announcements.Cinematics.cs:45-51` (`G_Endgame_Town` → `Interlude_Endgame_Transition`); `UiSemantics.QuestMarks.cs:204` (the quest list's shape: four, separator, five); `quest-goals.json` (rebuilt) | breaks quietly: dead cinematic key, a quest-list shape that may change | the window: is the cinematic key still in the files; after 19:00, the quest panel read live |
| Seven Pillars bonus removed from existing characters (Qimah) | map hints for Qimah's pillars | fine (the area may move; the hint goes with its key) | the `game names failed` line names any row lost |
| Finding the Forge starts from Renly after healing the Hooded One; Una summonable into the Grim Tangle earlier | `Announcements.Tutorial.cs:149` (the guide goes to Renly) | fine | the tutorial's Riverbank steps are before both |
| Campaign experience adjusted | `ExperienceExtractor.cs:13` (known rows 1 → 525 and 99 → 4250334444) | probably fine: the notes change what monsters give, not the level table | if the step says so, read the table and update the rows |
| The Bloated Miller's melee could not be blocked (fixed) | hit-times verdicts per skill, from the files | fine: the regenerated verdict follows | check his skills' `noblock` in the new `hit-times` |

### Conquerors of Wraeclast (the league)
All unread, and the largest piece of new work: supply caches guarded in every campaign area (bring them to Varric), 70+ points
of interest (recruit troops, missions), troop placement before a battle, pushing into the enemy's back line, a stronghold with
one of three factions, castles with treasury rooms, a new crafting material (fractured modifiers), commanders who clear maps
in real time with troops and Waystones, and a global faction war over 100+ castles. The notes and press give no screens.
Prepare: in the window, `game-news.txt` names the league's monsters, objects, icons and UI files; sort them into what the
scanner and the map cues can name at once (caches, points of interest, castle doors) and what needs new readers (army
placement, the faction map, commanders). After 19:00, dump each screen (`dump`) before designing anything.

### UI
| Change | Where | Impact | Prepare |
|---|---|---|---|
| Ascendancy multi-choice nodes shown as a list, not radial; existing characters must reselect | no reader of the radial form exists; the passive tree reader is generic | probably fine, unheard; it is the first thing an existing character meets | live: the ascendancy tree of a character with such a node (dump) |
| Free passive tree refund for every character; 63 jewel sockets moved off the highways; `/reclaimjewels`; new keystones | `passive-tree` step (from the files), `PassiveMap`, `BuildPlanFolder` | fine if the step passes; build plans made for 0.5 name nodes that may be gone | the step's counts; a saved plan reopened; the tree's JSON from GGG if it appears |
| Core Atlas tree recreated (75 points, multi-choice nodes) | `EndgameCatalog.cs:31,35` (`AtlasGenericStart` as the tree's root and the refuge), `UiSemantics.Endgame.cs:60,649`, `UiSemantics.AtlasTree.cs`, `UiSemantics.AtlasOrientation.cs:47` (`LandmarkPins` includes Kingsmarch) | may break: the refuge/root mapping hangs on one row | window: `AtlasGenericStart` is still the root and the refuge (files, 2026-12-11); the map's names and its second layout fixed the same day (STATUS) |
| Challenges panel's controller UI updated | `GameLayout.cs:947` `ChallengeGoalName = "achivement_item_layout"` (`exe-names.txt:50`), the check mark as child 1 | may break | window: `Check-GameExe.ps1` says `GONE` if the name went; after 19:00, `dump` of the panel |
| Death Recap screen | none | unread, and important: why the character died | after 19:00 on a death (never by scripted fights, rule 25): dump; until then the generic tree-walk reads what it can |
| Inventory, character and skills openable while paused; buffs hoverable while paused; pause menu minimisable | pause-state handling of the narrator | unread; check the pause still silences cues (§9) | live |
| Switching between keyboard and controller UI in game; mouse on controller panels | the mod is controller-only | a player who switches to the keyboard UI loses the controller screens the mod reads | say it in the README and controls; consider a line when the UI kind changes |
| Options: four toggles removed (Camera Rotation Effects, Skill Panel Effect Notifications, Show Flask Buffs, Runic Ward Screenspace Effects); keyboard options hidden on controller; new: split Life orb, English item names, character preview, Horde minion HUD, compact party HUD, Pin Popups bind | rows read generically (`FocusTracker.cs:53`) | fine | spot-check |
| Waystone popup shows the area's monster level; support gem popup reworked; support-granted skills selectable in the skill panel; Market search box focused on open | tooltips read generically; the Market's text box | fine, probably; the Market's focused box should be said | live |
| English item names when playing in another language | item names come from the files per language | fine | check the item name trust (`ItemNameTrust`) does not call a mismatch when the option is on |
| Quest Indicator minimap icon updated; mirages lose icons; the Immured Fury gets one | `MinimapIconIds.cs`, `MinimapMarks.cs`; icons by key in the catalogs | unread for new keys | `game-news` icon list |
| Reforging Bench renamed Forgemaster's Bench | `Announcements.Settings.cs:239` ("Reforging Bench"/"Mesa de reforja", the minimap kind's own label) | the setting's label is stale | rename when the game's Spanish name is read from the 1.0 files (ClientStrings) |
| Turkish added | `Localization.cs:15` (the mod's own phrases come in 8 languages) | the mod speaks English to a Turkish client | nothing for day one |

### Mechanics
| Change | Where | Impact | Prepare |
|---|---|---|---|
| Up to 6 charm slots | `FlaskWatch.cs:46` reads the belt by its own `TotalBoxes` | fine, unheard | live: the belt readout with more charms |
| Trial of the Sekhemas: damage to Ward costs Honour | `TrialHud.cs:19-33`, `ScreenNarrator.TrialCounters.cs` (honour from the HUD's text) | fine, but losses come more often: check it is not spoken too much | the owner's next Trial |
| Rite of Passage spirit buffs reworked (Owl, Serpent, Primate, Bear, Boar, Ox, Wolf, Stag, Cat) | buff names from the files | fine | none |
| Volatility removed; Corrupted Blood reworked; new Decay, Necrotic Poison, Opening Blows | buff rules by id | a rule naming Volatility goes silent (logged) | window: `game names failed` list; new debuffs worth a rule (Corrupted Blood: life loss doubled) |
| Shadow's player traps (Cluster, Fire, Freezing, Poison… Trap) and the player Hazard rework | `TrialTraps.cs:27`, `TrapWatch.cs:92-109`, `HazardZoneWatch.Traps.cs:57-66`, `EntityCatalog.Classify.cs:83,275` match Trial paths (`…/MarakethSanctumTrial/Hazards/…`) | probably fine | window: the player trap objects' paths do not fall under those patterns |
| Maps that can now be failed (Jade Isles, Sacred Reservoir, Derelict Mansion, Sealed Vault, Patriarch/Matriarch Halls) | Atlas "Fallido" from the node's state bits | fine | none |
| Volatility support gems deleted on login; Vision Runes and four Ritual omens no longer obtainable; Rune of Acrobatics → Rune of Liberation; Soul Core of Vizoma; 120+ bases with swords, daggers and traps | `ItemBaseColumns.Equippable` (`ItemBaseColumns.cs:36`) already lists Dagger, One/Two Hand Sword and TrapTool | fine if the trap class is `TrapTool` | window: `dat-kinds ItemClasses` for a new class; `item-bases` count |
| Abyss boss's "continue" buttons, Kingsmarch quick-travel after the Aberration, Atziri's Temple doors, Expedition burrowers without collision | league readers | unread or fine | the generic UI reads buttons |
| Controller targeting: Cast on Self uses facing; "further adjusted targeting options" | the mod tells directions, it does not aim | fine | none |

### Known rows a rebalance can break
The data steps judge columns by known rows ([patch day](../patch-day.md#still-judged-by-less-than-a-known-row)). 1.0 changes
cooldowns, skill movement and many monster skills, so the likeliest to fail loudly are the telegraph sizes and the trigger
delay (`TelegraphColumns.cs:39-52`: `BalbalaAttack1TriggeredSlash1`, `BearerOfPenitenceSlam`, `DeliriumBeamMonsterGTGeneric`,
`GTAtziriStormCall`), `SpectreExtractor.Known`, `QuestGoalExtractor.KnownLinesHold` (if a known quest line was an Interlude's)
and `ItemSoundExtractor.Known`. Each failure names its table and row; fix the row only after reading the real value.

## Offsets read from the 1.0 exe, to confirm in play
Read by hand from build 27308842 with no rule to find them again; check each with the servers open and strike it out.

- Skills: skill bar binding index 0x370; stat list 0xF8.
- Passive tree: graph file 0x160, allocated list 0x1A8, attribute choices 0x1D8.
- World map and Atlas: hovered pin 0x378, current pin 0x358, point of interest 0x320, Atlas selected node 0x2E0.
- Panels: options section 0x368/0x370, selectable list 0x388, panel title 0x2E8, highlight list 0x398; tutorial and tip layers
  0xF50/0xF58 of the layer container; NPC quest marker 0x50; bookmark symbol 0x530; cosmetic art 0x2D0.
- Items: sockets 0x30/0x60, base name words 0x18, the position-modifier bit.
- Leagues: trial floor 0x3A0/0x1F8/0x2C8/0x2F0; essence monolith 0xC8.
- Challenges panel rebuilt (`challenge_card`, `challenge_title`); `ChallengeGoalName` has no successor in the exe.
- Videos: the element of [cinematics](cinematic-subtitles.md).
- No code of the 1.0 exe was found that proves these (review of 2026-12-11; the combo box's five, moved in the same pass, were
  wrong): the canvas state, the area row under the map, the partner's skill bar, the passive class index, the greyed Continue;
  the action's target and cell, the stat set, the area's hash, the camera matrix; the world data, the
  interface root and the mouse-over host of the in-game state. The placeholder text 0x8F8 is read right at login.
- Seen in play on 1.0 (the searches' own finds, then read where measured on the hotfix 27351993, 2026-12-13): the NPC quest
  marker is at 0x60 (two sessions found the "NPCQuestMarker" row there; 0x50 now holds another MiscAnimated row,
  "NonQuestMandatory" on the hideout's nine NPCs); the passive tree's edge list is at content +0x60, not +0x58 (the links read
  there agree with the game files' on 5,571 nodes). Both constants now say so (`GameLayout.NpcComponent.MarkerRowOffset`,
  `GameLayout.PassiveTree.EdgeListOffset`). The loading state holds, 0x240 to 0x3D0 past the area row (0xFB0), six rows of
  another table with the same Id-and-name shape: Stun, LightStun, HeavyStun, HeavyStunPlayer, Electrocute, Pinned. A search
  for a moved area row now takes only an Id of the game's WorldAreas (`AreaKind.LoadIds`, from `catalog/game-keys.txt`).
- Proved since, from the exe alone (`tools/exe_reader/reader.py`, build 27312575): Ward 0x338 and Divinity 0x388 (Life's
  constructor gives each vital its own stats, in the same pattern as 0.5.5's, after a new vital at 0x2E0), the local player 0x5E8
  and the server data 0x5C8 (`GetLocalPlayer` and `GetPlayers`).

## What can be done before Friday
- `Poe2Access.exe data <game folder>`: the data steps without the game, built for this window (2026-12-07). Ran on the current
  install: 38 steps in 81.5 s, none failed; a second run says "current" at once.
- Archive today's exe (Check-Patch does it per build id) so the 1.0 exe can be compared with it.
- `game-news` (test project command): the plugin's game news from a known key list and a fresh catalog folder, without
  the game; tested on a simulated patch (26 areas and 22 monsters removed from the known list came back as new, named).
- `tools/research/tree/compare_tree.py`: the passive tree step against GGG's export (above).
- Checked on 2026-12-08: `Check-Patch.ps1` passes on today's build (80 of 80 rules, 21 of 21 second opinion, nothing lost
  in either log), so a failure on Friday is the patch's; `Publish-Release.ps1 -DryRun` packages in 156 s; 138 GB free on
  D:; the PC never sleeps; Steam runs with the game set to keep itself updated (`AutoUpdateBehavior` 0). The data reader is
  LibGGPK3's LibBundle3 2.7.5 from NuGet, the newest (2026-03); if 1.0 changes the bundle container, the fix is a new
  release of `github.com/aianlinb/LibGGPK3`, then the package version in `tools/Poe2UiExtract/Poe2UiExtract.csproj`.
- A snapshot of every non-media file of 26744644 (2.1 GB, 196,412 files) and of every bundled path's size, kept beside
  the exe's copy, so on Friday `tools/research/gamedata/snapdiff.py` says exactly what 1.0 changed: files by kind, tables
  whose row size changed (columns moved), and the rows added, removed or reworded in every table by Id. ClientStrings
  gives the new screens' texts (the Death Recap, the league) before they can be opened. Tested on a simulated patch (a row
  added, removed and reworded in the Spanish ClientStrings; a table's row size changed); a self-diff finds nothing.
- `tools/research/gamedata/catalogdiff.py <old> <new> <report folder>` (6 s): what 1.0 changed in the ~40 catalogs after step 2 `data`, against the saved 0.5.5 ones (`builds\26744644\catalog`): per catalog records added, removed, changed; views for the passive and ascendancy tree, the Atlas tree, gems, monsters and bosses, areas (by `G5_`/`G6_`), items and UI; and `mod-references.txt`, the string literals of the plugin's and host's code that the old catalogs hold and the new ones do not (the list of what breaks). Tested on a simulated patch and on 0.5.5 against itself.
- The current files hold no Act 5-6 area (WorldAreas has G1-G4, the interludes P1-P3 and the endgame) and the Duelist's
  and Shadow's ascendancies only as blank nodes: the new content cannot be prepared before the 1.0 files.
- The repository's generated catalogs differ from a fresh run on today's build (line endings, and several last made in
  mid-November): nothing depends on it, since every install regenerates them on its first start after a patch.

## After launch, in order of value to a blind player
1. Anything the window's checks or the first start say lost.
2. The passive and ascendancy trees (every character respecs on day one), the Atlas tree.
3. Acts 5-6: map cues, world-map pins, the new bosses' attacks.
4. The Death Recap.
5. Conquerors of Wraeclast: caches and points of interest in the scanner first, then the league's screens.

6. **New class mechanics (Duelist stances, Shadow stealth/darkness/shades/traps, the Squire and the reworked minions).** What the
   pipeline picks up by itself and what needs a row (a stance/stealth rule against `SteadyBuffs`' silencing, `ResourceName` and
   `LimitName` rows, minion/trap path checks) and the offline procedure for the morning: [class mechanics
   section 8](class-mechanics.md#8-duelist-shadow-and-the-10-reworks-pre-release-2026-12-08). The 0.5.5 files were not mined
   for it (the owner's ruling, 2026-12-08): it waits for the 1.0 files.

## Scheduled runs for Friday
Two one-shot runs were scheduled in the session of 2026-12-08 (Claude Code's session-only cron, local time UTC-3): part 1
at 04:17 on 2026-12-11 (wait for Steam's download, then the window's steps 1-5 and the 1.0 checks above, commits, no
release) and part 2 at 16:13 (first whether the mod's and the screen reader's keys turn the game's UI to the keyboard one, then live checks of section 3 and the screens 1.0 changed, fixes, deploy to the play copy, then the
release: the owner asked for the mod to be playable the moment the servers return). They die with their session: a new
session schedules them again from this section and [patch day](../patch-day.md#the-10-window-2026-12-11), as part 1
"wait for the download, steps 1-5 of the window, the checks of 'Impact, by area', commit each fix, no release" and part 2
"servers open: the hotswap check (above), section 3, the changed screens (passive and ascendancy trees, Atlas tree, Challenges, options, charm belt,
quest panel), every line said heard (AGENTS rule 30), fix, deploy, release, close everything (rule 21)".
