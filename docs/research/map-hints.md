# Navigation hints GGG placed in the campaign (patch 0.5.0)

What a sighted player reads off the world, and what the mod can get of it (2026-11-05, 0.5.5e). The radar's own reading
of the map is in [radar](../radar.md). Every area, act by act: [map-hints-by-act](map-hints-by-act.md).

## What the mod says

`MapHintNarrator`, with the cues listed by hand in `catalog/map-hints.json`; dev command `maphints` lists what was found.
Walking within 60 cells of a cue (the ground the mod counts as seen) it is said once, again only 200 cells on
(`MapHintMemory`: the Grelwood's mushrooms are one patch). Every story sign is said, with no row needed. The cues that run
somewhere (bold) are trails, below.

| Cue | Area | Found by | Leads to |
|---|---|---|---|
| Dead cattle | Clearfell, Hunting Grounds | model `DeadBull_01`; entity `Objects/DeadBull` near | the boss room |
| Mushrooms | Grelwood | model `FungiCluster`, listed at arrival | The Grim Tangle |
| Glowing roots | Grelwood | entity `Objects/TreeRoot`, near | the Tree of Souls' tile |
| **River** (trail) | Grelwood | tiles `RedvaleRiver/`, `WideRiver/`, `Woods_WideRiver/` | The Red Vale |
| **Burrower's trail** | Clearfell | tiles `Mudburrow/trail` | Mud Burrow |
| **Road** | Hunting Grounds | tiles `Woods/Road/`, `Woods/CliffRoad/` | Ogham Farmlands, the end no bramble closes |
| **Road** | Ogham Farmlands; Ogham Village | tiles `RoadFields/RoadEdge/Road`; `.../RoadOpen` | Ogham Village; Renly's workshop |
| **Swarm** | Hunting Grounds; Freythorn | the ritual altar's `current_state` reaching 3 | Freythorn; the nearest altar left, then the boss |
| **Maraketh seals** | Traitor's Passage | objects `Act2/2_2/Objects/WallSeals` | Balbala's arena |
| Spears stuck in the ground | Vastiri Outskirts | entity `Act2/2_1/Objects/CorpsePile` (only in rooms `pointer_01..03`), near | the way the spears point (below), then the boss room by the mod's own route |
| **Trail of blood** | Aggorat | models `RandomBloodScatter/decalRandom_Line_` (125, only the `sacrifice_*` rooms, the boss's and an idol's), listed at arrival | the boss |
| **Power line** | Jiquani's Machinarium | entities `Act3/3_6_2/Objects/GlyphPowerLine*` (only the 10 Forgeway rooms, the boss's office and a landmark) | Jiquani's Sanctum |
| **Pillar bases** | Deshar | tiles `Desert/Pillars/Base/PillarBase` (the only ones with edge `pillars_base.et`) | the boss |
| Lit hanging lamps | Deshar | models `MarakethRuin/MarakethRuin_HangingLight` (8, only in the exit room), listed at arrival | the Path of Mourning |
| Four-way crossroad | Mausoleum of the Praetor | tiles `Mausoleum/Features/Crossroad_` (only the centre room) | the boss (within 45° of the start-to-centre line in 10 of 12 graphs, 90° in 12) |
| Bodies hanging from a tree | Sandswept Marsh | models `Village/HangingBody01` (3, only the Hanging Tree room, every graph), listed at arrival | the place itself |
| Hanging bells and animal bones | Hunting Grounds | models `Features_Cairns/danglebell_01` (only the two Crowbell rooms; seen live at 283,1207), at arrival | the Crowbell's arena |
| Broken carts by a hut | Ogham Farmlands | model `Village/wreckedWagon06` (only Una's room, ~115 cells from the lute), at arrival | Una's lute |
| Paved ruins | Keth | tiles `BuriedCity/Abyss/Bridge_St_01` (asked only by the exit room) | The Lost City |
| Clay pots by a great door | Buried Shrines | tiles `MarakethRuin/Features/Thickwall_BossTransition_01` (only the two boss-entrance rooms) | the boss |
| Bone arch | Bone Pits | model `Badlands/BoneCage.ao` (only the entrance room, turned 0° or 180°) | the boss |
| Green bile | Deshar | entities `Chests/CorpseChestCampsiteVastiriOutskirts` (3, only the two-rare room), near | the place itself |
| Leafy huts | Sandswept Marsh | models `CarverHuts/hut04.ao`, `hut07.ao` (one in each of the camp room's two variants), at arrival | the Orok camp itself |
| A rift in the floor | Temple of Kopec | tiles `Ziggurat/ziggurat_chasm_` (only the middle floor's chasm room) | the stairs up beside it (8 of 8 graphs); no goal: two tiles carry "Stairs Up" |
| **Mine rails** | Mawdun Mine | models `FarudinRails/CartTrack`, listed at arrival | the boss |
| **Chasm** | Volcanic Warrens | tiles `Islands/Tiles/CoralDungeon/Abyss*` | the boss |
| **Cracks** | Mastodon Badlands | doodads `AbyssNew/Scatter/g2_5_abyss` | Lightless Passage |
| **Paved street** | Drowned City; Utzaal | tiles `VaalExterior/SunkenStreet/`; `VaalExterior/Street/` | Apex of Filth; Aggorat's door, in Viper's room |
| **Gold channel** | Molten Vault | tiles `TreasureVault/GoldChannel` | the boss |
| **Coast** | Kedge Bay; Whakapanu Island | tiles `Island/ShoreLine/`; `TropicalIsland/Coastline/` | Journey's End; Singing Caverns |
| **Cliff by the sea** | Journey's End | tiles `Island/WalkableCliffOcean/` | the boss |
| **River** | Khari Crossing | tiles `SevenWaters/Tiles/River/` | The Galai Gates |
| Explorer camp | Infested Barrens, Jungle Ruins, Chimeral Wetlands | model `AbandonedExpedition/Camp` | the entrance, added to the scanner |
| Slithering snakes ("Ought to follow those snakes, see where they're headed", `CharacterTextAudio` `*_Gameplay_A3_162` and kin) | Jungle Ruins | entity `Act3/3_3/Objects/SlitheringSnakes` (6 per `Rooms/Fills/slithering_fill.tmd`, a fill tile, so no `.arm` names it), fleeing toward `exit_SnakePit_01.arm` | a trail to the Venom Crypts (2026-11-29; the sweep of `.arm` files had missed `.tmd` placements) |
| Burning effigies (each burned effigy's flames lean toward the boss: `SetEPKFloat4(…CarverWickerConstruct02_fire.epk, 'Wind_Attraction_Point', boss_loc_dir)` on state `burned`) | Azak Bog | `Gallows/Act3/3_7/Objects/BurningManEffigySmall` / `…Central` (room `feature_burningman_01.arm`), row `"after"` with `"state": "burned"` | a trail from the effigy to the Bog Witch's arena (2026-11-29; not seen live) |
| **Dreadnought's tracks** | Dreadnought's Wake | tiles `Desert/Oasis/Tracks/` (edge `DreadnaughtTracks.et`) | the exit the quest leads through (goal `quest`; the graph's last room `bossman`) |
| **Road** | Scorched Farmlands | tiles `RoadFields/RoadEdge/Road` (edge `RoadUnwalkable.et`) | the exit the quest leads through: the Blackwood or the Stones of Serle |
| **Frozen river** | Glacial Tarn | tiles `Maps/FrozenFalls/Tiles/LowerLedge/` (room set `GlacierRiverRooms.et`) | Howling Caves |
| **Power line** | Jiquani's Sanctum | entity `3_6_2/Objects/GlyphPowerLineLarge` (94, only in the entrance, `workshop_powerline_*` and the generator's rooms) | the Generator |
| Serpent Clan's mark (event 1390) | Keth | doodads `BuriedCityDecoration/QueenKabalaProps0*` (only in `level1_snake_*` and `unique_miniboss`) | Kabala's arena |
| Sign | anywhere | `StoryGlyph` icon | the exit of its name, if known |

A place's line is followed by the walk to where it leads, unless that is in view ("Reses muertas, el rastro de sangre sigue
arriba. Sala del jefe: …, 120 pasos, …").

## Trails (2026-11-23)

Asked by the owner on 2026-11-23: the river was said "ya prácticamente cuando la he encontrado"; wanted which way it goes,
whether one is at its beginning, middle or end, a sound perhaps, something easy to follow.

**Why the river came late:** its row matched only `Woods/RedvaleRiver/`, whose tiles lie on the far side of the water in most
of the map; within 60 cells of them lay 1% of the Grelwood's walkable ground, against 21% with the wide river it flows into
(live grid and tiles, 2026-11-23). The whole bank belongs to it: up to 1,300 cells of walk from the entrance.

**How a trail is followed** (rows with `line` in `catalog/map-hints.json`; `HintTrails`, pure `TrailField`, `TrailFollower`,
`RitualProgress`):
- *Met* (a spot of it within the 60 cells a player sees): "Río, a mitad, hacia El valle rojo, 60 pasos, derecha 5, luego
  arriba a la derecha": the part (thirds of the walk between its two ends), where it leads, the scanner's route there.
- *Followed*: its sound (`CueSynth.Trail`, every 1.6 s, at the objects' volume, setting `TrailCue`) from where the walk to
  the goal has got 40 cells on, only while the player nears the goal along it (and 5 s after it is met). Said again at the
  next part.
- *Wrong way* (40 cells farther from the goal) and *left* (3 s off it, with the side it lies): once, 20 s between two
  warnings, not with enemies about nor while the guide leads. Met again only after a minute off it.
- *In the scanner*: "Rastro: río, hacia El valle rojo" in Quest after the quest's own places, so the guide leads along it (on
  its own when the quest names nothing here); and in the glance at the map. Until the goal's ground is seen.

The walk is a breadth-first field from the goal over the routed grid, off the frame thread. The swarm's trail has no spots: it
leads from where the ritual was won. The player does not see the game's own swarm effect (`VoodooRitualDirection`, preloaded
by the altars): its target is worked out, the nearest altar left (poe2way: "the nearest remaining ritual").
The narrator keeps, per map instance, the altar the last swarm left from: back on the same map (the Hunting Grounds after
the Ogham Farmlands, 2026-12-14, owner) the altar is already finished, no change of state is seen, and the trail is added
again from that altar. A ritual won before the mod started still gets no swarm.

**Heard live** (2026-11-23, malgdhler, dev host): Grelwood "Río, cerca del final, hacia El valle rojo, 24 pasos, derecha 2…",
the sound played 4 times; Ogham Farmlands at the waypoint "Camino, al principio, hacia Pueblo de Ogham, 255 pasos…" and on its
way "a mitad…". In the Hunting Grounds, the Traitor's Passage and the Badlands only that the spots are found at arrival (167,
42, 16; 6 brambles). Not seen: the swarm's line (needs a ritual won), Ogham Village's road, the two street rows (files only).

## The level graphs (2026-11-23)

Every campaign area is generated from a few authored graphs (`metadata/terrain/gallows/<act>/<area>/graphs/*.tgr|*.dgr`; 1 to
33 an area): named nodes with their place (`.tgr`: cells; `.dgr`: rooms, stretched) and edges of a ground type between them.
`tools/research/topology/graphs.py` joins each edge type's nodes over all of an area's graphs; what holds in every one is a
rule of the map, which no file says elsewhere:

| Area | Edge | Joins, in every graph |
|---|---|---|
| Clearfell | `burrower_trail` | its end cap and the Mud Burrow (33 of 33) |
| Grelwood | `wideriver_redvaleriver_virtual` | the Red Vale, from the river (12 of 12) |
| Hunting Grounds | `road_fields` | the road to Ogham Farmlands and a dead end, over the signposts (24 of 24) |
| Ogham Farmlands | `RoadUnwalkable` | the entrance, hamlet, Una's house and Ogham Village (32 of 32) |
| Ogham Village | `RoadOpen` | the entrance and the blacksmith's (12 of 12) |
| Mastodon Badlands | `AbyssTrail` | the Lightless Passage (12 of 12); `BonePassage` the Bone Pits |
| Drowned City, Utzaal | `flooded_street` | the entrance, the blockade and Aggorat's door; the boss (6 of 6) |

| Molten Vault | `channel_rooms` | the gold's source, the double block, the boss (2 of 2) |
| Kedge Bay | `island_shoreline` | the entrance, the map piece, the boss, Journey's End (8 of 8) |
| Journey's End | `island_cliffedge` | the entrance, the boss (9 of 9) |
| Whakapanu Island | `tropical_shoreline` | the entrance, Crab Cave, the boss, the caverns (8 of 8) |
| Khari Crossing | `seven_waters_river` | the boss and the Galai Gates (one graph) |

The last five are no cue of GGG's that the press or the guides name; the graph makes them one.

**Checked without entering the areas** (2026-11-23, the owner's characters not to be moved; `tools/research/topology/sweep.py`):
a graph's edge is often a *room's* edge (`flooded_street.et`), so the ground it means is the tile edge its rooms hold and the
others do not: Drowned City's street rooms hold `vaal_streetwall.et` in 38 of 41 (3 of 45 others), Utzaal's in 38 of 40 (0 of
48), Whakapanu's shore rooms the coastline in 23 of 23 (1 of 68), Kedge Bay's the shore line in 46 of 46 (8 of 43), Journey's
End's cliff rooms `island_walkable_cliff_ocean` in 64 of 64 (0 of 54). The `.tdt` files of the area's tile set that name that
edge give the folder of the row. A unit test keeps every goal a label of the landmark table. The goals: the rooms of each graph node
force the tag of the goal's tile (Utzaal's `boss_01` forces `atziri_entrance_metatile`, Aggorat's door; the Molten Vault's
`boss_channel_end`, the Drowned City's `atziri_transition`, the Badlands' `abysshole`, Whakapanu's `cove`/`crabcave`); Kedge
Bay's exit and the Farmlands' village gate hold no tag, the gate was seen live. Qimah's riverbed was left out: its landmark
table names the arena's way in "Entrance". Unproven until entered: how the trails run there.

**The road's two ends** carry the same tile, `Bramble_Cnr_transition_01`. The three dead-end rooms (`road_end_01..03`) hold
5 to 9 `HuntingGrounds/Bramble/Bramble_*` doodads, the two entrance rooms none, and doodads are listed at arrival: on
2026-11-23 the west end had six within 160 cells, the south one none.

**Freythorn's altars** are known from arrival: four `Leagues/Ritual/RitualRuneObject` entities, at the altar places of its
three ritual rooms (by their checkpoint totems, `CanopyBundle_01`) and at the arena's centre. Not always among the sleeping
entities: on 2026-12-06 the arrival scan found none and every swarm flew to the boss, while the awake list held all four for
the whole map, each with `current_state` (3 on the two rituals won, 0 on the others). The mod now takes them from the awake list
too, and their state tells the rituals won before it started; the boss's rune is the one beside `CanopyBossRitualAltar`.

## Checks and limits

**The side is the mod's, not the game's:** where the walk to the goal leaves the seen ground, as the lost hint. The goals are
judgement: nothing in the files ties the bulls to a boss.

**The camps are an approximation.** The transition object holds a shared state `entrance_revealed` whose client script runs
`RevealMinimapInRadius(80)`, but what sets that state is in the server scripts. `TroubledCampLandmarkTitle` fires at radius 50 and
stops on quest flag `JungleOutskirtsLandmarkComplete`, so the reveal may need more than arriving. The mod adds the entrance
when the player reaches the camp: check it in Act 3.

Left out: arrival-room caravan tracks (they mark where the player came from), Khari Crossing's wayfinders (no target
known), the line effects (`direction.ao`, `fire_direction_01.ao`, `ritual_direction_01.ao`: spawned by server script), title cards.

## Sources

- GGG: "Streamlining the Campaign in Return of the Ancients", forum post of 2026-05-13, thread 3931502; 0.5.0 went live
  2026-05-29. Its only readable sentence is "implemented some changes to the campaign in Path of Exile 2 to make
  navigating areas easier"; the examples are images or a video that were not retrieved.
- Press on that video (the per-area list below): GameWatcher (`gamewatcher.com/news/path-of-exile-2-s-return-of-the-ancients-update-0-5-0-adds-environmental-cues-to-streamline-campaign-navigation`),
  Kami Labs (`kami-labs.fr/en/path-of-exile-2/poe2-return-of-the-ancients-refonte-campagne/`). Acts 1 to 3 and endgame
  only; no wiki list per area was found; no later patch note extending it was read in full.
- Game files: the bundles (4.27M paths), read with LibBundle3.
- Live, 2026-11-05, on the Mercenary with dev command `paths`: the section "Seen live" below.

## The cues

| Area | Cue (press) | Points to | In the files |
|---|---|---|---|
| Grelwood (G1_4) | River, upstream | Red Vale entrance | not found |
| Grelwood | Glowing roots | Tree of Souls | `Objects/TreeRoot` entities from `tree_root_01..03.arm`, `BreadcrumbTreeRoot01..03.ao` |
| Grelwood | Mushrooms | Grim Tangle entrance | not looked for |
| Hunting Grounds (G1_11) | Signpost on the road | Ogham Village (or Farmlands) | `Metadata/NPC/Four_Act1/HuntingGroundsSignpostGlyph`, row 964 of `Npcs`, "Pueblo de Ogham" |
| Hunting Grounds | Slaughtered cattle | The Crowbell | `Rooms/DeadBull_01/02.arm`, `Objects/DeadBull.ot/.ao`, eight blood footprints over about 55 cells |
| Hunting Grounds, Freythorn, endgame | Locust trail after a Ritual | Freythorn, the next Ritual | not looked for |
| Traitor's Passage | Maraketh parchment at a fork | Balbala, the exit | not looked for |
| Titan Valley | Titan heads | Entrances, a seal | not looked for |
| Act 3 jungle | Explorer camps | The next area, revealed on the minimap | not looked for |

Also in the files, not in the press: Clearfell `cow_slash_trail.arm`; Act 2 hub `Doodads/Desert/CaravanTrails/<Dest>/`
(wheel tracks, footsteps, one set per destination); Mastodon Badlands `Breadcrumbing/Abyss/direction.ao`, the only place
a path names the feature; Azak Bog `breadcrumb_direction/fire_direction_01.ao`, spawned by script.

## What the mod can get

- **No hint table.** No dat table, tile tag or folder lists them: each cue is an asset of its own, listed by hand.
- **The sign is one of 51 story glyphs** (`StoryGlyphBase`), not the only one, as read here at first: many stand in
  `entrance_`, `exit_` and `boss_` rooms and label that transition, so they are worth a line when near.
- **The sign has no direction in the data.** One NPC id, one text, one model for every post, no arrow variants. The
  placement has a rotation, but GameHelper reads none (`Render.cs:24-25` commented out, none in `Positioned.cs`), and
  it would say how the post is turned, not what its arrow shows. The posts sit on the graph's `post_cnr` road nodes.
- **The sign's rooms are not in the tile layout:** `Road_Cnr_Signpost_01.arm` has the same tiles as the plain road
  room. The glyph is an entity, known within about 200 cells; the mod already says "Letrero: Pueblo de Ogham".
- **The trail is no data either.** The footprints are client effects inside `DeadBull.ao`: no tile, no entity. The bull
  is an entity. Its rooms are tagged `special3`, in the general room pool; no file ties them to the Crowbell's arena,
  so the files do not show that a trail really leads there (inferred from nothing referencing it).
- **The direction can be worked out instead:** the mod knows the destination's tile, so a sign can say which way the
  place it names lies, by the route (`ExplorationMap.WayOn`). That is the mod's answer, not the arrow. For the sign the
  tile is `Bramble_Cnr_transition_01`, which the radar table calls "Ogham Farmlands Or Deadend": check it live first.

## Seen live

The client lists the area's static doodads from the moment it loads, across the whole map, among the sleeping entities
(ids from 0xC0000000): 236 in the Hunting Grounds (up to 1816 cells away), 1798 in the Grelwood, 317 in Clearfell. They
share paths such as `MiscellaneousObjects/Doodad`; `Animated.ModelPath` names the `.ao`. So a cue placed as a doodad is
readable at arrival, unlike what the game's files alone suggested.

| Area | Seen | Where |
|---|---|---|
| Hunting Grounds | `Metadata/Terrain/Gallows/Act1/1_11/Objects/DeadBull`, two; seen as an entity from 135 cells, not from 950 | 656,519 and 792,522 |
| Hunting Grounds | 8 `Crow.ao` and 3 `Featherpile` around each bull, known at arrival: they mark the bull from afar | around each bull |
| Hunting Grounds | `danglebell_01.ao`, `Bestiary*.ao`, `AnimalBed`: the Crowbell's ground | 283,1207; 238-357,932-1234 |
| Grelwood | 411 `FungiCluster*.ao`, all in one 250-cell box; the Grim Tangle's transition tile centres at 1000,1368 | 750-1000,1250-1500 |
| Grelwood | `TreeOfSoulsRoots`, `TreeOfSoulsBodies`, `TreeOfSoulsNailStake1..3`, `SummonAlly`, `Scatter_GrimTangleEntrance` | about 694,1198 |
| Clearfell | 3 `DeadBull_01.ao`, 2 `Slash07.ao` | 1243,844; 388,1434 |

**Said walking past** (2026-11-08, a new Clearfell instance, dev host): the guide walked to the first cattle spot (487,1129)
and within reach the mod said "Reses muertas, el rastro de sangre sigue arriba a la derecha" unasked; after a death the
respawn beside another spot said "…sigue abajo a la izquierda". The cue's place differs per instance (`maphints` lists it).

Press confirmed by this: the mushrooms really are by the Grim Tangle's entrance. Not settled: the two bulls' link to the
boss (136 cells apart, both far from its ground), and the Grelwood's `Objects/TreeRoot` breadcrumbs, not listed from the
waypoint, so entities that load near.

**The sign:** `MainPost01.ao` was not in that instance's list and the sign was not reached (packs killed the Mercenary
twice on the way). A kept log shows the two facts that matter: on 2026-10-2x the scanner said "Ogham Farmlands Or Deadend,
14 pasos" with "Misión. Tierras de cultivo de Ogham, 83 pasos", so that tile **is a dead end there**, not the exit; and
"Letrero: Pueblo de Ogham, 30 pasos, abajo a la derecha 2, luego derecha" with the real exit "81 pasos, abajo a la
derecha 1, luego derecha": the sign stands on the way. The exit's place on a first visit is still unknown to the mod.

## Fixed and variable maps (2026-11-23)

`WorldAreas` lists for each area the rows of `Topologies` it may be drawn from (0.5.5f: the list at +0x60, the graph file at
+0x8; both found by content; extractor `area-layouts`). A graph's nodes stand at fixed cells, so one graph is one layout: 40 of
the campaign's 103 areas (the Waterways, the Black Chambers, the Eye of Hinekora, most of the interlude). A graph can hold
others (`"graph"` nodes): one naming a file is fixed, one naming a group of the master file's `FileGroups` is drawn (the
Dreadnought's single graph holds one of four). The Trials put their rooms together anew; left out.

**Several graphs do not mean a map that changes** (the first version said so; the owner: Clearfell and the Manor Ramparts never
changed). The game draws only from the graphs that fit the area's side of the act's world map, turned or mirrored when need be
(Hunting Grounds met: `HuntingGroundsW_N` mirrored and `E_S` mirrored, both east to north; Clearfell always `felling_S_W_E`,
Halani Gates always `gates_SN`), and that side is the same for a league's every instance (guides: Halani Gates one pattern in
all leagues, turned one way in softcore, another in hardcore and SSF; Arastas one layout a league). Dungeons and dead ends are
free. The rule that picks among the fitting graphs is not known, so what counts is what was met: `catalog/area-maps.json`.

