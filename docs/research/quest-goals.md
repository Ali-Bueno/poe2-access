# Where a quest step leads (game tables, 0.5.5f, 2026-11-14)

The scanner's Quest category took its targets from the tracker's words (`QuestMatcher`). In the Lost City the tracker said
"Encuentra el Santuario en el corazón de Keth" and the exit back to Keth became the target: "Misión. Keth, 245 pasos", and the
guide walked the user back to the stairs he had come down (play log of 2026-11-14, 11:04). The lost hint was right all the
while (the user: "el sonidito sí sonó en el sitio correcto"); only the Quest category was wrong.

## What the tables say (MEASURED with `tools/research/gamedata/dat.py`)

- `QuestStates` (1491 rows, 208 bytes): `Order` +0x10, `FlagsPresent` +0x14 (keys into `QuestFlags`), the tracker's text
  +0x59 (lines apart by "\n"). A quest's active state is the one of lowest `Order` whose flags are set, so a step ends when
  the state of the next lower `Order` becomes true.
- `WorldAreas.FlagOnEntered` +0x3C: the flags entering an area sets (`Visited-G2_4_3` on `G2_4_3`).
- So **a step whose next state asks for an area's entered flag ends on entering that area.** BurnTheWaterGoddess: order 10
  "Find the entrance to Keth buried somewhere in the sands" → `G2_4_2`; order 9 "Find the Sanctum at the heart of Keth" →
  `G2_4_3`; MudBurrower order 4 → `G1_3`; TreeOfSouls order 31 "Travel through Clearfell to the Grelwood" → `G1_4`. 353 of
  the 1408 states with tracker text have such a goal.
- `WorldAreas.Connections` +0x16 (row indexes into the same table): `G2_4_2` → `G2_4_1`, `G2_4_3`. 112 areas have any.
- `QuestStates.MapPinsKeys` → `MapPins.WorldArea` is where the world map draws the quest's pin: the area the step is done
  in (`G2_4_2` for the step above), not where it leads. Not used.

## What the mod does

- `tools/Poe2UiExtract quest-goals` → `catalog/quest-goals.json`: per language, tracker line → goal areas (a line whose
  states disagree is left out: 6 to 8 a language), and every area's connections. Columns found by content and checked
  against the two Keth steps before anything is written; launcher step "quest goals" (optional). No table in zh-CN.
- `QuestGoalCatalog.GoalsOf` (the tracker's lines, the client's language, English behind it) and `StepsToward` (the areas
  next door on a shortest way to a goal). `EntityCatalog.QuestLeadsTo` names them as their exits are named
  (`LandmarkTable.AreaNameOf`) and logs "Quest step leads through: …" once per objective and area.
- `QuestMatcher.Targets(leadsTo)`: when the tables name the step's exits, those exits are the targets (the game's own or
  the radar table's tile, seen or not) and no other exit is, whatever the text mentions; characters, bosses and objects the
  text names stay targets. With nothing from the tables, the words decide as before. An exit not seen yet is not listed, as
  before: it is what the lost hint leads to.

Unit tests (`QuestGoalTests`, `ExplorationHintTests`); not heard in a game. UNSURE: a quest whose states branch may have a
next state that is not the one the player reaches; the log line above tells which exits were taken.

## A step done in another area (2026-11-25)

Away from the step's area the HUD shows a sentence of its own, not the quest's: ClientStrings `QuestTrackingGoTo1..3`,
"Viaja a {0}", "Viaja a {0} o {1}", "Viaja a {0}, {1} o {2}" (German "Reist nach: {0}", Korean "{0}(으)로 이동하기"). In Clearfell,
with the Farmlands' step, the tracker read "Viaja a Tierras de cultivo de Ogham" (the table's line has "las"), no table knew
it and the Quest category had no exit: 100 such lines in one log. `quest-goals.json` now holds `travel` (the sentences per
language) and `areas` (the connected areas by name); `QuestGoalCatalog.TravelGoalsOf` reads the areas out of the sentence and
only an exit straight to one is the quest's (`NextDoor`). At first the exit on the way counted too ("hacia tu misión, El
bosque singular" with the step four areas beyond); the owner: a long walk nobody makes with a waypoint, the quest is to be
told only by the area it happens in. The committed file was of 2026-11-14, without the `quests` part the code reads since 2026-11-19; regenerated (step v3).

