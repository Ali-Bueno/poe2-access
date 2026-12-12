# What a sighted player sees on the map (2026-10-24, 0.5.5e)

Why the scanner lists what it lists (`EntityCatalog.Sighted`, `EntityCatalog.Entries`).

## Sources
- Web (forum, patch notes, wikis): little is written. Fog of war is real (layout revealed around the player, about a
  screen); content icons "have to be quite close to show" on the minimap (forum 3642449); the act world map marks
  quest areas; 0.5.2 added quest markers to some interactables. No source for the reveal radius or for icons
  through the fog. GGG's developer docs forbid tools that interact with the game (ToS 7b/7c/7i).
- Overlays: GameHelper2 Radar ("Draw Area/Zone Map (maphack)") and POE2Radar ("Reveal Map") show the whole layout
  before exploring; that is beyond what the game shows.
- The game's own table `Data/Balance/MinimapIcons.datc64` (1049 rows, 0x2A bytes), read with LibBundle3:

| Offset | Field | Values seen |
|---|---|---|
| +0x00 | Id (string) | `Waypoint`, `Checkpoint`, `NPC`, `QuestObject`, `MillerActive`… |
| +0x08 / +0x0C | minimap / large-map icon radius | 1–3 |
| +0x10 / +0x11 | two flags | players, portals, shrines 1/0; NPC, waypoint, entrance, stash 0/1; checkpoints and quest landmarks 0/0 |
| +0x12 | pointer max distance (dat-schema `MinimapIconPointerMaxDistance`) | 250 most, 400 Act 1 quest landmarks, 150 shrines and essences |
| +0x16 | draw order | MyPlayer 10, OtherPlayer 11, PartyMember 9, NPC 8, else 0 |
| +0x1A | label (string) | Waypoint, Checkpoint, Stash, Well, and the quest landmarks below |

- Campaign quest landmarks come in pairs, the active one labelled: `MillerActive` "Besieged Encampment",
  `MudBurrowerActive` "Vile Nest", `CroneActive` "Frostblood Ritual", `ClearfellCampsiteActive` "Mysterious
  Campsite", secrets (`GraveyardSecretActive` "Ancient Ruin"…). The `…Inactive` row has no label (done).