| Evidence | How |
|---|---|
| Instances generated (`tools/research/topology/instances.py`) | the client's `logs/Client.txt`: `Generating level 2 area "G1_2" with seed ...`, 1805 since 2026-10-23 |
| Where things lay in them | `config/known-places.txt` (exits, waypoints, checkpoints, five characters), `config/explored/*.bin` |
| Fixed: at least 5 seeds, every exit at one place | Clearfell (65 seeds), Halani Gates (8), Mawdun Mine (5); Manor Ramparts (8), whose door to the Manor has two places, 12 tiles apart, all else one |
| Varies: an exit, waypoint or stairs at several | 33 areas; Hunting Grounds and Mud Burrow exactly two |

Anything else with several graphs "may change". At run time "the same as last time" compares where the exits lie
(`AreaLayouts.Exits`: the landmark table's tiles named by an area and the transition tiles) with the instances kept in
`config/area-exits.txt`, twelve an area, whatever the character. What lies in the rooms is drawn anew in a fixed map too, and
another league's map may be a turned one.

## The signal seals of El cruce de Khari (2026-11-26)

Asked by the owner in P2_1 ("había un sello… y no sonaba como quest"; "sigue la guía hasta el templo"). From the game's files
(0.5.5f bundles; poe2db "Recruit the Maraketh"):
- **Only P2_1 has them** (no other `Wayfinder*` object in the bundles; the blood trail, river and Ogham road are other cues).
  `Objects/Wayfinder{2,3}Pointer` stand in the fixed rooms `landmark_02`/`landmark_03`; `Wayfinder1Proxy` in `entrance_01`;
  `Wayfinder4` (invisible, no pointer) in `exit_01`, the room of the exit to the Pools of Khatal (`exit_oasis`, placed per layout).
- **The guide** is no entity: using a seal (`StateMachine` `active` 0 → 1, which also disables Targetable) makes the server call
  `UpdatePlayerPointer(angle)` (`wayfinder1.ot`), which turns `Town/WayfinderPlayer.ao`, a compass effect attached to the player.
  The angle is not in the seal's data. The Water Guard's temple is not in P2_1: it is reached through the Pools of Khatal (P2_2).
- **The tracker's words differ from the object's** in Spanish ("roca de señalización" against "Sello de señalización").

What the mod does: a named object of the area's own `…/<area id>/Objects/` folder counts as the quest's
(`EntityCatalog.IsAreaOwnObject`), whatever the tracker says; a seal seen used within a look of the player starts a trail
("Rastro: Guía del sello, hacia …", the trail sound) to the nearest seal still unused, else to the P2_1 row's goal (`"after": "Objects/Wayfinder"`, "Pools of Khatal": the
step "Sigue la guía hasta el Templo…" has no goal in the quest tables, live 2026-11-26), else to the exit the quest's step
leads through, seen or not (`EntityCatalog.QuestExit`:
here the radar table's `Dregs_Transition` tile, "Pools of Khatal", known at arrival; the room `exit_01` holds both it and
`Wayfinder4`) (`MapHintNarrator.Wayfinders`). A seal seen turning used starts a trail, and so does the first seen already
used while none is on; the guide being on is kept per character and area in `config/wayfinders.txt`, so a new instance or
a restart of the mod far from the seals resumes it, until the end of the walk is within a look.