## A way on never passes a town (2026-12-17)

In The Spires of Deshar the tracker held Ascent to Power's "Use the Desert Map to travel to the Trial of the Sekhemas"
(goal `G2_13`). The Spires' only connection is the Path of Mourning, so `StepsToward` gave it, on a walk through Deshar to
the caravan and its desert map. A waypoint stood six steps off, and the player followed the Quest category back and forth
twice. `Distance` no longer goes on from a town further off than next door, so a goal past one gives no step, because
that trip is a waypoint's, as the owner ruled for the HUD's "Travel to" lines above. A town next door is still gone
through (Deshar points at the caravan, whose desert map goes on), a town that is itself the goal is still reached, and
from a town its own stops are next door. Over the whole table only ways through a town change. A town is an Id ending in `_town` (any case). The seven connected
towns of `quest-goals.json` all do, and the extractor finds the tables' own town flag by the Ids holding "town".

## An exit whose path says "Portal" (Mawdun Quarry, 2026-11-16)

The owner, by the way down to the Mawdun Mine: the reader named it "Portal: Mina Mawdun" and the scanner's quest goal led
to a place with nothing to use ("Llegaste a Mina Mawdun", no prompt). The way down is the quarry's crane,
`Metadata/Terrain/Gallows/Act2/2_10_1/Objects/QuarryCrane_ExitPortal` (entity dump of his session): an AreaTransition
component naming G2_10_2 "Mina Mawdun" and no Portal component, in play and meeting the quest (Targetable +0x69 and
+0x6E both 1). Its path holds "Portal" and not "AreaTransition", so the classifier filed it as a portal in Waypoints.
Two things followed: the exit was not in Exits, so the tile exit of the same name (the centre of the crane's tile
pieces, `EntityCatalog.Tiles`) was not dropped as a copy; and the quest's "leads through" pass takes only Exits of kind
exit, so the Quest goal was that tile point, not the crane, and the beacon arrived there (`Beacon.ArrivalWorld`, 150
world units, from the point as it is).

Now an entity is an exit when its path holds "AreaTransition" or it has an AreaTransition component and no Portal
component (`ExitEntities`, used by the scanner and the radar); the players' and the map device's portals
(`MultiplexPortal`) have a Portal component and no AreaTransition (dumps of 2026-11-05 and 11-07). The crane is then
"Nueva salida: Mina Mawdun", the tile copy within 250 cells is dropped, and the goal leads to the crane itself. Built
and unit-tested; not heard live yet.

## An escort held out of play: Asala at Halani's gates (2026-11-16)

The quest "Encuentra una forma de abrir las puertas con Asala" has the player walk with Sekhema Asala
(`Metadata/Monsters/NPC/MarakethMatriarchGate`, a monster with NPC, InteractionAction and MinimapIcon "NPC") from gate to gate.
An entity dump at the boss beside her: friendly, Targetable in-play `+0x69` = 0, attackable 0, quest state 1. The in-play flag
is how the scanner leaves out an NPC's story variants, so she was never listed and the beacon had nothing to lock on.
A story variant set aside never moves; Asala walks. So a character out of play is listed once it has moved more than half a
step from where it was first seen in the area (`WalkingCharacters`, kept until the area changes). Such a character is an
escort to the beacon (`EntityCatalog.IsEscort`): reaching it does not release the lock. Beside it the ping is quiet, with
"Asala, aquí" said once. It pings again when she is three steps ahead. A second press of the chord releases it.

### When an escort rings (2026-12-17)

In Jiquani's Machinarium, summoned Alva was first out of play, then offered advice with the overhead
marker. After the conversation the tracker requested a small soul core and the target was plain Alva
(06:57:33). A character's earlier movement could keep the quest bell active for the entire area.
Keep that movement history for the scanner and beacon. For sound, discard movement during the marker
and wait for a new half-step, allowing 1.5 seconds between moves. A Quest list match alone can come
from a retained step or a HUD hint. Require the current objective to name the NPC for a tracker-only
bell. A real marker still rings. Tested with a simulated sequence based on the dialogue log.
Live 07:03:36: the Trialmaster (663) was listed in Quest and NPCs for the challenge objective,
without a marker. No NPC bell played. The nearby lift switch had its separate quest object sound.