- A lit mark on a named object to use is the quest's own (`MinimapMarks.IsLitMark`, 2026-11-13): the Red Vale's Rusted
  Obelisks (`Metadata/Terrain/Gallows/Act1/1_5/Objects/QuestChestBase`, `RustObeliskActive`, targetable, named; entity
  dump of kehgan's game) rang as quest objects only while the tracker read "Investiga los obeliscos oxidados"; after
  the first, "Consigue las dos runas de poder restantes" names none and the other two were silent. 186 of the 1,050
  icons end in `Active`; chests, shrines, league devices and checkpoints are classed before a plain object is.
- Entities carry the `MinimapIcon` component (GameHelper: +0x20 → that row → its id). Component bytes on a live
  checkpoint: +0x08 owner entity, +0x10 int 1, +0x18/+0x20/+0x28 pointers.

## Live (Riverbank checkpoint, `entities all`)
The client knows little beyond a screen or two: the player, the checkpoint (18 cells, icon `Checkpoint`), a large
chest (102 cells, no icon); after walking, monsters up to ~200 cells, none with an icon. The Miller and his arena
were not in the list, so no far icon could have been drawn. The large map (D-pad down) showed only explored ground
and labels at the player's places. Not verified: whether an icon is drawn over unexplored ground inside that
bubble, and the unit of the pointer distance.

- **An exit arrives at the bubble's edge, not later by the mod (2026-11-20, Drowned City):** the owner found "Ápice de
  la inmundicia" said only after passing the checkpoint. The log: the checkpoint said at 21 steps, the scanner's Exits
  without the Apex 5 s before, then "Nueva salida… 20 pasos, arriba a la derecha" (a step is 100 world units, about 9
  cells). Both came as the client got the entity (about 150 cells), when up-right that far is still off screen, so no
  sighted player had it sooner. The tile table knows the exit from the arrival; it stays unsaid until its door piece is
  seen (fair-play rule). Sighting it by any piece of its building was offered and declined by the owner ("si está bien
  así déjalo").

## The fog (measured 2026-11-25, a Mercenary with no light radius, screenshots of the large map)

- The map clears a **disc of 80 cells** around the player (146 pixels of its edge, scale fitted from the checkpoint and the
  exit's icons and a walk between two shots: mean 79-82, spread 1). The mod took 60 (half the screen's height) until then;
  `ExplorationMap.SeenRadiusCells` is 80 and the screen's look, for dead ends, places and cues, stays 60 (`LookCells`).
- **The game draws the edge of unexplored ground itself:** a blue line along the walkable ground's border with the fog, on
  the large map and the minimap. The scanner's unexplored places, the radar's pips and the exploring guide are that line.
- Light radius widens the disc (poe2db: "the radius within which terrain and points of interest are revealed on the map");
  the stat is `light_radius_+%` (Stats row 1210), its effect on the radius not measured, not read by the mod.
- Two quest objects known to the client 177 to 321 cells off in the fog drew nothing (out of play, so their icons may have
  been hidden). Icons in play over fog: still UNSURE.

## Scanner rule
- Enemies: while on screen (the minimap draws no campaign monsters).
- Things with a minimap icon (waypoints, checkpoints, NPCs, stash, shrines, quest objects): as soon as the client has them;
  the game draws their icon or the edge pointer. An exit to another area (not on a Trial's floor): within its icon's pointer
  reach (`MinimapPointer.Drawn`), on screen or on explored ground. Until 2026-11-25 at any distance: in the Halls of the Dead (G4_4_2) the client had the exit "La prueba de los ancestros" 429 steps off (about
  3,950 cells) three seconds after arriving and "Nueva salida: …, tu misión" was said (the owner: "¿está el minimapa mostrando
  esto o es el mod que se ha vuelto loco?"). `Entrance` reaches 250 cells, as 1,011 of the 1,050 rows; only eight reach map-wide
  (100000) and none is an exit. What the quest's own icon marks is still in the Quest category at any distance.
- Characters (NPCs) out of a town or hideout: only within their icon's pointer reach (+0x12; "NPC" 250 cells), on screen or
  on explored ground (`MinimapPointer.Drawn`). The client knows some quest characters map-wide from the arrival: in
  Santuarios enterrados (Act 2, 2026-11-17) the Water Goddess (`Metadata/NPC/Four_Act2/WaterGoddessUnnamed`) was listed the
  moment the owner came in, 234 steps (about 2,000 cells) off in the boss room; no minimap draws an icon that far (the owner,
  2026-11-18: "haz eso solo para las ciudades… a menos que ahí el juego lo muestre sin más"). A character whose icon reaches
  map-wide keeps being listed.
- Marks without a body (secret places, boss rooms, a temple's rooms; below): within their icon's pointer reach, on screen or on explored
  ground (`MinimapPointer.MarkDrawn`), and listed from then on. Until 2026-12-12 at any distance, as the client can hold them from the arrival.
- A named thing under a lit mark with no Targetable component, used by stepping on it: the Matlan Waterways' seven
  `Metadata/Terrain/Gallows/Act3/3_2_2/Objects/WaterLevelLever*`, "Mecanismo del canal", icon `VaalPressurePlateActive`
  (components Animated, BaseEvents, Functions, MinimapIcon, Positioned, Render, StateMachine; dev `entities WaterLevel`,
  2026-11-19). Objects needed a Targetable, so the log said "Minimap mark not listed" and the scanner had none (the owner:
  "no salen en el escáner"); now listed as objects, and the lit mark makes them the quest's. League pieces and Trial pieces
  keep their own rules. One stepped on stays `VaalPressurePlateActive`, but the MinimapIcon component's byte +0x38 turns 1
  (`GameLayout.MinimapIconRow.ComponentHiddenOffset`): 1 on the activated mechanism and on the Machinarium's used stone
  altar, 0 on every unused one beside them (two areas, 2026-11-19). A hidden icon is no lit mark: the plate leaves the list
  (live: 7 listed, 5 after two were used).
- A quest mark whose object says it is done: the Azak Bog's Flameskin Ritual (`Metadata/Terrain/Gallows/Act3/3_7/Objects/
  BurningManEffigySmall` x5 "Prender fuego", then the `BurningManEffigyCentral` "Apuñalar corazón sacrificial", no
  Targetable, a ControlZone; approaching it gives `carver_bog_landmark_buff`, Ignagduk's Harvest, 25% fire resistance and
  item rarity per poe2wiki). Each small effigy hides its icon once lit (+0x38); the central keeps its `QuestObject` icon and
  only its StateMachine says `burned=1`, so the scanner kept "Objeto de misión" after the ritual (the owner, 2026-11-19: "no
  sé si era solo eso o hay que hacer algo más"). `MarkDone` (state names that mean used: `burned`) and the hidden byte keep
  such a mark out; a quest mark still to do is named by its object ("Apuñalar corazón sacrificial") rather than "Objeto de
  misión". A copy remembered from before is dropped when the player comes back near it.
- Characters in a town on ground the player's does not join: not listed until seen or joined. The Ziggurat Encampment holds
  `Metadata/NPC/Four_Act3/AlvaZigguratEncampmentPast` about 2,000 cells from the camp's own `AlvaZigguratEncampment`, same
  icon bytes and in-play flags, on a piece of ground no walk reaches ("el camino se corta antes"; the owner, 2026-11-19:
  "ni siquiera puedo llegar a ella"). `WalkableRegions` splits the live grid into joined pieces (eight neighbours, worked
  out off the game's thread when the grid changes, at most every 5 s); a town character off screen, on unexplored ground
  and on another piece is left out (`EntityCatalog.Unreachable`). Unit tests only.
- A map with the modifier "El minimapa está revelado" (area stat `map_minimap_revealed`): the layout counts as seen, so the
  area's named tiles (boss rooms, exits of the tiles) and named rooms are listed from the start; things on it still once seen,
  and the ground not walked stays unexplored for the radar, the lost hint and the map's glance.
- Everything else, named tiles included: once on screen or on explored ground.
- Quest category: what the objective names, once seen or marked with the quest's icon (user, 2026-11-05, over the
  quest marker of 2026-10-24). It is still found wherever the game knows it, for the lost hint ([radar](../radar.md)).

## Labels, signs, boss rooms (2026-10-29, 0.5.5e)
- **Label:** MinimapIcons row +0x1A, a pointer to the label in the client's language (Spanish table: `WifeActive`
  "Corazón de la tumba", `HusbandActive` "Corazón del mausoleo", `CrowbellActive` "El pilar de caza",
  `OghamVillageRenlysToolsActive` "Taller de Renly", `Checkpoint` "Punto de control"). Read live through the component
  (+0x20 → row → +0x1A): "Waypoint|Transportador", "HealingWell|Pozo", "CraftingBenchIcon|Mesa de reciclaje".
  `dat-columns` finds it as the first translated string column (`MinimapIcons.Label`). Rows are 0x2A bytes back to back;
  each `…Active` row has its unlabelled `…Inactive` row beside it (`TitanGrottoEntranceInActive` spells it so).
- **Boss rooms:** `Metadata/Monsters/<Boss>/Objects/BossRoomMinimapIcon` (49 .ot files; base
  `Metadata/MiscellaneousObjects/BossRoomMinimapIcon`, icon `LootFilterLargeRedUpsideDownHouse`, turning
  `…GreyUpsideDownHouse` on the shared state `boss_dead`); campaign bosses override the icon (`CrowbellActive` →
  `CrowbellInactive`). The objects have only MinimapIcon and StateMachine. None was seen in the client's lists: at the
  Hunt Stone with the Crowbell alive the awake list held three entities, and the 2864 sleeping ones near Ogham's
  waypoint are decorations; GameHelper drops ids ≥ 0x40000000 (client-only visuals). With no Render the scanner skipped them until 2026-12-12 (see "Marks without a body"). The
  Crowbell's was first read 187 cells off that day.
- **Boss rooms from tiles:** the client has the whole tile layout on arrival (GameHelper `TgtTilesLocations`), and
  GameHelper Radar's table names the campaign arenas ("TombBoss_ArenaFloor" "Asinia", "MausoleumBoss_ArenaFloor",
  "HagWitchArena_0x" "Beira of the Rotten", "CanopyArena" "The King in the Mists"); they were spoken among the exits. Now
  `MinimapMarks.ArenaBoss` makes them "Sala del jefe: …" (file or label with "boss"/"arena", not a way in such as
  "Arena_Transition_01" or "HoltenBossStairsDown_01"), and arena tiles the table lacks are found by file name, one per
  group of pieces (`Clusters`). The Mud Burrow has no arena tile: the Devourer rises from its `path_St_Spawner` paths.
- **Places among the exits (2026-12-11, user `oasis1701`):** every other row of that table was still an exit. `MinimapMarks.IsWay`
  keeps the ways there (a word such as stairs, door, transition or exit in the tile's file or the label) and the rest are points
  of interest, kind `tile_note`; a row in doubt stays an exit. Map hints, signs, checkpoint names and dead ends take both
  (`ScanEntry.IsNamedGround`).
- **A sub-tile key depends on the tile's turn.** Its ids count in the placed tile, so `BurnTheWitch_01:0-y:4` was a point on the
  outer edge of Areagne's hut, outside the back wall (turn 6, cell 1311,782; the cauldron at 1369,808, the doorway on the far side).
  The whole tile's middle is used now. Where it falls in the room varies with the turn, because a sub-tile's place is its corner:
  of the four points it can take on that instance's grid, three are floor inside the hut and the fourth, 1391,805, is wall 6 cells
  from the nearest floor, which is inside too. Seen in three instances, turn 6
  twice and turn 5 once (corner 621,736, middle 713,793): inside each time, with the old point outside. Heard on turn 5 (21:36), the
  guide went 41 steps, in by the doorway, and the cauldron was in reach on arriving. Other rows with a sub-tile key may stand outside their
  rooms as well; they have not been checked.
- **Areagne:** `WitchHutBanshee` stands in the hut untargetable (`waiting_outside` 0). It read 1 with her at 1432,711 once the
  player was inside, before the cauldron was opened, and she attacked 37 s after that, as the player walked out.
- **Pointer reach:** MinimapIcons +0x12 (after two radii at +0x8, +0xC and two bools at +0x10, +0x11) is how far the
  minimap points to an icon beyond its edge: 250 for most rows, 400 for the campaign boss icons (MillerActive,
  CroneActive, MudBurrowerActive, RustObeliskActive, HusbandActive, WifeActive, FriendlyCauldronCroneActive), 150 for
  league devices (Shrine, Essence, Breach, Sanctum), 100000 for marks shown map-wide (BossSummoningLocationActive,
  RuneMarkersActive). Grid cells: the scanner lists a tile boss room once the player is that near (400 for the radar
  table's arenas, 250 for unnamed ones, the map boss house's value) or has seen its place; checked live in Clearfell
  2026-10-29: "En el mapa: Sala del jefe: Beira of the Rotten (10% de resistencia al frío)" at 4325 world units
  (398 cells). Read with `Poe2UiExtract dat-rows <game> MinimapIcons <id>`.
- **Signs:** story glyphs (`Metadata/NPC/Four_Act1/HuntingGroundsSignpostGlyph` "Pueblo de Ogham", `VillageGlyph1`
  "Decreto del conde", `ClearfellPosting1` "Proclamación") are typed NPC with icon `StoryGlyph`. The scanner took the
  signpost for a character and for the quest's village (user 2026-10-28); now "Letrero: …" among the objects, never a
  quest target. Seen live 2026-10-29: "Letrero: Decreto del conde, A".
- **Quest icons:** `QuestObject`, `QuestItem`, `MissionTarget` mark what the quest wants; such an entity is copied into
  the Quest category whatever the tracker says. It can have no name at all: `Metadata/Terrain/Gallows/Act2/2_10_2/Objects/RisuCage`
  (Mawdun Mine, the lock Risu asks to break) has no render name, an empty `QuestObject` label and an empty world label, and was listed
  nowhere until 2026-11-07 ("Minimap mark not listed" in the log, the place to look for the next one). It is now a point of interest
  with the quest item's sound, forgotten once used. Risu inside is an NPC out of play (Targetable off), one cell from the cage, so the
  cage is the only thing to find.
- **Quest objects with `TriggerableBlockage`:** Balbala's three Runic Seals (`BossChainAnchor_1..3`, Traitor's Passage arena, pressed to start
  the fight) have the component, `blocking = false`, and read as not blocked, so the barrier branch of `Classify` dropped them; the log said
  "Minimap mark not listed" for each. Under a quest icon the component no longer makes an object a barrier. Not seen listed: the user's
  were pressed by then.
- **The Relic Altar is two objects on one cell** (Trial of the Sekhemas, `Act2/2_13/Objects/`): `SanctumRelicDeviceDummy`, named by `display_text`,
  is targetable until the league flag `SanctumIntroSeenRelicDevice`, set by the first use; then `SanctumRelicDevice` is the one in play, with no render
  name, its title only in a `WorldDescription`. Same icon, `MarakethSanctumRoomSelector`, no label.
- **`MarakethSanctumRoomSelector`** marks what moves a Trial on: `SanctumRelicDevice` and its dummy, `SanctumMapDevice`, `FloorTransitionDoor` and the abstract
  `SanctumRewardObjectBase`. It counts as a quest icon: the tracker names the altar only until the first room, then says "Completa la Prueba de las sekhemas", and
  the altar went silent after a failed run (user 2026-11-07). Those under `Leagues/` are league devices, listed out of play, so a quest icon takes that back.
- **The Trial's rewards draw icons of their own** (MEASURED in their `.ot`, 2026-11-12): no reward keeps the base's icon. The shrines
  (`SanctumLegendShrine_Base`: Honor, Curse, Boon, Random, Water) and both water fountains draw `MarakethSanctumFountain`, the key plinths
  `MarakethSanctumKey`, the Keth Forge `MarakethSanctumKeyConverterActive` (`…Inactive` once spent), the pledge `SanctumPact`. Under `Leagues/`
  they were league devices of the kind "encounter", which has no sound: "Honra a Tabana" and the fountains stood silent (user 2026-11-12). All four
  icons are quest icons now (`MinimapIconIds.Quest`); `SanctumFountain`, a row of the same table, is the Death Crystal's alone. The data step
  "game names" checks every icon `MinimapIconIds` lists is still an Id of MinimapIcons.
- **The Trial's room objectives** (QuestStates +0x2C, rows 650-669): survive the clock, kill the ritual conjurers to shut the portals, disable the crystals, kill
  all rares, kill all enemies, find the exit, kill the floor's boss. `SanctumRoomTypes`: TimerArena, PortalArena, Lair, Maze, Gauntlet, Miniboss, Vault, Puzzle, Boss.
- **Marks without a body (2026-12-12, user `oasis1701`, led to an empty hollow for the Dryadic Ritual):** the objects that only put a
  mark on the minimap have no Render component, and the listing takes places from Render, so it skipped them. Their files all end in
  `MinimapIcon…`: 331 (`Poe2UiExtract cat-all <game> MinimapIcon`), built on `SecretRoomMinimapIcon` 1 to 5 (145), `BossRoomMinimapIcon`
  (89, the Conquerors' arenas with them), the temple's `IncursionRoomMinimapIcon` (78), `TreasuryRoomMinimapIcon` (18) and
  `G1_2EncounterMinimapIcon`. Two have a Render (the sealed vampires of 2_10_2 and 4_5_2). They are listed now by the cell in Positioned
  (`EntityCatalog.ListMark`), a treasury still at its door (`ListTreasury`); the dev command `unrendered` logs those loaded.
  - **Done:** a secret's script turns its icon to the `…Inactive` row on a quest flag of the player's (the ritual's is
    `StoneHengeGemAcquired`), a boss room's to the grey house or its own `…Inactive` on `boss_dead`.
  - **Hidden until found:** `HideMinimapIcon()` (4_4_1's waterfall, 5_3_1's chest, two temple rooms, the treasuries) sets the component's
    byte +0x38; a mark is listed only while that reads 0.
  - **Reach:** the client may hold a mark from any distance. On arriving in Ogham Farmlands (G1_13_1, 2026-12-12) it had three, 954,
    1,069 and 1,599 cells off, and the mod said "On the map: The Winter Henge, 112 steps" and the other two. Their rows reach 250 cells
    (+0x12), as 1,205 of the table's 1,244, so no minimap showed them. A mark is listed by that reach now. One farther off is only known
    (`PlaceMarks`): neither listed nor saved with the instance, it keeps the table's note on its place out, moves a boss room already listed from its
    tile and tells whether that boss is slain, and is there for the quest's goals. A done mark is remembered as done from any distance.
  - **Treasuries are not held to it** (`ListTreasury`). All their icons reach 250 too, but the game hides a treasury until it is revealed (what
    reveals it was not seen), the farthest one listed was 177 cells off, and the commander who had its key was fought about 350 cells away.
    None has been heard from too far.
- **A radar-table note knows nothing of the place.** Its tile may repeat: `GrassHole_01`, the Dryadic Ritual's, stood three times in the two
  Hunting Grounds looked at (2026-11-26 and 2026-12-12), the ritual in one of them. And it stays once the place is done. So a note is
  left out of the list, though the quest's goals, hints and dead ends still use it (`EntityCatalog.GivesWay`), when:
  - **the game marks the place itself there:** `catalog/place-marks.json` (`Poe2UiExtract place-marks`) has the marks each area's rooms
    (`.arm`) place, 131 in 66 areas, and eight of the table's places are among them. The place is listed once the minimap draws its mark, never
    if it is done, in a new instance too, as the mark reads a quest flag of the character's. The wait is for the mark's reach, not for the
    client to load it: the Dryadic Ritual's was first read 51 cells off, the Farmlands' at once. Going by the
    icon's name alone would have hidden five places no such mark was found for (Embattled Trove, three Ancient Seals, a waypoint).
  - **a mark stands on the note's own tile**, drawn or not and whatever its name: one place, said by both names ("Una's Hut, Una's Lute (+2 Passive)");
  - **a won ritual altar stands on it:** Ritual Site's altar is 105 cells from the piece the note names, on the same 9 x 9 tile. The
    altar's `RitualRuneObject` read `current_state=3` from 970 cells off. Most of the table's other places have no sign of being done.
- **An arena known by both its tile and its mark is one entry** (`MinimapMarks.IsSameArena`): the tile's, moved to the mark's place once that
  is loaded, with the mark's name when it has none (`AtTheMark`).
- **The radar table's boss notes against the game's marks** (`Poe2UiExtract note-marks`, 2026-12-12; user `oasis1701` was led to an empty part
  of the Crowbell's arena): a room file places both the note's tile and the mark, so their distance is read without walking there. Of 54
  notes 34 are within 30 cells of a boss mark. Crowbell Arena was 518 off: the arena is three grounds in a row, the boss and its mark
  (`CrowbellActive`, "The Hunt Stone") on the first, the bell between two gates on the second, and the note on the way to the last. The table had
  the right tile too, as "Crowbell Start". Two stand 81 and 138 cells off (G3_6_2, G4_5_2), which the mark corrects when it loads. Four were said
  as boss rooms where the game marks a secret or a landmark (Forgotten Corpses, Idol 1, Rares, Crop Circle: `NotBosses`). The King in the Mists has no mark;
  the altar that summons him stands on the note's tile. Throne of the Wolf and the eleven notes of the interludes (P1 to P3) could not be told: no
  room of those areas places both.
- **Endgame maps:** 9 of the 151 folders under `terrain/maps` place a boss mark in a room file, so the rest cannot be judged this way. Whether the
  server adds one at run time is not known. Their boss rooms come from the tiles' file names.
- **Names in a `WorldDescription`:** its `title_text` is a ClientStrings key the mod cannot read from memory, so `Poe2UiExtract world-titles` lists the 57
  `.ot` that have one, in every language, in `catalog/world-titles.json`, a nameless object's name (`LandmarkTable.WorldTitle`): the Relic Altar, the Sekhemas'
  fountains and shrines, the Death Crystals (`Metadata/Monsters/MarakethSanctumTrial/Hazards/HourglassLethal`, no Life, so a plain object; icon
  `SanctumFountain`, its only user, counted as a quest icon). Regenerated by hand after a patch, as `monster-names.json`. Crystals stand targetable in rooms
  of other kinds too ("Encuentra la salida", 352 steps off), so a crystal is listed only while the tracker shows its objective, `objective:` + path in the same
  table (QuestStates +0x2C, row 655, "Disable the Crystals before time runs out"). The floor is one instance holding every room: 27 crystals were known at once, in
  clusters thousands of cells apart, those of a cluster 190-250 cells (2000-2800 world) from each other, so a crystal is heard from 4000 (`ScanEntry.Timed`). The clock
  starts as a crystal is disabled, it seems: "6 cristales de la muerte restantes" came a second before it, 10 s after arriving (2026-11-07 11:48).
- **Names of quest objects:** an object's name is the `display_text` of its `.ot`, a ClientStrings key. Of the 62 `.ot` with a quest icon
  (`Poe2UiExtract ot-with`, 2026-11-07) only six have none: `RisuCage`, `KaruiElderCage` twice, `MiniBossChasm`, `WaterDjinnBayraIconOffset`,
  `TowerFloorBeamTurrets`. ClientStrings has no word for such a cage, so a cage is named by the mod after the character at its place,
  "Jaula de Risu" (`EntityCatalog.HeldBy`; the Karui elders' not seen yet), and another object "Objeto de misión".
- **Title cards:** the big area-part banners (ClientStrings `TitleCardCrowbellArena`, `TitleCardUnasHome`,
  `TitleCardRenlysWorkshop`…, 70 of them) come from server-only proximity objects (`CrowbellArenaEntranceTitle.ot`:
  radius 50, off once the quest flag is set). None was seen on screen during the 2026-10-29 session, so where the UI
  draws them is not known.
- **World labels:** the names drawn over things in the world are UI labels under `world_ui_layer_parent`, named by the
  entity's metadata path ("Metadata/MiscellaneousObjects/Checkpoint" → "Punto de control"); the minimap itself has no
  UI children.

## Goddess of Justice, Abandoned Prison (Act 4; game data 2026-11-27, issue #16)
- The statue (`ClientStrings` `GoddessOfJusticeWorldObjectDescription`, ko 정의의 여신) has `G4_5_2GoddessOfJusticeObjectActive` /
  `…ObjectInactive`; the chapel is `…LandmarkActive` ("The Chapel"). Every other `…Inactive` icon in `MinimapIcons` is a done or spent
  form (bosses slain, secrets found, shrines taken, `GateMechanismInactive`).
- Reward (poe2db): "Her scales weigh only truth", 30% increased Life **or** Mana Recovery from Flasks (Right / Left); quest flags
  `JusticeScaleActive1/2`, `GoddessOfJusticeUISeen`, `GoddessOfJusticePoweredReceivedBefore` suggest a choice window (not confirmed live).
  Nothing in the data gives +30 maximum life.
- The chapel door (`ObjectDisplayTextJusticePrisonDoor` "Chapel Door", ko 예배당 문) opens with the **Chapel Key**
  (`Metadata/Items/QuestItems/Gallows/Act4/PrisonKey`, a random drop in the instance). Without it the game writes
  `InteractErrorChapelDoor` ("The Chapel Door is locked. It seems to require a Chapel Key."), a refusal the mod reads from `message_label`.
- `Metadata/NPC/Four_Act4/GoddessOfJusticePrisonGlyph` ("The Lady of Justice") is a lore glyph beside it, not the statue.

## Landmarks said on approach (2026-12-06)

The 186 labelled `MinimapIcons` rows (Acts 1-4: about 100 new names beside the banners, e.g. "Cayo de la marea", "Foso de
tiburones", "El salón silencioso"; Act 4 has no banners at all) become scanner entries of kind `landmark`
(`EntityCatalog.Classify.cs`, `MinimapMarks.PointOfInterest`), the label read from the row (`MinimapIconLabel`) and
translated by `catalog/world-titles.json`. Found on re-reading the code: they were already named on approach, not only
listed, because `ProximityNarrator` announces every real-entity `PointsOfInterest` entry once per approach (reach 200 world
units, about 18 cells; re-armed past 300; 60 s apart). The narrator is the one that fits (it already owns reach, re-arm and
cooldown from the live entity), so it was kept; what was missing is done:

- **"ya estuviste aquí"** on coming back to a landmark, as a room says it (`LandmarkApproach`, pure; the line is
  `Announcements.Fork(name, again)`), once per area.
- **No double speech with a banner**: a landmark inside a title room's circle (`RoomMatcher.TitleCovers`, the box when the
  turn is unsure; `PlaceNarrator.BannerAt`) is left to the banner. Different names for one place (Crowbell: banner "La gran
  cacería", icon "El pilar de caza") are therefore said once, the banner's.
- **Setting**: the rooms' (`AnnounceRooms`): off, landmarks are not named on approach (the scanner still lists them).
- Tests: `RoomBannerTests.ALandmarkIsSaidOnceThenAgainUnlessABannerNamedIt`. Not walked live yet; the first thing to listen
  for is a landmark said at about 18 cells, and one that stays silent under a banner.