## GGG's own list of hints (2026-12-03)

Every hint GGG placed has a voice line of the player's: `CharacterAudioEvents` rows 1384-1400 ("…Seen"), each with a
`QuestFlags` row of the same name (5642-5658), its text in `CharacterEventTextAudio` → `CharacterTextAudio` (per class: a line
id such as `Dex4b_Gameplay_A3_162` is one class's, so match by the event). The server fires them: no client file names one.

| Event | Area | Carrier | In the mod |
|---|---|---|---|
| 1384 TreeOfSoulsRootSeen, 1385 GrimTangleEntranceMushroomsSeen | Grelwood | roots, mushrooms | rows |
| 1386 LocustBeamFromRitualSeen | Hunting Grounds | the ritual's swarm | row |
| 1387 DeadEatenCowsSeen | Hunting Grounds | dead cattle | row |
| 1388 HyenaArenaEntranceVultureSeen | Vastiri Outskirts | `2_1/Objects/HyenaEntranceMarker` (`milestone1/2.arm`): `server_only`, never on the client | none: nothing to read; the arena is a landmark |
| 1389 BalbalaParchmentsSeen | Traitor's Passage | the `WallSeals` ("These parchments form a kind of trail… Perhaps the Balbalakh is this way") | row (seals) |
| 1390 KabalaArenaEntranceSeen | Keth | `QueenKabalaProps0*` doodads | row (2026-12-03) |
| 1391 AbyssTrailToLightlessSeen | Mastodon Badlands | cracks | row |
| 1392 TitanValleyMedallionAreaSeen, 1393 EntranceToGrottoOpening | Valley of the Titans | `MedallionTitle`, seals, `TitanGrottoPointOfInterest` | quest objects, destinations, no trail |
| 1394 FindDeadBodyLetterSeen | Deshar | `Metadata/Chests/SpireCorpseChest` (quest icon) | the quest object itself |
| 1395 RhoaFootprintsSeen | Deshar? | not found: rhoa steps are placed only in the Act 2 town | none |
| 1396 SnakesTowardsSnakePitSeen | Jungle Ruins | snakes | row |
| 1397 OrokShamanWithVenomSeen, 1398 WayOutToRuinsFromSnakePitSeen | Jungle Ruins | `CannibalTribeShaman`, `3_3/Objects/SnakePitDecorativeExit` (`exit_snakepit_oneway_01.arm`) | a monster; the one-way way back |
| 1399/1400 Male/FemaleSurvivorDirectionsResponse | Infested Barrens, Jungle Ruins | the survivors `TreasureHunters/TreasureHunter_03/SebastianCarroway`, `_01/GwendolynAlbright`: client function `point_direction_audio` → `TriggerBracket(cardinaldirection, arg1)` plays `NPCTextAudio` `<Name>_{N,NE,…}_Wild` ("The Infested Barrens are to the North!"); the server gives the side | they speak it; the camp row adds the entrance |

**The exe has no wayfinder primitive.** Its client script functions (a UTF-16 table near 0x33e7258 of `PathOfExileSteam.exe`,
build of 2026-11-23) that guide are `RevealMinimapInRadius`, `Show/Set/HideMinimapIcon` and the generic attach and
transform calls the Khari seals' compass is made of. The server-only ones (`RegisterPermanentMinimapIcon`,
`SetMinimapIconText`, `GenerateNavMarkers`, `SetMapObjectiveRevealed`) name no campaign script; the "guidebook" buttons open
the Help panel (`metadata/ui/ingamestate/tutorialpanel/*.ui`), whose Navigation page says a quest picked on the World Panel
"highlights the path that you need to follow" (`ClientStrings` 3489, 3491: not looked at in the UI yet).