## A mechanism the escort works: the Halani Gates' cranks (2026-12-15)

The owner, live, in "Pelea para abrirte camino hasta la segunda puerta y ábrela": the guide led to "Mecanismo de la puerta"
(play log 13:33:59, "Llegaste a Mecanismo de la puerta"), the button was pressed 46 times with nothing targeted, and the
crank was taken for the wrong one ("pude encontrar el tercero, pero no el segundo"). Asala stood 139 steps back, at the
first gate, after two deaths; nothing said so.

What the game's files say (1.0.0, build 27379638; `.ot` and `.arm` of `metadata/terrain/gallows/act2/2_3/` and
`metadata/questobjects/four_act2/gates*`, read with `tools/research/gamedata/dumper`):

- `Metadata/QuestObjects/Four_Act2/Gates_Switch` (room `unique/bridge_1`) and `Gates_Switch2` (`unique/bridge_2`), both
  "G2GateMechanism": no Targetable, minimap icon `GateMechanismActive`, `GateMechanismInactive` once `activated=1`. There are
  two cranks, not three: the third gate (`Gates_Gate3`, room `unique/boss_endcap`) has `G2_3_Gate3Trigger` and the boss.
- `Metadata/Terrain/Gallows/Act2/2_3/Objects/SummonAsala` ("Invoca a Asala", icon `QuestObject`, in `bridge_1` alone) is the
  one thing the player uses; it is untargetable once `activated=1`. She does not exist in the area before it.
- `MarakethMatriarchGate.ot`: states `path` and `follow`, and `on_effect_start_EASAsalaGateCrankPush` sets her on her
  target: she turns the cranks.
- Checkpoints: 4 at the entrance, 1 in Lim's arena (`unique/dune_pocket_miniboss`), 2 in `bridge_2`, 3 in `boss_endcap`.
- Guides (definitivguide.com's Halani Gates page, conquestcapped.com's speedrun guide): respawning at a checkpoint brings her
  to the player. Forum threads 3602454 and 3617989: she may stop following after a death or a town trip between the first
  two gates, cured by going back to the last checkpoint. UNSURE: what makes her follow is the server's; the client's files
  do not hold it.

What the mod does:

- `EscortWorks` (pure) names the two cranks and their worker by file. The worker is listed from first sight, standing or
  walking, and is an escort to the guide.
- Reaching a crank says who works it and where she is (`Beacon.Reached`): "Llegaste a Mecanismo de la puerta. No lo usas
  tú: trae a Sekhema Asala, 97 pasos, abajo a la derecha"; with her within 6 steps "Lo acciona Sekhema Asala, que está
  contigo"; with no worker in the area "lo acciona quien te acompañe, y no hay nadie contigo".
- While a crank is left to turn, her going out of reach (1300 world units, about a screen, where her ring stops:
  `DeployedObjects.RangeWorld`) is said once, "Ya no va contigo: Sekhema Asala, 14 pasos, abajo", and again only after she
  has been within half that (`EscortNarrator`, under the discoveries setting).

Unit tests (`ListingTests.WhatTheEscortWorksIsHersAndHerPartingIsSaidOnce`); not heard live.

## A step the tracker moved past: Jiquani's Machinarium's stone altars (2026-11-19)

