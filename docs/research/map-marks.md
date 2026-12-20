# Map marks: the world map's last waypoint, the Atlas "failed" pin, Arbiter and Grand Expedition, far rares (exe of 0.5.5h, read as a file, 2026-11-30)

Asked: where the client keeps and draws (1) the world map's "last waypoint used", (2) the Atlas pins that turn red when failed,
(3) the Arbiter of Divinity counter and the Grand Expedition ocean icon, (4) the rares the minimap shows from afar. Nothing was
run or attached. Scratch scripts: session scratch folder `re-marks/` (`rt.py` reuses `tools/exe_reader/reader.py`; `d.py` disassembles a
range, `cl2.py` finds callers, `imm.py` finds immediates). Provenance: MEASURED = read in the exe's code or the game's tables;
LIKELY = follows from the code, no live read; UNSURE = a guess. Tables read with `Poe2UiExtract dat-kinds|dat-strings <game> <table>
english [rows|#row,row]` (table names lowercase, no `.dat`; do not pass `English` as the third argument of `dat-kinds`, it reads it as a table).

## 1. World map: pin element bytes and what draws them

**On 1.0 the eight bytes are at +0x328..+0x32F** (MEASURED live and in the exe, 2026-12-12,
[evidence](evidence/map-pin-state-2026-12-12.txt); the table below has 0.5.5h's places). The pin's MapPins key moved by 8
(+0x2D0 to +0x2D8) and they moved by 16, with the pin's place on the map (two floats) right before them. The mod added the key's
move to them, so it read the place: its last byte passed for a travel map's, every area was said "Visited", a village never
entered too, and no waypoint was told (a player on Act 1's Teleport map). Now `MapPinState` reads the eight at once, only when
they can be a state; the game's code places them (`layout:MapPinState`, five functions), and when no area reads one the mod
says the part is lost. The byte at +0x31A (1.0: +0x32A) is the quest's mark: it was set on exactly the two areas that the quests in hand
mark, one entered (Hunting Grounds) and one not (Ogham Village). All 101 pins of an area's own, on the six acts' canvases, read as a state there.

The page's kind is 0 on the waypoint's map and on the quest map (the log of 2026-12-12, 13:28). Open on 1.0: the code also compares it to 1
(0xCE9757, 0xCE9F7B) and to 3, so what the ship's and the caravan's maps have is not proven. The log says it at each map (`Map opened: page
kind`, `Map shown: page kind`). The caravan's desert map read 1 at every opening logged from 2026-12-14 to 2026-12-17, so on 1.0
`MapPinState.OnTravelMap` (3) is never true there; the ship's map is not measured. Left as it is until the ship's is. Byte 2, the
quest's mark, was set on exactly the pins whose places the mod marks once a stop was kept by its own pin
([evidence](evidence/desert-map-marks-2026-12-17.txt)); the dev command `mappin` logs it.

The panel's texts by holder (UI tree of 1.0, children of `WorldScreen`): `header` the title, `acts_button_background` the acts,
`map_control` the canvases, whose only texts are the pins' own (an inscription is a pin with words and no area), `map_content_list` the points
of interest, `quest_selector` the quests. The army and the resources are the panel's, outside `WorldScreen`. The canvas keeps the hovered pin
at +0x370 and the player's own at +0x350 (0.5.5: +0x378, +0x358), a quest button its quest at +0x2D0 and its step at +0x2E0 (+0x2C8, +0x2D8).

**On 1.0.0c the canvas's two pins are back at +0x378 and +0x358** (MEASURED in the exe of 2026-12-18, read as a file on 2026-12-19, [evidence](evidence/world-map-pins-1.0.0c-2026-12-19.txt)),
8 on from 1.0 as `WorldMap.SurfaceShown` went from 0x567 to 0x56F. Until then the mod kept them as constants and found the hovered
pin again only by watching the cursor move over pins: every session from 2026-12-17 to 12-19 logged "world map hovered pin moved
from +0x370 to +0x378", and the first seconds of a map said no state, quest marker or connected areas (13 s on 2026-12-19). The code
now places both (`layout:MapHoveredPin`, `layout:MapCurrentPin` in `catalog/code-fields.txt`; `signatures.py check` reads 0x378 three
times and 0x358 four times, one exe only, as no other build is on this machine).
- The canvas is the page whose constructor (0xD02660) fills +0x338 with the MapPins table (0x470CA0 loads `Data/Balance/MapPins.dat`).
- +0x358 is a MapPins key, row then table: 0xD0A160 walks the list at +0x3E8 (entries of 0x18: row, file, pin), tests the pin's byte
  +0x32C ("holds the player's area", 0.5.5's +0x31C), then `mov [rsi+0x358],rax` with the row and the file into +0x360. Read at
  0xD0A588, 0xD06767 and 0xD08600.
- +0x378 is slot 0's key of two 0x40-byte hover slots from +0x368 (constructor 0xD02756: size 0x40, count 2; a slot's key at +0x10).
  0xD0A3D0, the hover setter, copies the pin's key (pin +0x2D8 row, +0x2E0 file) into it, 0xD0A8E0 clears it and 0xD06730 reads it.
  The thunks 0xD0A3B0 and 0xD0A3C0 pass slot 0; slot 1 (+0x3B8) is reached from 0xD4E930 with a variable index, its use not known.

**The underground view keeps the surface's pins and puts the cursor on another pin** (MEASURED live, The Venom Crypts, 1.0.0c,
2026-12-19, dev commands `mappin` and `mappins`). A map opened in an underground area shows its underground layer ("Show
Overground [B]"). There the cursor and the player's own pin are `G3_4_Underground`, keyed to G3_4 without listing it, so not the
area's own pin. The surface's pins stayed drawn with their states (G3_3 Jungle Ruins `Known 1, Entered 1, Waypoint 1`), and the
pins of areas not revealed yet (G3_6_1 to G3_17) were hidden with no state. The connected areas were missing on that view until
`MapAreaStates.StandsForArea` let an area's keyed pin that is no thing and no stop stand for it. As the map opens there, the
hovered pin is G3_4 for some 150 ms, then G3_4_Underground (log "Map opening dropped", three openings out of three). The mod took
that for the cursor moving and dropped the opening line, six times out of seven that day, until `MapOpening.CursorMoved` stopped
counting a move between two pins of one place.

The act page builds each area pin element (ctor 0xB60690, 0x340-byte texture sets from 0xB5FD10) and sets its eight state bytes at
**+0x318..+0x31F** in one qword, in `WorldMapPage::SetPinInfo` 0xB5ED90 (`mov [rcx+0x318], rdx`), from 0xB78A10 (call 0xB791B1).

| Byte | Meaning | Proof | |
|---|---|---|---|
| +0x318 | known | 0xB78A10: byte 0 from 0xB74070 | MEASURED |
| +0x319 | entered | byte 1 from 0xB74150; travel click needs it (0xBB5E91 `cmp byte [r8+0x319],0`) | MEASURED |
| +0x31A | pin's MapPins row is in a page-level vector of sets (`[page+0x470..0x478]`) | 0xB79000 | LIKELY meaning |
| +0x31B | pin's row is in the page set `[page+0x348]` | 0xB78FB0 | LIKELY meaning |
| **+0x31C** | **the pin holds the player's current area** (`[[X+0x1A0]+0xA0/0xB0]` is in the row's WorldAreas list `[row+0x18/0x20]`); the page keeps that pin at +0x358 | 0xB79343 `cmp byte [rax+0x31C],bpl` then `mov [rsi+0x358],rax` (0xB79353); draw 0xB62E62 | MEASURED |
| **+0x31D** | **a second, "ghost" marker**: the pin's WorldAreas list holds the row at `[[GameRoot+0x90]+0x590]` (shared_ptr pair +0x590/+0x598; GameRoot = the lazy singleton of 0x10E940, global 0x45EF380) | built 0xB78D8C..0xB78F0D (`mov [rbp+0x6c]`), drawn by 0xB62EE8: **`cmp byte [rbx+0x31D],0; cmove eax,ecx`** picks pin+0x450 instead of pin+0x430 | MEASURED code |
| +0x31E | waypoint active: pin's area is in the set at `[session+0x2318]` (session = `[X+0x1A8]`, call 0x1F77750) | 0xB78C71 `add rdx,0x2318`, 0xB78C79; travel needs it (0xBB6042 `cmp byte [r8+0x31E],0`, errors `WorldPanelWarpErrorWaypointInactive`) | MEASURED |
| +0x31F | page kind (3 = travel map) | 0xB7903C `cmp [r15+0x560],3` | MEASURED |

Textures of a pin: ctor 0xB60690 loads **pin+0x430 = `AreaNodePlayer`** (current marker), **pin+0x450 = `AreaNodePlayerGhost`**, +0x470
`AreaNodeTownActive/AreaNodeTown`, +0x490 `AreaNodeQuest`; the set at +0x340 (0xB5FD10) holds Unknown, AreaNode(+Active), AreaNodeWaypoint(+Active),
AreaNodeWaypointVisited(+VisitedActive), Underground variants, AreaNodeGlow. Legend rows 4/5 (`Waypoint`, `VisitedWaypoint`) are those two
waypoint pictures. **No pin art is named "last"**: the only art that can be the 0.5.5 indicator is `AreaNodePlayerGhost`
(wide string 0x30ED8C0, only xref 0xB6078D/0xB607A3).

Also found, not the same thing: the *Area map's* checkpoint warp buttons (ctor 0xD03560, 0x598 bytes: +0x588 flag B, +0x594 flag A;
`WarpCheckpointButtonHover`/`WarpBossCheckpointButtonHover`/`CurrentCheckpointButtonHover` "You are here"; art `AreaNodeBossCheckpoint*`).
`WorldPanelGamepadToLastArea` (0xC1DCA9) is the gamepad hint "jump to the current area's pin" (guarded by +0x31C = 0), not a waypoint.