**The level graphs gave four more** (a path ground joining the entrance to one goal in every graph of the area, with ground of
its own): the rows of 2026-12-03 above. Left out with less: Aggorat's river and blood lines (`aggorat_river.et`,
`decalRandom_Line_03.ao`: joins the festival river and the gate, 6 of 6, a title card `BloodTrailTitle` at the gate, but a
river in the middle of the city), Mawdun Mine's rails (a network reaching both landmarks and the boss), the Machinarium's
small power lines (in every hallway), Brinerot Cove's lantern pillars, Arastas' gorge (a corridor with no ground of its own),
Qimah's riverbed (entrance to boss only). Vastiri's rooms `pointer_01..03.arm` (corpse piles) lie off the way to the boss in
all 8 graphs: what they point to is unknown.

**Prepared, unused:** the Halani Gates' sand-wind lines `effects/environment/act2/ancientgates/2_3_path_sand_wind_{ns,sn,ew,we}.ao`
(no file references them; graphs `_canyon_trail_*.dgr` with no `Topologies` row, area `G2_3s` with no topology), Azak Bog's
`fire_direction_01.ao`, the unused areas P2_4 (a river from entrance to boss) and G4_12 (train tracks). No other
`Wayfinder`, `Pointer` or `Breadcrumb` object exists than the Khari seals.