The area holds four `Metadata/Terrain/Gallows/Act3/3_6_1/Objects/KeyPedestal_{Entrance,Landmark,Exit,Boss}`, all "Altar de
piedra" (minimap icon `StoneAltarTall`), each taking a Small Soul Core (a quest item, `…/QuestItems/…`, in the main
inventory). With the first core the tracker said "Coloca el núcleo de alma pequeño en el Altar de piedra"; once it was
placed it said "Adéntrate más en el Taller de máquinas", and a second core picked up did not bring the step back, so the
next altars were no quest object (the owner: "el primero sí lo tuvo"). A used altar turns untargetable and leaves the
listing. `CarriedQuestSteps` keeps the steps an area instance showed that name a quest item carried then, and while such
an item is carried again adds them to the tracker's texts for `QuestMatcher`; they are kept with the area in
`AreaMemory` (a trailing list, so older files still read), so a host restart does not lose them.The step needs no sighting either: `quest-goals.json` now holds `quests`, per language every tracker line of each quest
(`QuestStates` grouped by `Quest`; launcher step "quest goals" v2), and `QuestGoalCatalog.QuestLinesOf` gives all the lines of
the quests the tracker's lines belong to (a line of two quests gives none). Of those, the ones naming a carried quest item
join the texts. In Spanish the Act 3 quest has 60 lines, two naming the small core ("Coloca el núcleo de alma pequeño en el
Altar de piedra", "Registra el Taller de máquinas de Jiquani para encontrar un núcleo de alma pequeño con el que abrir la
puerta"). Unit tests only.

The Molten Vault (2026-11-19) has a stone altar too, `Metadata/Terrain/Gallows/Act3/3_9/Objects/KeyPedestal_02`, for the
Frost Core ("Núcleo helado", a quest item); its quest's lines name neither ("Despeja la Cámara fundida", "Derrota a Mektul…"),
so no step could make it the quest's and it went unheard. The game's own name for such altars is `KeyPedestal` (the
Machinarium's four as well): a targetable one sounds as a quest object while any quest item is carried (`KeyPedestals`); a
used one turns untargetable (`activate=1`) and leaves the list. Unit tests only.

## Aggorat's Sacrificial Heart and Dagger (2026-11-21)

The owner carried the Corazón sacrificial ("Sacrifica este corazón en el lugar de ritual apropiado para recibir dos puntos de
habilidades pasivas de set de armas"); no quest step names the place, so nothing led there. Seen live at the place: the
quest item **Daga sacrificial** (`Metadata/Items/QuestItems/Gallows/Act3/AggoratDagger`, "Necesaria para sacrificar
ritualmente un corazón en el lugar apropiado") on the ground, the object "Colocar corazón sacrificial", then "Apuñalar
corazón sacrificial", then "Has recibido 2 puntos de habilidad pasiva de set de armas". The radar table names the tile
`AggoratOuterArena_02` "Sacrificial Dagger (+2 Passive)"; its file name made it a boss room, said "Sala del jefe:
Sacrificial Dagger" in English.

- `item-names` now extracts quest items too (BaseItemTypes ids under `Metadata/Items/QuestItems/`, keyed `QuestItems/<tail>`),
  so a label naming one reads in the game's language ("Daga sacrificial (+2 puntos de pasiva)") and is no boss's arena
  (`LandmarkTable.IsQuestItemName`).
- An object the game names after a quest item the player carries ("Colocar corazón sacrificial") sounds as the quest's
  (`KeyPedestals.TakesCarried`). Unit-tested; not heard live yet.

## Places that take a quest item (2026-12-12)

The Knight's Sword (`QuestItems/Gallows/Act1/KnightsSwordQuest`, "It yearns to be returned to its rightful owner") is on no
tracker. It goes to the Knight's Grave in the Cemetery of the Eternals, object `1_7/Objects/KnightGraveSword`, "Return the
Sword", 30 cells from its Epitaph. The world map's pin names the place "Knight's Grave"; the banner on walking in says "The
Oathsworn". User `oasis1701` ran past it on two maps and the scanner never listed it: it has no icon, so it waited to be seen.

- Its `.ot` file has `required_quest_flag = "KnightsSwordHeld"` in the Targetable block, so it is in play only with the sword in
  hand. `KeyPedestals.Is` names it now, and it is under Quest from the moment the game loads it (heard at 11 steps, 00:13).
- For a sighted player the same file lights a beam over the grave within 110 cells while the sword is carried (`ControlZone`,
  `sky_beam.ao`). The mod says it once at that distance, "Return the Sword, your quest, 12 steps, up left"
  (`KeyPedestals.IsNews`, `DiscoveryNarrator`).
- Objects are not remembered once the game unloads them, and the grave left the list some 25 steps on. It stays now while a quest
  item is carried (`KeyPedestals.IsKept`); one used, or gone when the player is back beside it, is dropped. The lost hint leads to
  the tracker's goal before it (`FirstGoal`).
- The same goes for an object named after the item carried (`TakesCarried`, the Sacrificial Heart's altar). Not for the
  `KeyPedestal_*` altars, which count as the quest's with any quest item in the bag. Crimson Copper is one and is carried for long
  in 1.0, so an unused altar would stay listed all over its area.
- All 10,378 `.ot` files were read for such flags (a name ending in Held). The Targetable block of two more objects to use has
  one: `3_2_1/Objects/WaterwaysUnlockControl` (`VaalCrystalHeld`), added too, and `4_2_2/Objects/KaruiPrisonStatue`
  (`Act4DannigRuneSpikesHeld`), which the mod lists as a barrier and was left as it is.
- Others have the flag on InteractionAction only, so they can be targeted without the item: `3_town/Objects/SunkenDoor`,
  `3_6_2/Objects/MachinariumGeneratorButton`, `3_16/Objects/SacrificialHeartDestroy`. Not added, as any quest item carried
  would make them the quest's.
- `EntityCatalog.IsAreaOwnObject` matches the interludes only: their folders are named as the area (`P2_1`), the campaign's
  are not (`1_7` for `G1_7`). Widening it would take in ambush coffins, ballista buttons and puzzle statues.

## The world map's quest marker (2026-11-27)

A player on a DualSense, in Clearfell Encampment with "The Mad Wolf of Ogham" ("Infiltrate the Manor beyond the Village") and
"Grave Tidings" open, heard the Quest category lead to the Clearfell exit (log "Quest step leads through: Clearfell (from
G1_town)"), the start of an eight-area walk, and asked whether the waypoint map shows where the quest ends. It does. A
sighted player sees an exclamation mark over Ogham Manor's "?" pin on the Quests map and on the Teleport map, and the
active waypoint of The Manor Ramparts right under it. With the quest list open (Square), the focused quest's mark turns gold
and its pin gets a blue ring. Grave Tidings has no mark. The map legend calls the mark "Quest Location" (ClientStrings
`WorldScreenLegendQuestMarker`, `MapLegendQuestLocation`). The player chose to hear the mark on the place under the
cursor, a look at the marks with their nearest waypoint when the map opens, and the place a quest of the list is marked
on; built 2026-11-28 (`UiSemantics.QuestMarks`, `MapPinNarrator`, [controls](../controls.md)).

MEASURED live, Act 1 Teleport map, with two `dump visible`, `datkeys` and `hex` (list closed, then open on the quest, then
closed again):

- The marked "?" pin is G1_15 (MapPins `G1_15` at the element's +0x2D0, WorldAreas at +0x2E0). The pin right under it is
  G1_14, known, entered and waypoint active; the one to its right G1_13_2, the same.
- No element is drawn where the mark is. The mark belongs to the pin's own picture.
- +0x31A is 1 on the four G1_15 pins (`G1_15`, `_Underground`, `_Candlemass`, `_IronCount`) and 0 on the other 48 pins the
  visible dump lists (the pin layer has 94). G1_15 is also the act's only area never entered, so the byte may be the mark or
  the "?" picture. It is the mark: on 2026-12-12 it was 1 on Hunting Grounds, entered, and on Ogham Village, never entered, the two
  areas the quests in hand marked ([evidence](evidence/map-pin-state-2026-12-12.txt); 1.0 keeps it at +0x32A). Before that it was to be settled by one `hex` of the G1_15 pin once the Manor has been entered: orders 3 to 6 still pin
  G1_15, so the mark stays while the "?" goes. Outside +0x318 to +0x31F no plain byte or field sets G1_15 apart from G1_14 and
  G1_13_2 (the UTF-16 scraps in its first 0x400 bytes are stale memory).
- +0x31C is 1 on `G1_town` alone, where the player stood, so it is the current area.
- Opening the list and focusing the quest changed no byte of G1_15, G1_14, G1_13_2 (0x400 each) or of the act's canvas
  (0x600). The ring and the gold come from the list's side and were not found.
- The crosshair at the top of the list is `gamepad_Toggle_mode_button`. Its popup's header is "Active" (ClientStrings2
  `Active`). What it toggles is UNSURE; ClientStrings has `ConsoleActionRecenter` "Recenter" and no string to track, pin or
  locate a quest.
- The mod reads that header after the focused quest, "The Mad Wolf of Ogham, button, 1 of 12, … Infiltrate the Manor. Active,
  unavailable", which sounds as if the quest were the active one. It made the player ask how to set an active quest. A
  bug to fix: the header belongs to the toggle, not to the quest.
- The session's D-pad route on the Teleport map reached neither Hunting Grounds, Ogham Village, The Manor Ramparts nor
  Ogham Manor (log, 23:06), so a pin far from the cursor is hard to reach without directions.

MEASURED live, the key chain the mod reads (`hex`, `datkeys`, list closed):

- Each quest button of `quest_selector` (selector > frame > list > button) keeps a dat key to its Quest row at +0x2C8 and
  one to the QuestStates row of the step it is on at +0x2D8. The Mad Wolf's: `TheIronCount`, the order 7 step. The ten
  finished quests' +0x2D8 is empty; the separator between active and finished has no key.
- A loaded QuestStates row keeps the file's layout: +0x45 is (count, pointer) to 16-byte keys. The Mad Wolf's step had
  one, MapPins `G1_15`; Grave Tidings' step count 0.
- A loaded WorldAreas row's +0x16 is (count, pointer) to bare 8-byte pointers at WorldAreas rows, with no file beside them:
  G1_15's one item was G1_14's row (rows 0x2E0 apart in memory, the file's row size). The mod takes a neighbour only when
  it is the area of a pin the shown map draws.
- Still open: QuestStates +0x71, a second list of MapPins keys on 285 rows, whose meaning is unknown.

MEASURED from the tables (a scratch copy of `tools/Poe2UiExtract`, 0.5.x):

- `QuestStates.MapPinsKeys` is at +0x45, a list of MapPins keys. Found by content, since every key lands in MapPins and the
  pins' areas match the steps' places (GraveyardFight gives G1_7, G1_8 and G1_9). TheIronCount order 7, "Infiltrate the
  Manor beyond the Village / Find Count Geonor", gives MapPins row 90, `G1_15`, the pin the live map marks. Orders 3 to 6 give
  G1_15 too.
- Grave Tidings (`RitualGroupLeague1`) has no pin, nor do the other ten `RitualGroupLeague` quests, the endgame Ritual, the
  class quests, Incursion or Act 5. Of the 1408 states with tracker text 645 have a pin, side quests among them
  (GraveyardFight, 23 of 23).
- No main or side flag was found in the Quest table. A quest seems to get a mark when its state has a pin. UNSURE: the
  client's code was not traced.
- The bundles hold no `.ui` file of the world map. Among the textures under
  `art/textures/interface/2d/2dart/uiimages/ingame/worldmap/` are `worldscreenareanodequest.dds` and
  `areanodeunknown.dds`; which one draws the mark is UNSURE.

After a game patch (the player expects v1.0 in about two weeks from 2026-11-27, with quests changed), the launcher runs `quest-goals` again on the new
build (`GameDataStamp`). The extractor finds its columns by content but judges them on two BurnTheWaterGoddess states by
their 0.5.5f English text, Order and goal (`QuestGoalExtractor.KnownStates`). If the patch rewords or reorders those two, the
step fails and writes nothing; it is optional, so the 0.5 catalog stays. Then a v1.0 tracker line that changed matches
nothing and the Quest category falls back to the tracker's words, while a line kept word for word whose quest moved still
leads where 0.5 led, which is worse than silence. The marks avoid that weakness. They are read from the game's loaded rows, the button's
step and that step's pins, so v1.0's quests are read as v1.0 has them, and no catalog or quest wording is involved. What a
patch can move is the layout. The button's keys are a `DatKeySite` found again by the Quest table's name, the step's key
follows the quest key, and each pin key is checked to name MapPins. `QuestStates.MapPinsKeys` and
`WorldAreas.Connections` are followed by `dat-columns` (`DatContentColumns`), found by content with no named row: the
connections as the row list whose links mostly run both ways (247 of 252 on 0.5.5f; the table's other row list, none),
the pins as the MapPins key list filled on the most rows, at least 200 and twice the next (645 against +0x71's 285). Both
are optional, so a patch that blurs them costs the marks only. A read that does not check out says nothing.

### Made safe to merge (the owner's review, 2026-11-28)

A second reader went through the branch before it was merged; what it found is changed on top of it:

- **"No active waypoint near it" could be false on a healthy game.** The walk between areas keeps only the areas whose pin
  the map shows, so an area in between not shown yet, or a list that did not read, ended it short. It is said only of a
  walk that left nothing out (`Neighbours`' `whole`); otherwise nothing is said of waypoints, as on a travel map.
- **The step's key failed with nothing said.** It follows the quest key's proven move, so a patch that parts the two
  made every quest look finished. The list keeps its quests in hand first, then a separator that holds nothing, then the
  finished ones (the Interlude's list on 0.5.5h: four, the separator, five): when a list has quests before its separator
  and none reads a step, on two different lists, it is said ("el paso en que está cada misión de la lista del mapa del
  mundo, así que el mapa no dirá ningún lugar de misión"). Each list logs `Quest marks: 3 quests in hand of a list, 3 on a
  step, 1 marking a place` once, which also tells a mark the game does not draw from one the mod did not read.
- **The pin list could be the wrong one.** `QuestStates` holds a second list of MapPins keys (+0x71) that passes every
  check the plugin makes; it lost to +0x45 by 2.3 to a threshold of 2. The extractor now takes the fullest only when no
  other list of pins lies nearer where the column was measured, else none, and the plugin judges its own offset.
- **`QuestStates.RowSize` was never written** by the extractor (its table has only an optional column, and the row sizes
  were listed from the others): with the column not found, the plugin could not judge its offset and would have said
  "some readings may be wrong" at every start. The sizes are listed from every column's table. Run on the installed
  game (26744644), the branch's extractor wrote 37 entries, without it; the changed one writes the 38 of the shipped file.
- The key lookup that learns runs only on a button where the list keeps them (quest_selector > frame > list > button),
  and one reading of a canvas's marks and shown areas serves a second: the focused quest asked for the whole map every
  150 ms.

Live with these changes, 2026-11-28 (0.5.5h, build 26744644, unattended):

- **hairin (Huntress 4, Clearfell Encampment), Act 1's Teleport map.** On opening: `Quest marks: 3 quests in hand of a
  list, 3 on a step, 1 marking a place`, `Layout: quest marks where measured`, and "Lugar de misión: Secretos en la
  oscuridad, El bosque singular, Sin visitar. Transportador activo más cercano: Sierraclara, a una zona, abajo a su
  izquierda en el mapa". The screenshot agrees: a gold exclamation mark over the "?" pin at the top right, the one blue
  waypoint below it to the left. The list: "Secretos en la oscuridad, marcada en El bosque singular, botón, 1 de 7, …",
  and "Legado de los precursores" and "Presagios sombríos" with no place, with no "Activo, no disponible" after any. The
  cursor on the place: "El bosque singular. Nivel de monstruos: 4. … Lugar de misión. Sin visitar".
- **kehgan (65, the refuge), the Interlude's and Act 4's maps.** `Quest marks: 4 quests in hand of a list, 4 on a step, 0
  marking a place` and nothing said, which is right: the game draws no quest mark there. What looked like an orange "!"
  beside El cruce de Khari in a half-size capture is, cropped at full size, a glowing pillar: the icon of that area's
  "Santuario fundido, Evento notable con mejora", which the pin's own reading says. Its ritual quests ("Completa rituales
  en estas áreas: …") mark no place on either character.

Not heard: "no active waypoint near" (a mark more than six areas from any waypoint) and the loss warning, which need a
game no test here can make; the first is unit-tested (`QuestMarkTests`), the second is the witness rule every other part
uses.

### The caravan's stops and Lightless Passage (1.0, 2026-12-17)

A player on the desert map heard "Quest marker here: A Crown of Stone, Ascent to Power" on nearly every stop, and the map
opened with "Quest markers: The Ardura Caravan". The game drew a mark over the stops the quests named and no other. Its
popups named "A Crown of Stone" on the Valley of the Titans' stop only, and later its mark byte and two screenshots put
marks over the stops of Traitor's Passage and the Trial alone. The tables and the live checks
are in the [evidence](evidence/desert-map-marks-2026-12-17.txt).

- **The eleven stops are pins of the caravan's own area.** Each MapPins row `G2_town_marker_*` has the WorldAreas key
  `G2_town` and its destination's name ("Valley of the Titans"). A step names the stop itself (PryTheFlameRuby order 9
  names `G2_town_marker_titans`), and the mod kept marks by area, so every stop matched every step that named any stop.
  A stop is now a pin of a town's area under another name than the town's, the test that already kept "Town" off its
  popup. It is the only kind of pin that test catches on 1.0. Its mark is kept by its own MapPins row and named by the
  stop (`QuestMarkPlaces`). Every other mark stays the area's, as Act 1's four G1_15 pins showed.
- **An area's own pin is the one that lists the area.** The column after a pin's area key lists the areas it stands for,
  the list the game finds the player's own area in (map-marks.md §1). All 94 pins with their area's Id list it, and so do
  four keyed under another Id, Lightless Passage (`G2_Abyss_Intro`, area `Abyss_Intro`), The Well of Souls, The Temple
  of Chaos and Act 5's town (`G5_Town`, area `G5_town`). No stop, recruit or thing within an area lists its area. A
  mission (Fortified Gate, `G2_Conquerors_Quest_Mission5`) has no area key and takes its area from the list, so the list
  is counted only beside a key, and a mission's state stays untold as before. The mod took only a pin of the area's Id,
  so Lightless Passage, marked for "The Well of Souls", was never said, nor whether its waypoint was active.
  `MapAreaStates.IsAreaPin` now decides it for the marks, the area's state, the last-waypoint marker and whether a
  hovered pin reads the areas behind it.
- **The game's own mark checks the mod.** The dev command `mappin` logs the shown pins whose state byte 2 is set beside
  the places the mod marks, and a screenshot was taken with each. On the desert map the game drew three gold marks, over
  the stops of Traitor's Passage and the Trial of the Sekhemas and over Lightless Passage, and the mod opened with those
  three. On the Act 2 map it drew four, the same three and Fortified Gate, and the mod named the four. The Act 2 map
  draws the caravan's stops too, dimmed, each over the place it travels to, and its cursor does not land on them, so
  the Trial's own area pin said no mark though the stop's was drawn right on it. The player chose to hear it there, so a
  pin that is no stop also carries the mark of a marked stop of its name or its area's (`QuestMarkPlaces.MarkOn`).
- **A mission under the cursor leaves the canvas's hovered key empty.** With the cursor on Fortified Gate (a Conquerors
  mission, `G2_Conquerors_Quest_Mission5`, marked for "A Call to Arms"), `mappin` read no hovered pin twice, and no field
  of the canvas or the map panel within 0x1000 bytes pointed at the mission or held its key; the canvas held only the
  current area's key (+0x358) and the compass rose's. So nothing was ever said after a mission's popup, its marker
  included (90 mission popups in the logs since 2026-12-14). The popup's title is the mission pin's own name, so while
  the canvas keeps no hovered pin the mod takes the one shown keyless pin, not its area's own, whose name the popup
  shows (`UiSemantics.MissionInPopup`, `MapPinPopups.ByTitle`), at most every 250 ms. At the end of the 700 ms
  settling period the narrator waits for a fresh title check to avoid naming a previous mission. A mission says only its marker
  after its popup, as "Quest marker here: A Call to Arms"; heard live on Fortified Gate, and nothing added on Bandit
  Caravan and Serpent Clan Stronghold, which no quest marks.