**Read path for a plugin:** pin element (child of the act canvas, `GameLayout.WorldMap`), byte +0x31D != 0 means "ghost marker here",
byte +0x31C != 0 means "current area". Both are found like +0x318/+0x319/+0x31E already are.
**UNSURE:** that the ghost is the *last waypoint used*. The code only proves "area row stored at `[GameRoot+0x90]+0x590`"; the writer of that
field was not found (the 0x590/0x598 stores in 0x126B90..0xB828B0 are other classes' constructors). Live: use a waypoint, dump +0x31C/+0x31D
of every pin, compare with the picture.

## 2. Atlas node "failed"

Atlas pins are `EndgameMapPin` elements (class built by `WorldMapEndgamePage::CreateBlockUIElements`). Fields (MEASURED, the plugin's already
match): +0x2F0 EndgameMaps row, +0x300 area, +0x310 EndgameMapAtlas row, +0x320 grid i32 pair, +0x32F status byte.

**State = (b&2)+(b&1)** (0xB5A55A, 0xB5D9F0 getter: if +0x347 != 0 returns +0x346 instead): 0 locked, 1 accessible, **2 = bit1 only**, 3 = both.
The packet applier 0xB905F0 writes `r9b` that way: bit0 from `test r13b,1`, bit1 from `test r13b,2` (0xB90918..0xB9093E); the record byte is
`[rec+2]` (0xB5A12E). **State 4 is not a bit**: byte **+0x334** = "the player is in this map and it is not completed" (0xB86800..0xB8683A: pin location
== area stats `map_atlas_x`/`map_atlas_y` (Stats keys 0x4B9E/0x4B9F, row+1) of the current area; 0xB908F7 sets it). **+0x346/+0x347** hold the shown state
frozen during the reveal animation (+0x348 a counter), so a read should use the getter's rule.

Art by state (0x15CF560, called from 0xB882BB; `EndgameMapPins` columns): 0 -> +0x8, 1 -> +0x18, 4 (in progress) -> +0x28, 3 (completed) -> +0x48,
**2 -> +0x38 if `0x1E29A40(EndgameMaps row, location)` is true, else +0x98**. 0x1E29A40 is true when the location has a fixed entry for that row, else
`EndgameMaps row +0xEF == 0` (0x1E29B4A). The legend rows confirm the five looks: `WorldMapLegends` rows 24..27 `EndGamePinAccessible / InProgress /
Complete / Failed` (art `MapLegend/AreaNode{Accessible,InProgress,Completed,Failed}`).

Table evidence (MEASURED): EndgameMaps +0xEF = 1 on the three citadels (Iron/Stone/Copper uber), the seven unique maps (Castaway, UntaintedParadise, Vault,
Wildwood, Selenite, Megalith, Lake) and `ChayulaLeague_TowerBoss`; their pins (`IronCitadel`, `UniqueMap*`) have +0x38 = +0x98 = a third art
(8826, 9382) different from the accessible one (8824, 9380). Normal maps (`DefaultMap`) have +0x38 = +0x18 (state 2 looks accessible: retryable); only
BreachTower/BreachTowerBoss have a distinct +0x98 (8779). Also in state 2 with the flag, the content-icon frame is cleared (0xB5A58C..0xB5A618, same as
completed) and "can enter" is false (0xB5E360 returns `0x1E29A40`, 0xB5E40E).

**2026-12-03, heard:** the owner, inside the map Premonición, opened the Atlas and its node was said "Fallido": state 2 is also the map open
now. The plugin reads +0x334 (`AtlasNode.InProgress` in `catalog/code-fields.txt`: written at 0xB8683A, read at 0xB882C4 for the art and at
0x908FDF; a plain 0/1 byte) and says "En curso" for it, "Intentado, sin completar" for state 2 without it.

**So `(status & 3) == 2` is the failed/attempted state; `== 3` is completed.** The plugin's `StatusCompletedBit = 1<<1` reads "completed" for failed nodes
too: completed must be `(b & 3) == 3`. State 2 has not been seen live (only 0, 1, 3).

**UNSURE (the question's premise):** the Halls (`MapMothersoul_*`, pins `MothersoulCube/Sphere`, one art in all five columns, +0xEF = 0) and the Hive
(`MapHive`, pin `DefaultMap`, +0xEF = 0) have **no red art by this data**; the red the 0.5.5 notes name is not in `EndgameMapPins`. Candidates: a tint
(shader parameter `AtlasNodeColour`, string 0x319CC58, only in a static initialiser 0x11B701D) or a flag the server sends. Live: failed Hall/Hive,
read +0x32F, +0x334, +0x346/+0x347.

## 3. Arbiter of Divinity counter, Grand Expedition icon

- **Arbiter kill counter: nothing found.** ClientStrings (9,661 rows) have no counter text for the Arbiter, the Zenith or the fortress; the only
  Arbiter strings are `EndGameArbiterOfDivinityMapUnlockerTitle/Description` ("Ancient Mechanism / Activate a cardinal wall tower"), the door and socket
  texts and `AtlasPassiveEndgameArbiterBossDefeated1`. The counters that exist are `{1}/{0}` lines of the Atlas completion tooltip (`AtlasPassivePointCount*`,
  `AtlasExpeditionBossesDefeated` "Expedition Bosses Defeated", `AtlasQuestCitadelsCompleted` "Enigma Chambers", `AtlasQuestMothersoulCompleted` "Halls"
  and the `…Short` forms), plus the Atlas skill panel's `PinnacleBossCollectedPointsTitle` ("Arbiter Skill Points Acquired"). Those are plain label text.
  UNSURE whether the 0.5.0 counter is one of them; one live look at the completion button's hover and the Arbiter skill panel settles it.
- **Grand Expedition icon: data found, element not.** `EndgameMapContent` row 66 `GrandExpedition` ("Area contains a Grand Expedition", +0x10/+0x28; name
  "Grand Expedition", +0x30); `EndgameMapContentVisualIdentity` row 74 `GrandExpedition` icon `SkillIcons/passives/AtlasTrees/ExpeditionNode1.dds`
  (a passive-tree art, no `AtlasIconContentGrandExpedition` file exists). The ocean maps are `EndgameMaps` `ExpeditionLogBook_*` (11) and
  `ExpeditionSubArea_{Vorana,Medved,Uhtred,Olroth}Boss` (4), pins `Logbook` / `LogbookBoss` (`EndgameMapPins` rows 61/62, +0x60 icon key 10985/10986);
  none is a node of the graph in `endgame.json` (no `Logbook` pin node), so they are placed when the ocean is revealed (`EndgameMapRevealTypes` row 0
  `Ocean`, flag `OceanBiomeRevealedFirstDialogue`; handler `WorldMapEndgamePage::EndgameMapExpeditionRevealedHandler`; texts
  `EndgameOceanRevealNeedQuestLogbook1..4`, `EndgameRegionActionButtons` row `Ocean`, icon `QuickUseItemIconLogbook`). LIKELY they are `EndgameMapPin`
  elements with +0x2F0 = one of those EndgameMaps rows; UNSURE until the ocean is revealed on a character.

## 4. Far rares on the minimap

**There is no separate server icon list.** The minimap's marker list is client state built from entities:
- Manager: embedded at **session + 0x21B0** (`add rcx,0x21B0; call 0x214DC00` at 0x212DB09, in the session constructor 0x212D3B0, the one that logs
  "Connecting to instance server"); session = `[area+0x5B8]`. Manager fields: +0x10 owner, **+0x18 begin, +0x20 end of the marker vector, stride 0xC0**
  (0x214E880/0x214E884: `mov r11,[rdi+0x20]; mov rbx,[rdi+0x18]`, `add rbx,0xC0`). It subscribes to the game world and first walks the entity map skipping
  entities whose byte `+0x8C` bit 0 is set (0x214DCD4), then adds on every entity-added event (`0x214E080`, then `0x214E3A0` MinimapIcon entities,
  `0x214E830`, `0x214EB60`, `0x214ED50` players).
- Marker (constructor 0x214CA80 + init 0x214D660), MEASURED offsets, LIKELY meanings: +0x00 MinimapIcons row pointer (= MinimapIcon component +0x20),
  +0x10 row index/type (0x23 and 0x24 skip the stat checks), +0x14 i32 x,y read from `[entity+0x98]+0x444/+0x448`, +0x40 MinimapIcon component,
  +0x50 a monster component, +0x70 entity pointer, +0xB0 entity id (`[entity+0x88]`), +0xB6/+0xB7/+0xB8/+0xB9 flags (hidden for good / hidden now /
  in reach). The per-frame test 0x214CCE0 shows a marker only while a local player is within the icon's reach: `MinimapIcons +0x12` (minimap) or
  `+0x26` (large map), compared as squared distance (0x214CF3D..0x214CF87). Rows 802..805 (`RareMonsterAlive/Dead`, `UniqueMonsterAlive/Dead`) have
  reach 0xFA (250) like every other row: **no row gives "always"**. The table's `+0x26` reads 0 on all 1,244 rows (`dat-rows`, 2026-12-12), so what
  the large map does with it is not known.
- Monsters: 0x214D1A4..0x214D1F6 reads two stats of the entity's Stats component (`[rcx+0x160]`, lookup virtual at slot 0): **`monster_minimap_icon`
  (Stats key 2390 = 0x956) must be non-zero** and **`monster_hide_minimap_icon` (key 9232 = 0x2410) zero**, else `[marker+0xB7]` is set. The rare/unique
  icon is therefore chosen per monster by the server's stats, not by a `.ot` (monster.ot has no MinimapIcon; `MonsterVarieties` +0x154/+0x164 hold
  MinimapIcons keys on 787/239 rows, not read).
- Consequence: a far rare must exist as an entity in the client (awake or in `SleepingEntities`, `area+0x728`), with MinimapIcon data and the stat. It is
  reachable two ways without new offsets: scan `SleepingEntities` (`ScanSleepingEntities`, dev command `sleeping`) for `MinimapIcon.IconName`
  `RareMonsterAlive|UniqueMonsterAlive`, and the plugin's own awake scan already lists such an entity at any distance because
  `MinimapPointer.Drawn` is true for a non-character with an icon (`EntityCatalog.Listing.cs:514-574`). If neither shows a far rare, the marker vector
  above is the remaining source (read entity pointer at +0x70 and row at +0x00 for each 0xC0 element).
- **UNSURE:** whether far rares are in the sleeping map or only the awake one, and the 0x8C bit's meaning. Live in a map: `sleeping` dev command and
  the awake list with a rare 300+ cells away; read the marker vector once and compare counts.

## Code-field signature lines (made with `signatures.py make`; one signature each, the catalog wants two from different functions)

| Field | RVA | Signature (^ = the field) |
|---|---|---|
| Pin in-progress byte +0x334 | 0xB882C4 | `88 91 ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 8B 4F ?? 80 B9 ^ ?? ?? ?? ?? ?? 74 ?? 41 B1 ?? EB` |
| Pin held-state flag +0x347 | 0xB88246 | `80 B9 ^ ?? ?? ?? ?? ?? 74 ?? 0F B6 89 ?? ?? ?? ?? EB ?? 0F B6 81 ?? ?? ?? ?? 0F B6 C8` |
| Pin held-state value +0x346 | 0xB8824F | `0F B6 89 ^ ?? ?? ?? ?? EB ?? 0F B6 81 ?? ?? ?? ?? 0F B6 C8 80 E1 ?? 24 ?? 02 C8 80 F9 ?? 0F 85` |
| Pin EndgameMaps index byte +0x32D | 0xB5E1BF | `38 83 ^ ?? ?? ?? ?? 75 ?? 80 BB ?? ?? ?? ?? ?? 74 ?? 33 C9 E8 ?? ?? ?? ?? 48 85 C0` |
| World pin current-area +0x31C | 0xB5F04C | `45 38 BE ^ ?? ?? ?? ?? 75 ?? 45 38 BE ?? ?? ?? ?? 74 ?? 49 8B 8E ?? ?? ?? ?? 48 85 C9` |
| World pin ghost marker +0x31D | 0xB62EE8 | `80 BB ^ ?? ?? ?? ?? ?? 0F 84 ?? ?? ?? ?? 44 8B 3D ?? ?? ?? ?? B8 ?? ?? ?? ?? B9 ?? ?? ?? ?? 80 BB ?? ?? ?? ?? ?? 0F 44 C1` (also 0xB5F055: `45 38 BE ^ ?? ?? ?? ?? 74 ?? 49 8B 8E ?? ?? ?? ?? 48 85 C9 74 ?? 48 83 C1`) |
| Marker vector begin +0x18 / end +0x20 | 0x214E880 / 0x214E884 | `48 8D 45 ?? 48 89 44 24 ?? 48 89 74 24 ?? 4C 8B 5F ^ ??` / `4C 8B 5F ?? 48 8B 5F ^ ?? 0F 28 44 24 ?? 66 0F 7F 44 24` |
| Session +0x21B0 (manager) | 0x212DB09 | an immediate (`add rcx,0x21B0`), no displacement: anchor on `E8 ?? ?? ?? ?? C7 87 E0 21 00 00 23 00 00 00` at 0x212DB10 |

(Each needs a second signature from a different function and `check` on the archived builds before it goes into `catalog/code-fields.txt`; the session
+0x21B0 and +0x2318 (waypoints set) are also reached only through immediates/`add`.)

## Still UNSURE

1. That +0x31D is "last waypoint used" (writer of `[GameRoot+0x90]+0x590` not found); one live dump of +0x31C/+0x31D across pins.
2. Any red art for Hall/Hive pins; whether the server sends a flag beyond the status byte (state 2 never seen live).
3. The Arbiter kill counter's element; the Grand Expedition pin's element (needs the ocean revealed).
4. Whether far rares are sleeping entities, awake entities, or only markers; the 0x8C entity bit.