**Areas with nothing a file shows** (2026-12-03 sweep of every placement: `.arm`, `.tmd`, `.ddt`, `.tdt`, `.rs`, area objects,
graphs; `.tgt` meshes sampled only, `.dlp` not opened): Act 1 G1_1, G1_3, G1_5 to G1_10, G1_14, G1_15; Act 2 G2_3, G2_3a,
G2_4_2, G2_4_3, G2_5_2, G2_7, G2_9_*, G2_10_1, G2_12, G2_13; Act 3 G3_1, G3_4, G3_10, G3_11, G3_12, G3_15, G3_17; the rest of
Act 4; interlude P1_2 to P1_6, P2_2, P2_3, P2_5, P2_7, P3_1, P3_2, P3_4 to P3_7. Corrections to the by-act table: the
Hunting Grounds' signpost is in 8 rooms (also `Road_St_Signpost_01/02`, `Road_St_Ledge_Signpost_Uphill/Downhill`; the row
matches the sign by its text, so all are said); `WorldAreas.Topologies` and the graph's `MasterFile` do link a folder and an
area id.

## Layout-rules video (2026-12-05)

A speedrun video the owner found ("13 PoE2 Layout Rules for Act 1&2", transcript and frames in
[evidence](evidence/layout-rules-video-2026-12-05/transcript.txt)) checked against the files (`tools/research/topology/cues.py`,
which also opens composite models and tile meshes and asks whether copies of a part point one way):

- **Vastiri Outskirts, "spears point back to Rathbreaker":** the spears are parts of the corpse pile's model
  (`DeadBodypileCluster_0N.ao`: 6, 7, 9 `StuckWeapons/stuck_rust_spear.ao`, all turned within 1 rad, on one axis), placed by
  `CorpsePile` in rooms `pointer_01..03`, whose turn the generator picks ("any" in 8 of 24 placements, "best" in 16): the
  bearing from a pile to the boss ranges from -161° to 142° over the graphs, so the files do not tie the spears to the boss. Row
  added as a place: the pile is said with the side of the mod's own walk to the boss. Open: log `Render.Rotation` (+0x188) of
  the piles and the bearing to the arena over a few instances; if their difference is constant the spears' own way can be said.
- **Mawdun Mine, "follow the rails that are still connected":** in 4 of 4 graphs (`foundry_01..04.dgr`) the entrance reaches a
  connection room through plain cave, and from there only rail rooms join the junction, both landmarks and the boss; 1,576 rail
  doodads in rail rooms, none in the 35 plain cave rooms (dead ends `path_end_*` included). Which track models are "broken" is
  not told by name. Row added (trail to the boss).
- **Traitor's Passage, "scrolls on the ground mean Balbala's side":** the scrolls are the seal tiles' paper
  (`Desert/CavePath/Seals/*.tmd`, the `WallSeals` object), asked for only by the boss branch's rooms; the boss branch joins the
  boss entrance and the wayfarer stones in 8 of 8 graphs, the exit is on the other. The existing seals row is that cue.
- **Grelwood mushrooms:** the existing row (the scatter is placed only by `grimtangle.arm`).
- Layout rules: Red Vale's obelisks equally spaced, no (longest side 1.2 to 2.6 times the shortest); Mausoleum of the Praetor,
  boss in the far half across the centre room (12 of 12); Ogham Farmlands, Una's lute within 18° ahead of the waypoint, 4 to 7
  rooms (16 of 16, the road row passes it); Manor Ramparts, 5 dead ends a graph, fixed map; Ogham Manor, each floor turns 91° to
  177° from the one above (8 of 8). All goals are the scanner's already.
- Campaign-wide, with `cues.py` (one connected stretch of a ground, not every stretch of its name as `sweep.py` counted):
  added Volcanic Warrens' chasm (`volcano_abyss_rooms.et` joins entrance, miniboss and boss in 4 of 4 graphs). Left out:
  Deshar's pillar rooms (boss and exit, not the entrance), the Machinarium's `Forgeway` corridor (entrance to exit in 12 of 12,
  but its tiles `Dungeon/NextFeatures`, `Dungeon/Machinarium` are the whole area's set), P1_4's gothic ledges (boss, dock,
  exit), the Cemetery's thick wall and island cliffs (map borders), Waterways' glyph rails (goal unknown), the stuck weapons by
  the Pools of Khatal exit (known to the scanner) and P2_5's canyon, P2_3's floor seals (djinn landmarks only), Act 4's
  `RailSegment`/`PrecursorCentipedeTrainTrack` (a shrine room). The dead bull's model carries 6 footprints on one axis too
  (-50° from the bull's turn), with the spears' open question.

## The drawn way of spears and footprints (2026-12-06)

The owner asked for another way into what the video's spears show. The spear mesh (`stuck_rust_spear.fmt`) has its raised end at
local y −32, its buried end at +27; in each pile model the raised ends lean one way: `DeadBodypileCluster_01` 177°, `_02` 165°,
`_03` 168° (6, 7, 9 spears, resultant 0.96 to 0.98), its footsteps the same way. The Hunting Grounds bull (`1_11/Objects/DeadBull.ao`)
draws its footprints from bloody to clean at −147°. Angles are counter-clockwise in grid x, y in the model's frame; the world way is
the entity's `Render.Rotation` (+0x188, the room turn proven live, boss-mechanics.md) plus that angle; `flip_lock` keeps the models
unmirrored. Rows carry them as `pointing` (`MapHintTable.DrawnWay`), and the line says the screen side first, what a sighted player
reads, then the mod's walk to the goal: "Lanzas clavadas en el suelo, apuntan arriba a la izquierda; el jefe sigue a la derecha".
Each line said logs `Map hint spears at x,y: drawn way N deg, bearing to <goal> M deg`: the files cannot tell whether the spears
point at Rathbreaker (pointer rooms are turned freely by the generator), so a few such lines will. Not heard live.

## Second sweep: decals, room-borne cues, the web (2026-12-06)

- Decals: 46 of 7,045 campaign rooms place any; the line-like ones are local splatters (60 cells or less). The exception is
  Aggorat's "Trail of Sacrifice" (row above): `decalRandom_Line_03.ao` doodads (a sibling was logged at arrival in Clearfell,
  2026-12-01) only in the sacrifice rooms, the boss's and an idol room; one stretch joins the gate, the boss and the exit in 6 of 6
  graphs; the gate's banner is "Prueba de sacrificio". The tile route fails here: the sacrifice river's `.tdt` point to the same
  `AggoratIsland/River/*.tgt` art as the festival river.
- Machinarium: the power line objects sit in exactly the Forgeway rooms, which join entrance to exit in 12 of 12 graphs. Deshar: the
  pillar-base tiles join the boss and the exit (not the entrance). Matlan Waterways' glyph rails end at the water-level levers
  (27 to 39 cells), a goal the table cannot name yet (the nearest unused lever). Holten's ledges (one graph), the Pools of Khatal's
  stuck weapons (an exit the scanner knows), the Galai Gates' four weapons, Sel Khari's floor seals (a djinn landmark), Act 4's rails
  (an unused area): left out.
- Web: tips collected from guides (Odealo, Maxroll, Mobalytics, poe2db) and speedrunners' videos (subtitles), checked across
  sources: [first pass](evidence/web-layout-tips-2026-12-06/first-pass.md), [cross-checked](evidence/web-layout-tips-2026-12-06/cross-checked.md).
  Most guides share one Discord's notes (the Campaign Codex), so agreement among them is one source; 0.5 reworked most areas but
  Act 4, and only a 2026-11-19 video and Mobalytics' Act 1 page postdate it.

## Web tips against the files (2026-12-06)

The cross-checked web tips, each against the graphs and rooms (`tools/research/reexamine/webtips.py`; folder numbers are not always
area ids: Keth is `2_4`, the Lost City `2_4_1`, the Buried Shrines `2_4_2`, per `Topologies`):

- Rows: Deshar's lamps, the Mausoleum's crossroad, the Marsh's hanging tree, Kopec's rift (table above).
- First left out because the scanner already finds the place; the scanner is a last resort (the owner, 2026-12-06), so each was
  searched for a model or tile art only its room carries (`webtips.py unique`): rows for the Crowbell's bells, Una's wagon, Keth's
  bridge into the exit room, the Buried Shrines' boss-door wall, the Bone Pits' bone cage, Deshar's corpse chests, the Orok camp's
  huts (table above; the long hut, the other wagons, the pots and the camp's other huts are also elsewhere). Still none: Mawdun
  Quarry's checkpoints (no model common to the five on-the-way rooms), Red Vale's red soil (floor texture; the rusted weapons are
  random scatter), the Drowned City's canal (no tile carries its edge, the blockade has no label), Freythorn's arena swirls (the boss
  altar loads the same effect as the others). The bone cage's angle to the boss (about +99° on `Render.Rotation`, sign unproven)
  is not used yet.
- False on 0.5: the Infested Barrens' long bridge to the Azak Bog (its exit rooms are commented out of `3_2_1/generate.rs`; the Bog
  is reached from the Matlan Waterways), Isle of Kin's cages (the big cage is nearer the arena in 6 of 8 graphs).
- The world-map rule ("the next zone's side on the World Map is the exit's side"): not measurable offline. The pins are objects of
  the world map's own generated area (Act 1 has 6 variants, Act 2 8; Clearfell to Grelwood is east in 3, north in 3); the graph
  names' side letters (E = +x, N = +y) match node places in 91 of 99 Clearfell graphs, so it looks designed in. The mod would need
  the drawn world map's pins (UI) or the exits recorded per area; open.

## Patch day

`tools/Poe2UiExtract/MapHintKeys.cs` adds to `game-keys.txt` (step `game keys` v5) a table `maphints` of keys that show a new
cue: `event:<Id>` for every `CharacterAudioEvents` id ending in "Seen" (148 on 0.5.5f), `file:<path>` for the terrain and
environment-effect files named as guides (`wayfind|breadcrumb|signpost|pointer|_direction`: 33), `script:<path>` for the
scripts that use a guiding primitive (`RevealMinimapInRadius`, `UpdatePlayerPointer`, `Attraction_Point`,
`cardinaldirection`, `point_direction`, a global `…wayfinder|pointer|guide = this`: 26). A patch that adds one lists it in
`config/game-news.txt` and says "posibles pistas del mapa N" (on the development host only); none says where it leads, so each is read by hand (its event's
line, the object's rooms, the area's graphs: `tools/research/topology/`) and given a row in `catalog/map-hints.json`. The
dump this sweep used: `tools/research/gamedata/dumper` (`LIST=1` writes every bundled path).

**Since v5 (2026-12-05), for 1.0's Acts 5 and 6:** also `object:<path>` for an area's own object named like a trail
(`path|trail|track|footstep|stuck|spear|seal|rail` under `gallows/<act>/<area>/objects/`: 21, among them Act 5's
`5_8_2/Objects/CorePath` and `CorePathVisual`, which draws a visible path, already in the 0.5 bundles with no area yet),
`area:<act>/<area>` for every area's tile set (`.tsi`: 88; a new act's areas are the news), and `script:` for a terrain script
that scatters objects around a place (`SpawnObject` with `SetRandomRotation`: the Grelwood's mushrooms). On release day, for
each new area: make the four dumps listed at the top of `tools/research/topology/cues.py` and run
`py tools/research/topology/cues.py <dump> "act5|act6"`: it prints each ground that joins the entrance to a goal in every
graph, aligned sets of parts in models, and draft rows to read by hand. The place banners (title cards) need no hand work:
the `rooms` step names their rooms ([rooms](rooms.md)); `tools/research/subzones/run.sh` lists them, with the unplaced ones.

## Acts 5 and 6, from the 1.0 files (2026-12-11)

The sweep above, run on the new areas of build 27308842 before the servers opened: **no row was added**. No ground, model or
object joins the entrance to a goal in every graph of an area; what the areas' own lines tell the player is an event, not
something on the ground that could be found at arrival:

| Area | What its lines tell | Why no row |
|---|---|---|
| `G5_7` | a puzzle of statues | a mechanism, read at the statues themselves |
| `G5_9` | a maze | no tile or model marks its way |
| `G5_11` | four things to find | the quest's own marks name them |
| `G5_13`, `G5_14` | patrols to avoid | enemies, heard as such |
| `G5_15` | bells that mark the path | heard; no object of theirs stands on one side of a fork in every graph |

Left: hear these areas played; the place banners of the new acts come from the `rooms` step with no hand work.

## Campaign sweep of 2026-11-29

After the Jungle Ruins snakes (found through the player's voice line), every `CharacterTextAudio` `Gameplay_A*` / interlude
row (17,983 read) was matched by name and theme against the dumped terrain files (voice lines are server-triggered: no
client file names them). Added: the snakes and the Azak Bog effigies (rows above). Left out, with why:

- **Silverfist** (Jungle Ruins boss): no trail leads to him; his arena room `Rooms/ClearingFeatures/bossclearing_01.arm` holds
  a `Quadrilla/Objects/BossRoomMinimapIcon`, which `MinimapMarks` already lists as "Sala del jefe" once the client has it
  (LIKELY at arrival, not seen). No tile names the clearing (`bossclearing_01.arm` names only ground types), so no
  `TileLandmarks` entry is possible.
- Arastas (G4_8b) cliff and gorge paths: the graph edges `twilight_cliffside_path.et` / `twilight_gorge_path.et` join gates
  as Kedge Bay's shoreline does, but their `.tdt` folder was not found (LIKELY a trail; needs the tile key).
- Cart tracks (`Doodads/Woods/Road/CartTracks/*`; P3_2 ~290, P1_1 36, P1_4 19, G4_8b 38): lines along roads, goals unknown.
- Pools of Khatal (P2_2): dead Serpent Clan and Maraketh guards (doodads, not entities: no row can match them) at
  `unique_exit.arm`, the exit already known to the scanner.
- Aggorat blood lines, the Act 2 hub's caravan tracks, Mud Burrow blood decals, Ngakanu's corpses, Clearfell
  `slash_trailside.et`, Halani Gates sand, Dreadnought's Wake tracks: decoration or no evidence they lead anywhere.
