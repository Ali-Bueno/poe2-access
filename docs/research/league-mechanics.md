# League and side mechanics from the game's files (offline research, 2026-11-14)

Scope: what the mod needs so a blind player can find, start, follow and finish the league and side mechanics met in maps and
in the campaign, the way the Trial of Chaos was done ([trial-of-chaos.md](trial-of-chaos.md)). No character of ours has met
most of them, so everything comes from the files of the bundle index in the install on 2026-11-14 (the one the Trial of Chaos
notes used). Confidence: **MEASURED** (seen in a file: table and row, or a `.ot`), **LIKELY** (consistent with the files, not seen
running), **UNSURE** (a guess or not in the files). One web search gave context only; such lines say "(web)".

Sources: the tables under `data/balance/` and `data/balance/spanish/` read with `tools/research/gamedata/dat.py` (from a caller
that points `dat.S` at a scratch dump); every `metadata/**/*.ot` (8,325 files); `KeywordPopups` (the game's own glossary: a
term and its definition, en / es) for what each mechanic is. Bosses are left to [boss-mechanics.md](boss-mechanics.md).

What the plugin already does is not repeated: a non-monster object with a league or objective minimap icon is listed under
"Encounters" (`EntityCatalog.LeagueDeviceIcon`, [endgame.md](endgame.md) §3). Section 0 says which objects that rule misses.

## 0. What the game ships

| Mechanic | League (en) | Folders (`.ot` count) | Tables |
|---|---|---|---|
| Expedition, rework "Runes of Aldur" (0.5.0) | `LeagueStandardSSFExpedition2` "SSF Runes of Aldur" (ClientStrings 9189, MEASURED) | `MiscellaneousObjects/Expedition/` (21), `.../Expedition2/` (13), `Terrain/Leagues/Expedition/` (11), `Terrain/Gallows/Leagues/Expedition/` (118: logbook areas, boss sub-areas), `Monsters/LeagueExpedition[New]/` (134) | `Expedition*` (14), `Expedition2*` (13: Recipes 322 rows, Runes 34, RemnantRewardPerArea 25) |
| Delirium (+ Simulacrum) | - | `Terrain/Gallows/Leagues/Delirium/` (49), `MiscellaneousObjects/Delirium/` (15), `Monsters/LeagueDelirium/` (66), `Monsters/LeagueAffliction/` (8) | `Affliction*` (13) |
| Abyss | - | `MiscellaneousObjects/Abyss/` (53), `Chests/Abyss/` (6), `Terrain/Gallows/Leagues/Abyss/` (29: Well of Souls, depths, pinnacle), `Monsters/LeagueAbyss/` (54) | `Abyss*` (5) |
| Breach (+ Breach Hives) | - | `MiscellaneousObjects/Breach/` (4), `.../Brequel/` (22), `Terrain/Leagues/Breach/` (12), `Chests/Breach/` (5) | `Breach*` (6) |
| Azmeri spirits | - | `Monsters/TormentedSpirits/` (37), `Monsters/LeagueAzmeri/` (3), `Chests/LeagueAzmeri/` (3), `MiscellaneousObjects/Azmeri/` (3) | `TormentSpirits` (22), `AzmeriFeatureRooms` |
| Ritual, rework "Forbidden Rites" (0.5.5) | `LeagueStandardSSFRitualGroups` "SSF Forbidden Rites" (ClientStrings 9618, MEASURED) | `Terrain/Leagues/Ritual/` (6), `Monsters/LeagueRitual/` (41) | `RitualWorldAreaGroups` (41 campaign areas), `RitualAreaCompletionFlags` (38) |
| Incursion / Vaal temple, Strongboxes, Shrines, Rogue exiles, Essence | §6-§10 | | |

"Fate of the Vaal" has no league string in ClientStrings (MEASURED: no match); the `Incursion2*` tables are its temple (LIKELY).
Leftovers of PoE1 leagues (Hellscape = Scourge/Crucible, Heist, Delve, Blight, Legion, Betrayal; `hellscape*` tables have 0 rows)
are out of scope.

**Map objectives and their icons** (`EndgameMapObjectives` +0x20 → MinimapIcons, MEASURED): Breach `Breach`, Expedition
`ExpeditionDetonator`, Delirium `AfflictionInitiator`, Ritual `RitualRune`, Abyss `AbyssPitActive`, Shrines `Shrine`, Strongboxes
`Strongbox`, Essences `Essence`, RogueExiles `RogueExile`, AzmeriSpirits `SpiritActivated`, StoneCircles `RuneMarkersActive`, Incursion
`IncursionArchitectUpgrade`. **No icon**: `Expedition2` "Collect the Verisium Remnants", `Breach2` "Complete all Breach Hives", `AbyssDepths`.

**What today's rule misses** (path has no `/Leagues/`, icon is not an objective's, or the thing is a monster): the Verisium
Remnant (§1), Expedition markers, charges and remnant relics (§1), Delirium mirror shards and the Grand Mirror (§2), Abyss cracks
and Abyss chests' icons (§3; the chests are listed as chests), Breach Hive objects except the stabiliser (§4), the Azmeri spirit
(§5: under `Metadata/Monsters/`).

**What the host cannot read yet** (host `GameReader/RemoteObjects/Components/`, MEASURED): there is no `ControlZone` component
(Breach's ring, §4); `Transitionable` reads only its header, although `TransitionableOffsets.CurrentStateEnum` (+0x120) is declared
(Abyss cracks and pits, §3, are Transitionable-only); the `StateMachine` reader lists `(name, value)` pairs, and whether the
client-only states (`define_state` in a `client` block) are among them is UNSURE (Expedition's `in_placing_range`, §1.2).
`PlayerStats.Of(seat, name)` reads player stats by name (Delirium's fog stat, §2) and `Mods` reads monster mods (Azmeri, §5).

## 1. Expedition (Runes of Aldur)

Two forms (KeywordPopups 345-347, MEASURED): an **Expedition** (detonator, a chain of charges, buried markers) in maps and the
larger **Grand Expedition** (Ocean biome nodes revealed with Logbooks, `GrandExpedition` "Place Explosives & Activate the Detonator" /
"Colocar explosivos y activar el detonador"); and the **Verisium Remnant** of the 0.5 league, alone in campaign areas
(`Expedition2RemnantRewardPerArea`: 25 areas, `G1_4` … `G4_11_1b`, each with a guaranteed reward and a quest flag) and in maps
(stat `map_spawn_expedition2_encounter`). Since 0.5.4 the map Expedition is no longer a side encounter (web, LIKELY).

### 1.1 Objects, in the order met (MEASURED `.ot` unless said)

| Object (path under `Metadata/`) | Components and states | Name (en / es) | Icon | Listed today |
|---|---|---|---|---|
| Detonator `MiscellaneousObjects/Expedition/ExpeditionDetonator` (+`...TreasureIsland`; boss sub-areas `Terrain/Gallows/Leagues/Expedition/SubArea_*_Boss/Objects/ExpeditionDetonator_BossEntrance`) | Targetable, InteractionAction; `explosives_placed` 0 = title "Detonator", 1 = "Detonate Explosives" (red, pulsing: all charges placed); `activated` 1 = detonated (untargetable, sound `DetonateExpedition`); `light_colour` 0/1 orange, 2 red (meaning UNSURE) | `ExpeditionDetonatorWorldDescription` "Detonator" / "Detonador"; ready: "Detonate Explosives" / "Detonar explosivos" | `ExpeditionDetonator` | yes, by world title |
| Buried marker `MiscellaneousObjects/Expedition/ExpeditionMarker` (extends `ExpeditionHighlightable`) | empty MinimapIcon and art: both set by the server from `ExpeditionMarkersCommon` (14 kinds: RegularMonster, EliteMonster, Armour/Currency/Gem/League/Map/Trinket/Unique/WeaponChest, GenericChest1-3, TreasureDestinationChest); client states `in_placing_range`, `in_range` (§1.2) | none | one of `ExpeditionRegularMonster`, `ExpeditionEliteMonster`, `ExpeditionLeagueSpecificMonster`, `ExpeditionBoss`, `ExpeditionChest1/2/3` (MinimapIcons 578-584; which kind gets which: UNSURE) | no |
| Verisium Remnant `MiscellaneousObjects/Expedition2/Expedition2Encounter` (campaign G1_2: `...Expedition2EncounterQuest`) | blocking, Life + Stats (cannot be stunned, pinned…), Targetable with `gamepad_priortise_interact_over_skills`; interaction distance 50 (console 18); `activated` 0-8 (§1.4), `sockets` (rune slots: reward tier at ≥4, ≥6), `is_rerolled`; client `disable_expedition_highlight` | KeywordPopups `ContainsExpedition2` "Verisium Remnant" / "Remanente de verisium" (no object name) | `Expedition2RemnantActive` → `Expedition2RemnantDeactivated` at 7/8 | no |
| Logbook relic `MiscellaneousObjects/Expedition/ExpeditionRelic`, `Terrain/Leagues/Expedition/Objects/ExpeditionBeastSkin`, Logbook remnants (`ExpeditionRelics`, 14 rows: "Ezomyte Runestone", "Dormant Burrower"…) | `expedition_relic`, `encounter_started`, `exploded`, `minimap_icon` 1/2; Beast Skin has a WorldDescription | Beast Skin: `ExpeditionBeastSkinLabel` "Beast Skin" | `ExpeditionPOI` | Beast Skin yes (`/Leagues/` path, world title); the relic no |
| Charge being placed `MiscellaneousObjects/Expedition/ExpeditionPlacementIndicator` | client-only object (no server part, LIKELY); `blocked` 0 = can be placed (`marker.ao`), 1 = cannot (`marker_fail.ao`) | - | - | no |
| Placed charge `MiscellaneousObjects/Expedition/ExpeditionExplosive`; fuse beam `ExpeditionExplosiveFuse` | `activated` 1 = blown; `light_colour`; fuse `activated` 1 = lit | - | `ExpeditionDynamite` | no |
| Excavated monsters, base `Monsters/LeagueExpeditionNew/ExpeditionMonsterEmerge` (factions under `.../Expedition2/AntFaction/`, `ArachnidFaction/`, `CrustaceanFaction/`, `HumanoidFaction/`, `Fodder/`) | `emerge` 1/2 = still buried (not rendered), `effect` 1/2 = breaks out | MonsterVarieties names | - | enemies |
| Excavated chests `Chests/LeaguesExpedition/*` (+ `Chests/StrongBoxes/*StrongboxExpedition`), shatter props `Terrain/Leagues/Expedition/Objects/ExpeditionShatterDoodad` (a Chest), `ExpeditionMapChest`, `ExpeditionEncasedMonster` | chests: Chest; props: `expedition_detonated` 1 = blown open | "Excavated Chest" / "Cofre excavado" (Chests, 80 rows with Expedition in the id) | - | as chests |
| Cavern entrance `MiscellaneousObjects/Expedition2/Expedition2BlackKnightEntrance`; geode `...Expedition2BlackKnightVerisiumGeode` | entrance: `expedition_detonated` 1 = cap shattered (TriggerableBlockage); geode: a Chest, Transitionable | geode `StarfallKnightBossVerisiumGeode` "Verisium Geode" / "Geoda de verisium" | `ExpeditionCavernEntrance`; `ExpeditionStarfallKnightVerisiumGeodeActive` | no |
| Verisium Sentry `Monsters/LeagueExpeditionNew/Sentinels/DroneBase` (+`DroneBlue`…) | follows the player, adds Runic modifiers to monsters (KeywordPopups 991); `activated`, `tags_remaining`, `drone_total_lifetime` | "Verisium Sentry" / "Centinela de verisium" | - | no |

### 1.2 Placing charges (the part a sighted player does by eye)

- **Entering placement** (ClientStrings, MEASURED en / es): keyboard `generic_league_key` ("Press N to begin placing explosives");
  controller action `GamepadExpeditionActionTitle` "Place Explosives (Expedition)" / "Colocar explosivos (expediciones)", whose
  binding `gamepad_place_explosive` can be unbound (`GamepadExpeditionHelpStartPlacementModeUnbound` "Bind to place Explosives").
  While placing: banner "Placing Explosives" / "Colocando explosivos", help "Placement Mode" / "Modo de colocación".
- **Moving and dropping a charge** (controller): `GamepadExpeditionMoveExplosive` "Adjust Placement" / "Ajustar colocación" (the
  stick moves the charge, LIKELY), `ConsoleActionPlaceExplosive` "Place Explosive" / "Colocar explosivo", "Undo Placement" /
  "Deshacer ubicación", `GamepadActionStopPlaceExplosive` "Exit Placement Mode" / "Salir del modo de colocación".
- **Limits**: HUD `SideEncounterExpeditionPlacedCount` "Explosives Placed: {0}/{1}" / "Explosivos colocados: {0}/{1}" (count and
  maximum); help `GamepadExpeditionHelpOutOfRange` "Out of range" / "Fuera del alcance" when the charge is beyond reach;
  `GamepadExpeditionHelpPlacedAllExplosives` "Return To Detonator" / "Volver al detonador" when all are placed. Each charge must be
  within reach of the previous charge or the detonator (LIKELY: the fuse beams join them; the PoE1 rule). The numbers move with
  map stats `map_expedition_explosives_+%`, `map_expedition_explosives_+`, `map_expedition_maximum_placement_distance_+%`,
  `map_expedition_explosion_radius_+%`, `map_expedition_only_one_explosive`, `map_expedition_logbook_only_X_explosives` (Stats,
  MEASURED); the base values are LIKELY in `ExpeditionBalancePerLevel` (41 rows, columns unnamed: e.g. +0x09 = 13 at level 53 and 15
  at 83, +0x19 = 135, +0x05 = 22); which column is count, reach or radius is UNSURE.
- **What a charge will blow** (the decisive signal, MEASURED `ExpeditionHighlightable.CheckHighlight`): every marker, relic and
  remnant has client states `in_placing_range` (1 while the charge being placed would blow it: glow `marker_targets.epk`) and
  `in_range` (1 once a placed charge covers it: `marker_targets_placed.epk`); objects with their own blast (`inherent_explosion_radius`,
  e.g. the Oil Derrick "Explodes when detonated / Subsequent explosives have a larger detonation radius") draw that ring.
- Remnant modifiers apply to everything dug up by the charge that destroys the remnant and every later one
  (`ExpeditionRemnantModifiersFunctionText`); "View Remnant Modifiers" / "Ver mods. de remanentes" lists them for the last charge.

### 1.3 The detonation

Interact with the detonator when `explosives_placed` = 1 (`ExpeditionReadyToDetonate` "Detonator Ready" / "Detonador listo") →
`activated` 1 → charges blow (`ExpeditionExplosive.activated` 1, fuses `activated` 1), props in range get `expedition_detonated` 1,
monsters go `emerge` → `effect`, chests appear; help "Explosives Detonated" / "Explosivos detonados" (MEASURED states and strings).
The order along the chain and its timing are not in the client files (UNSURE; LIKELY from the detonator outward).

### 1.4 The Verisium Remnant (`Expedition2Encounter.activated`, the code's own comment, MEASURED)

| Value | Meaning | Targetable |
|---|---|---|
| 0 | (area only) initial encounter ongoing | no |
| 1 | initial encounter done: interact to open the **Runeshape Tome** | yes |
| 2 | (Expedition only) a recipe is chosen, waiting for the detonation; can be re-chosen | yes |
| 3 | (Expedition only) detonation started while a recipe was pending | no |
| 4 | (Expedition only) detonation started without a recipe, bricked (unused) | no |
| 5 | recipe running: waves of Verisium monsters after an animation delay | no |
| 6 | encounter done, reward ready ("Shatter Remnant") | yes |
| 7 | all finished (icon `Expedition2RemnantDeactivated`) | no |
| 8 | (Expedition only) detonated while bricked | no |

The Tome window: "Runeshape Combinations" / "Combinaciones de formas rúnicas", search "Search unlocked Recipes", "Combine Runes" /
"Combinar runas", "Shatter Remnant" / "Romper remanente", undiscovered recipes "Undiscovered" / "Por descubrir"; tutorial steps
"Open the Runeshape Tome" / "Abre el Tomo de runas", "Choose a combination to inscribe" / "Elige una combinación para inscribir",
"Inscribe the Runeshapes" / "Inscribe las formas de runas"; error "You are not a valid owner of this Remnant". Recipes:
`Expedition2Recipes` (322 rows: rune list, 1-10 runes, reward item); runes `Expedition2Runes` (34: Fire … Bait, each a monster mod
`ExpeditionSentinelModRune*` and an enemy health-bar badge). Hidden buff `expedition2_is_near_death_remnant` exists (whether the
remnant can be hurt in its waves: UNSURE).

### 1.5 Dangers with a tell

| Object | Tell | Player buff while in it (en / es) | In `hazards.txt` |
|---|---|---|---|
| `MiscellaneousObjects/Expedition2/Objects/ElementalTornadoes` (an InvisibleFire daemon, moves) | - | `expedition_ele_fire_tornado` "Fire Tornado" / "Tornado de fuego", `_cold_` "Frost Tornado" / "Tornado de escarcha", `_lightning_` "Storm Tornado" / "Tornado de tormenta" | no |
| `.../Objects/TidalRuneGeysers` | `status`; art `storm_indicator.ao` (a warning drawn first, LIKELY) | - | - |
| `.../Objects/RebirthRuneFlower` | `status` 0 emerge, 1 fade out, 2 surge (what the surge does: UNSURE) | - | - |
| rune "protective" | - | `expedition2_protective_rune` "Temporal Bubble" / "Burbuja temporal" (slowed) | no |
| Vaal Forgemaster's `ForgemasterFissureLine[Start/End]`, `ForgemasterVolcano` (MiscObjects 1008-1011) | a rare's ground skill | - | - |

### 1.6 Not in the files

Which marker kind gets which icon; the base charge count, reach and radius (unnamed columns); the blast order and timing; whether
the host's StateMachine reader sees the client states `in_placing_range` / `in_range` and whether the placement indicator is in the
entity list (one entity dump while placing settles both); the Tome window's tree.

## 2. Delirium and the Simulacrum

### 2.1 In a map (MEASURED `.ot` unless said)

| Object (path under `Metadata/`) | Components and states | Name (en / es) | Icon | Listed today |
|---|---|---|---|---|
| Mirror `Terrain/Gallows/Leagues/Delirium/Objects/DeliriumInitiator` | no Targetable: walked through; `interacted` 1 = used (icon hidden) | objective "Activate the Delirium Mirror"; tracker `MissionTrackMapDelirium` "Open the Delirium Mirror." / "Abre el Espejo de delirio." | `AfflictionInitiator` | yes, "Delirio" |
| The fog | **no object** (none of the 8,325 `.ot`); player stat `is_in_affliction_fog` (Stats 10258), monster stat `monster_is_in_affliction_fog` (10259), `affected_by_delirium` (8327) | `MapDeliriumFogBankName` "Delirium Fog" / "Niebla del delirio" | - | - |
| Mirror shards (the bar's events) `MiscellaneousObjects/Delirium/DeliriumShardBoss`, `DeliriumShardBoss2`, `DeliriumMirroredBoss` (orange), `DeliriumShardSeethingChyme` (red: `detonate` 1 opens a portal), `DeliriumShardEliteUpgrade` (purple), `DeliriumShardPauseFog`, `DeliriumAddDeliModsToRares`, `DeliriumBossSpawnsGrandMirror` (teal) | `visible` 1 = rises (reveals the minimap 80 around), `detonate` 1 = shattered (used); server only; no client Targetable (PauseFog has an InteractionAction): how one is set off is UNSURE | no name (the HUD shows icons only, `AfflictionSpecialEventVisuals` 9 rows: MapBoss, BossOmniphobia, BossKosis, PortalSeethingChyme, SpawnEliteUpgrade, MirroredBoss, PauseFog, AddDeliModsToRares, BossSpawnsGrandMirror) | `DeliriumShard{Orange,Red,Purple,Teal}Active` (+`…Deactive`, MinimapIcons 1000-1007, 1027-1028) | no |
| Grand Mirror `MiscellaneousObjects/Delirium/DeliriumGigaMirror` (+ `TangmazuGigaMirror`) | `enabled` 1 = targetable; `active`, `shatter`, `targetable` | `MapDeliriumGigaMirrorName` "Grand Mirror" / "Espejo grande"; objective `MapObjectiveGigaMirror` "Investigate the Grand Mirror" / "Investiga el Espejo grande" | `GrandMirrorActive` / `GrandMirrorDeactive` | no |

How the encounter moves (KeywordPopups 344, MEASURED text): the fog ring rolls across the area from the mirror; the player must stay
inside it or the encounter ends; rares/uniques in it may manifest demons; shards appear at set depths. `AfflictionConstants`
(MEASURED): `FogBankInitialDepth` 10, `BaseFogBankMaxDepth` 100, shards 30-100 from the fog's place (`SpecialEventShardSpawnDonut*`),
at least 2 events 100 apart, Deliriousness +1% per rare, +3% per unique, +10% per map completed. The reward bars of PoE1 are gone
(`AfflictionRewardTypeVisuals` has one row, "Delirium"). End early: action `GamepadDeliriumActionTitle` "End Delirium" / "Finalizar
delirio" (`<<gamepad_end_delirium>>`, can be unbound), `DeliriumFastForwardButtomText` "Select to end the Delirium Encounter ({0})".
Debuffs from fog monsters' hits end "when you stop being Delirious": `affliction_debuff_*` "Wasting / Paralysing / Eroding / Diluting
Touch" ("Toque debilitador / paralizador / erosionador / diluidor").

### 2.2 The Simulacrum

Area `Delirium_Act1Town` (+`_Quest`) "Simulacrum of Delusion" / "Simulacro de alucinación" (WorldAreas 406-407); a map node opens
at 100% Deliriousness (`DepthToUnlockSimulacrum` 100; else `MapSimulacrumNotEnoughFogDepth`); a failed one becomes "Fading
Simulacrum". **7 waves** (`AfflictionConstants.SimulacrumWaves`, MEASURED).

- Controller `Terrain/Gallows/Leagues/Delirium/Objects/DeliriumSimulacrumObject` (icon `AfflictionInitiator`, so listed today as
  "Delirio"): `active` 0 = idle, shown and targetable (interact to start the next wave), 1 = wave running (hidden, untargetable),
  2 = over; `wave` = wave index; `hello` 1-7 = the room (Tangmazu's line per room); `goodbye`, `play_interlude`, `deli_boss_spawned`.
  Its label is LIKELY `ObjectDisplayAfflictionatorWaveCount` "Wave {0}/{1}" / "Oleada {0}/{1}".
- Seven rooms: server markers `room_teleport_location_1..7`, `chest_and_portal_teleport_location_1..7`, `loot_teleport_location_1..7`
  (each wave in its own room, reached by teleport: LIKELY).
- Choices between waves `.../Objects/SimulacrumEscalationShardBoss|Elite|Mods`: WorldDescription "Apex Predators" / "Depredadores
  alfa" (spawn an additional boss), "Pure Emotions" / "Emociones puras" (additional monsters), "Escalating Threats" / "Amenazas
  crecientes" (adds an area modifier); `visible` 1 = targetable with icon (orange / purple / teal), `detonate` 1 = chosen (shatters),
  2 = not chosen (drops). Listed today by their world titles (a `/Leagues/` path with an icon, LIKELY). Wave modifiers:
  `AfflictionEndgameWaveMods` (14).
- End: `Terrain/Gallows/Leagues/Delirium/Act1Town/Objects/SimulacrumEndMirror` (`simulacrum_over` 2 = targetable), `SimulacrumEndTangmazu`.

### 2.3 Dangers

Hidden monsters dressed as props, `Monsters/LeagueDelirium/DoodadDaemons/DoodadDaemon{Eyes1-3,Spikes1-2,ShardPack1-8,BoneRibcage,
GoatFillet1-2,RhoaFillet,Pimple1}` (base `LeagueAffliction/DoodadDaemons/DoodadDaemonBase`: `visible`, `blocking`; a Proximity
variant): they burst into monsters as the player nears (LIKELY). Chasers `Monsters/LeagueDelirium/Volatile/DeliriumVolatile`
(`invisible`) and `DeliriumVolatileStationary`. Ground buffs `affliction_demon_cold_degen` "Frozen Ground" / "Suelo congelado",
`affliction_corpse_degen` "Putrefaction" / "Putrefacción" (not in `hazards.txt`).

### 2.4 Not in the files

Where the fog's edge is or how long until it passes (no object; only "inside or not" through the player stat, LIKELY); how a shard is
set off; the HUD bar's numbers (whether it prints a percentage).

## 3. Abyss

The chain (KeywordPopups 351, MEASURED text): a pit with fissures branching from it; monsters spawned near the Abyss are weakened;
killing them closes the fissures; when they are closed up to the pit, the pit opens and spawns Abyssal monsters; killing those closes
it; each closed pit may raise an Abyssal Trove; the last one may open the Abyssal Depths.

| Object (path under `Metadata/`) | States (Transitionable value, MEASURED comments) | Name (en / es) | Icon | Listed today |
|---|---|---|---|---|
| Start `MiscellaneousObjects/Abyss/AbyssStartNode` (a crack base) | as the crack | - | `Abyss` | no |
| Fissure segment `MiscellaneousObjects/Abyss/AbyssCrack` (base `AbyssCrackBase`, position serialised) | 1 closed; 2 opening 1/6 "wait for player"; 3-7 opening 2/6-6/6; **8 fully open, waiting**; 9-11 closing slowly; 12-14 closing slowly reverse; 15 closing quickly; 16 closing quickly reverse (9, 12, 15, 16 fire `close_crack`) | - | `AbyssCrackActive` shown from 8; `AbyssCrackInactive` once closing | no |
| Pit `MiscellaneousObjects/Abyss/AbyssNodeBase` (last: `AbyssFinalNodeBase`) | 1 initial; **2 opening and spawning**; 3 closed, failed; 4 closed, succeeded (icon hidden) | objective "Complete all Abysses" | `AbyssPitActive` → `AbyssPitInactive` (3) | yes, "Abismo" while active |
| Trove `Chests/Abyss/AbyssPitChestBase`, `AbyssFinalChestBase`, `AbyssStrongbox` (spawned by `MiscellaneousObjects/Abyss/Chests/AbyssSpawner*`) | 1 emerging (untargetable), 2 targetable, 3 opened | "Abyssal Trove / Coffer / Arsenal / Armoury / Cache" ("Tesoro / Cofre / Arsenal / Armería / Alijo abisal", Large…, …Strongbox) | `AbyssChestActive` → `AbyssChestInactive` | as chests |
| Way down `MiscellaneousObjects/Abyss/AbyssSubAreaTransition` (AreaTransitionToggleableReverse + Timer) | targetable when its timer finishes | areas `Abyss_Depths1-3` "Abyssal Depths" / "Profundidades abisales" | - | as a transition |
| Depths chests `Chests/Abyss/AbyssDepthsChestBase` | `unlocked`; 1 emerging, 2 targetable (after the final rare dies, LIKELY: KeywordPopups 577), 3 opened (offers `AbyssReturnToSurface`) | "Chest" / "Cofre", "Large Chest" | - | as chests |

Monsters: `Monsters/LeagueAbyss/` (factions Lightless, Blackblooded, Legion of the Pit). What marks the weakened monsters is UNSURE
(hidden buffs `abyssal_touched`, `abyss_monsters_damage_taken` exist; no `.ot` names them). The Well of Souls hub (`Abyss_Hub`) has
`AbyssJumpInteractable` "Jump In" / "Saltar"; `AbyssalEndObjectDisplayText` "Embrace Abyssal Power?" / "¿Aceptas el poder abisal?".

Dangers: ground buffs `abyss_desecrated_ground` "Desecrated Ground" / "Suelo profanado", `monster_mod_abyss_mana_siphoner[_outer]`
"Soul Siphoning of Enfeebling / Exhaustion" ("Succión de almas de debilitamiento / agotamiento"), `abyss_mod_apparition_beam`
"Kulemak's Desecration" / "Profanación de Kulemak" (none in `hazards.txt`); `abyssal_wasting` is an on-hit debuff.

Not in the files: how many segments a fissure has and their order (positions only at run time); the weakened-monster mark.

## 4. Breach and Breach Hives

| Object (path under `Metadata/`) | Components and states | Name (en / es) | Icon | Listed today |
|---|---|---|---|---|
| Unstable Breach `MiscellaneousObjects/Brequel/BrequelInitiator` (the maps' breach, LIKELY: "Open all Unstable Breaches") | ControlZone (the ring); `encounter_state` 0 inactive, **1 expanding**, **2 enraged** (stabilised: stronger monsters from the centre), 3 closing enraged, 4 closing not enraged (icon hidden at 3/4) (code comment, MEASURED) | "Fisura" (keyword) | `Breach` | yes, "Fisura" |
| Older breach `MiscellaneousObjects/Breach/BreachObject`, `EndgameBreach` | Transitionable: transitioned = opened; ControlZone | | `Breach` | yes |
| Clasped hands `Chests/Breach/BreachChest`, `BreachChestLarge`, `BreachChest6Large`, `BreachBoxChest01` | Chest; `chest_open` | "Clasped Hand" / "Puño cerrado", "Breachlord's Clasped Hand", "Xesht-Ula's Clasped Hand", "Grasping Coffers" / "Arcas atrapantes" | - | as chests |
| `MiscellaneousObjects/Brequel/LotusHand` | `exists` 1 = blooms, then targetable | `ObjectDisplayTextGraspingMailPlant` "Grasping Orchid" / "Orquídea acechante" | - | no |
| Hive: stabiliser `.../Brequel/BrequelStabiliser` (+`Fortress`) | InteractionAction; `interaction_state` 1 = used (icon hidden), `bomb_defence` 2 = done | "Summon Ailith" / "Invocar a Ailith" | `Breach` | yes, "Fisura" |
| Hive: Ailith `Monsters/Breach/NPC/ChayulaFarmerWild[Follow…]` | the one to defend (Life) | "Ailith" | - | ally |
| Hive: walls `.../Brequel/BrequelBlocker` | TriggerableBlockage; `destroyed` 1 burning, 2 gone | - | - | no |
| Hive: skill objects `.../Brequel/BrequelSkillObject` | `ready` 1 = targetable; `activated`; "Activate the closest Breach Skill" | Ailith's skills (KeywordPopups 980-988: "Xesht's Fervour", "Dreamer's Sight / Inspiration / Gift / Might"…) | - | no |

Progress (MEASURED strings, en / es): `BrequelBreachEnragedNotification` "Breach Stabilised" / "Fisura estabilizada",
`BrequelUnstableBreachCollapsedNotification` "Unstable Breach Collapsed" / "Fisura inestable colapsada", `BrequelStableBreachCollapsedNotification`
"Stable Breach Collapsed" / "Fisura estable colapsada"; hive: `BrequelBreachBombDefenceWaves` "Wave {0}/{1}" / "Oleada {0}/{1}",
"Breach Hive Successfully Destroyed" / "Colmena de fisura destruida", "Failed to Defend Ailith" / "No has logrado defender a Ailith",
"Escape the Hive Fortress" / "Escapa de la fortaleza de la colmena". Player buffs: `breach_walk_buff` "Into the Breach" / "A la fisura",
`brequel_hive_immune_and_damage` "Dreamer's Might", `rarity_vs_brequel_hive_monsters` "Dreamer's Gift".

Dangers: `breach_hand_mage_storm_lightning_aura` "Esh's Storm" / "Tormenta de Esh" (taking lightning damage), `breach_waking_nightmare`
"Waking Nightmare", `BreachWithered` (count), `breach_boss_spider_tether` "Webbed" / "Atrapado en la telaraña" (none in `hazards.txt`).

Not in the files: the ring's radius and how fast it grows or shrinks (it is the ControlZone, unread by the host); how long until it
closes (server).

## 5. Azmeri spirits and wisps

- **The spirit** (KeywordPopups 426, MEASURED text): a wisp that flees as the player approaches; Normal/Magic monsters it touches
  become Spirit-Influenced, a Rare/Unique it reaches becomes Possessed; the more influenced monsters killed first, the richer the
  possessed one. Entity: MonsterVarieties `Metadata/Monsters/TormentedSpirits/TormentedSpiritofthe<Animal><Type>` (`TormentSpirits`,
  22 rows: Owl, Serpent, Primate = Primal; Bear, Boar, Ox = Wild; Wolf, Stag, Cat = Vivid; Rabbit, Fox = Sacred; `…Viper` copies;
  `TormentedSpiritoftheAbyss`), base `TormentedSpirits/TormentedSpiritBase`: an AbstractDaemon with Actor (`MoveForced`, `FollowPath`),
  Pathfinding, Life, **no Targetable**, states `active` (1 = icon shown) and `wisp_time`, MinimapIcon `SpiritActivated` (hidden at
  spawn). Names: "Spirit Of The Owl" / "Espíritu del búho", "… Bear" / "… del oso", etc. (MonsterVarieties, en / es).
- **What tells which monster**: influenced monsters carry the mod `SpiritOf<Animal>Touched` ("Owl-Touched" / "Tocado por el búho",
  "Hare-Touched" / "Tocado por la liebre"…, Mods Name) plus `SpiritTouched{Int,Str,Dex,Sacred}`; possessed ones `SpiritPossessed*` and
  the buff `tormented_spirit_power` "Possessed by an Azmeri Spirit" / "Poseído por un espíritu azmeri" (BuffDefinitions 2720), and
  their possessing daemon `…PossesedDaemon`. Released spirits can manifest again (KeywordPopups 1028).
- Map content around them: Spirit Guide, Azmeri Energisation, Spirit Migration, Sacred Spirit, Azmeri Champion, Swarming Spirits,
  Azmeri Bloodline (`EndgameMapContent` 14, 20-22, 31, 43, 48).
- **Wisps that are not spirits**: `Monsters/LeagueRitual/RitualWispDaemon` "Ritual Wisp" / "Fuego fatuo de ritual" (hidden, cannot be
  damaged; buff `ritual_wisp_buff` "Wisp's Blessing" / "Bendición del fuego fatuo": more Tribute; KeywordPopups 339: within 3 metres);
  the Viridian Wildwood's `Monsters/LeagueAzmeri/GuidingLight/GuidingLightDaemonMaze_` (follows a path; fuel `MiscellaneousObjects/Azmeri/
  AzmeriFuelResupply`, `AzmeriLightBomb`; debuff `azmeri_darkness_debuff` "Ebon Affliction" / "Aflicción de ébano": banished at 10
  stacks; `azmeri_swamp_ground` already in `hazards.txt`; entrance `Terrain/Leagues/Azmeri/Objects/WildwoodEntrancePortal`, `enabled` 1).
- Not in the files: the spirit's speed and flee distance; whether its Life or position stops when it possesses (LIKELY it ends inside
  the possessed monster as the daemon).

Sections 6-10 come from a second pass over the same dumps (spot-checked against the `.ot`). The `MissionTrack*` strings
some of them quote are PoE1 Kirac mission lines still in ClientStrings (LIKELY unused in PoE2); the PoE2 map objectives are the
`EndgameMapObjectives` texts ("Open all Strongboxes", "Activate all Shrines", "Free all Essence Monsters", "Defeat all Rogue Exiles",
"Energise the Vaal Beacons").

## 6. Strongboxes

- Every box is a row of `Chests` under `Metadata/Chests/StrongBoxes/` with no `.ot` of its own; all inherit `Metadata/Chests/StrongBoxes/Strongbox`
  (Chest, Targetable `untargetable_while_player_in_sector`, TriggerableBlockage, InteractionAction; icon `Strongbox`, MinimapIcons 813).
  States (MEASURED handlers): `started` 1 = opened by the player: packs are summoned and the box turns untargetable 2 s later; `started`
  0 = targetable again (fight over, LIKELY); `opened` 1 = looted, icon hidden; `robot` 1 = not rendered. Drops wait for the summoners
  (`chest_delay_drops_until_daemons_finish`, mods 8079/8081/8085: 5-10 packs, map box 6-12, Solidified Corruption 10-20).
- Kinds (`Strongboxes` 50 rows × tiers `Low` 0-44, plain 45-64, `High` 65+, `Expedition` 65+; Chests names, MEASURED): `MartialStrongbox`
  "Blacksmith's Strongbox" / "Caja fuerte del herrero", `CasterStrongbox` "Arcane Strongbox" / "Caja fuerte arcana", `ArmourerStrongbox`
  "Armourer's Strongbox" / "Caja fuerte del armero", `JewellerStrongbox` "Jeweller's Strongbox" / "Caja fuerte del joyero", `ResearchStrongbox`
  "Researcher's Strongbox" / "Caja fuerte del investigador", `MapStrongbox` "Cartographer's Strongbox" / "Caja fuerte del cartógrafo",
  `LargeStrongbox` "Large Strongbox" / "Caja fuerte grande", `BasicStrongbox` "Strongbox" / "Caja fuerte", `OrnateStrongbox` "Ornate Strongbox" /
  "Caja fuerte ornamentada", `GemStrongbox` "Solidified Corruption" / "Corrupción solidificada". Uniques `.../Unique/UniqueVaalStrongbox`,
  `UniqueEzomyteGrave`, `UniqueEtchedBeetle`, `.../VentorStrongbox/UniqueVentorsMysteryBox` (icons 876, 875, 851; names not in Chests: UNSURE).
  Abyss boxes: §3. `StrongboxVarieties` (102) is art only.
- The ambush: monsters `Metadata/Monsters/Strongbox/{Base,Ezomyte,Karui,Maraketh,Vaal,VaalUnique,Corruption,Abyss}StrongboxMonsterBase`
  (Transitionable: transition = emerge; state `epk`); hidden summoners `Metadata/Monsters/Strongbox/Daemon/*` carry counters `monsters_left`
  / `packs_left` (MEASURED names; readable only if the client keeps those daemons: UNSURE). Ezomyte box: `SingleRevivingMonster` revives until
  a final beam. Hazard daemons `.../Daemon/StrongboxChaosDaemon` (ground runes), `StrongboxFlameVolatileDaemon`, `StrongboxIceSpikeDaemon`
  (`IceSpike`, timer `thrust`), `StrongboxLightningDaemon` (which box uses which: UNSURE).
- Strings: `ItemErrorStrongboxLocked` "Target Strongbox is locked." / "La caja fuerte objetivo está cerrada.", `GamepadInteractInfoStrongboxAltOnly`
  "Hold: Apply Currency" / "Mantener presionado: Aplicar objetos monetarios". No HUD counter for one box.

## 7. Shrines

**Steam 27643583, 2026-12-24.** The table fell from 79 to 28 rows (0x12A bytes each).
The row numbers and lesser shrines below refer to earlier builds. The remaining rows have names
and descriptions in ten languages. `ShrineColumns` follows the surviving ordinary shrine IDs
through the player template and buff and checks both ClientStrings keys. With no lesser IDs
it skips the flag search. Duration follows the ordering of the groups (ordinary 45 s, unique 60 s
in this build). Step 3 records the game's row count. A smaller catalog may replace the old one
when all source rows have distinct IDs, buffs and English names and descriptions.

- The world shrine `Metadata/Shrines/Shrine` (+`Shrine_Trigger`) is generic: `Shrine` component, Targetable, Life 100, no StateMachine;
  `ObjectDisplayTextShrine` "Shrine" / "Santuario"; icon `ShrineActive` (778) (MEASURED). `LesserShrine` (Transitionable: `disappear`,
  `DiesAfterTime`), `DarkShrine` ("Darkshrine" / "Santuario oscuro", button "Sacrifice" / "Sacrificio"; transition = used, icon hidden).
- **Which kind it is**: the `Shrines` row is chosen by the server, not the path. The host's `ShrineOffsets` reads `IsUsed` (+0x24) and has the
  Shrines row pointer commented out at +0x30 (`ShrineDatRowPtr`, GameHelper's): reading it would name a shrine before use (offset UNSURE on
  0.5). Otherwise the kind is known after use from the player's buff (MEASURED rows, all 45 s):

| Shrines row: name en / es | Player buff | Effect en / es |
|---|---|---|
| 53 Meteoric Shrine / Santuario de meteoritos | `shrine_fire_2` | You gain Damage as Fire Damage and Meteors rain down around you. / Ganas el daño como daño de fuego y caen meteoritos a tu alrededor. |
| 54 Tempest Shrine / Santuario de tempestad | `shrine_lightning_2` | …as Lightning Damage and bolts strike the ground around you. / …como daño de rayo y unas descargas golpean el suelo a tu alrededor. |
| 55 Freezing Shrine / Santuario de congelamiento | `shrine_cold_2` | …as Cold Damage and freezing shards fire around you in a spiral. / …como daño de hielo y unas esquirlas congelantes se disparan… |
| 56 Gloom Shrine / Santuario de penumbra | `shrine_gloom_2` | …as Chaos Damage and slain enemies can explode… / …como daño de caos, y los enemigos derrotados pueden explotar… |
| 57 Acceleration Shrine / Santuario de aceleración | `shrine_acceleration_2` | increased Skill and Movement Speed / velocidades de habilidades y movimiento aumentadas |
| 58 Divine Shrine / Santuario divino | `shrine_godmode_2` | You cannot be Damaged. / No te pueden infligir daño. |
| 59 Seeking Shrine / Santuario de búsqueda | `shrine_magicfind_2` | increased Rarity of Items Found / rareza de objetos encontrados aumentada |
| 60 Enduring Shrine / Santuario de fortaleza | `shrine_massive_2` | increased Life and Defences / vida y defensas aumentadas |
| 61 Replenishing Shrine / Santuario de recarga | `shrine_regeneration_2` | regenerating Life and Mana / regeneras vida y maná |
| 62 Enlightening Shrine / Santuario de instrucción | `shrine_experience_2` | increased Experience / experiencia aumentada |
| 63 Greed Shrine / Santuario de avaricia | `shrine_goldfind_2` | Monsters you kill only drop gold. / Los monstruos que matas solo arrojan oro. |
| 64 Resistance Shrine / Santuario de resistencia | `shrine_resistance_2` | additional Resistance to Elemental Damage / resistencia adicional al daño elemental |
| 65 Diamond Shrine / Santuario de diamante | `shrine_critical_2` | You always deal Critical Hits. / Siempre infliges impactos críticos. |
| 66 Corrupting Shrine / Santuario corruptor | `shrine_corrupt_2` | All item drops are Corrupted. / Todos los objetos que caen están corruptos. |
| 71 Greed Shrine / Santuario de avaricia | `shrine_noequipment_2` | All Equipment found converted to other items. / Todo el equipamiento que cae se convierte en otros objetos. |

  Lesser shrines (rows 24-29, 20 s): `shrine_acceleration`, `shrine_brutal`, `shrine_regen`, `shrine_massive`, `shrine_resistance`, `shrine_defence`
  ("Lesser Acceleration / Brutal / Replenishing / Massive / Resistance / Impenetrable Shrine"). Each shrine also gives nearby monsters the same
  buff (`shrine_*_2_monster`, MEASURED columns; area UNSURE). The elemental shrines' effect spawns `Metadata/Monsters/Daemon/Shrines/Shrine{Fire,
  Lightning,Cold}Daemon` (the player's own, not a danger).

  **Catalog (2026-11-14, `catalog/shrines.json`, `Poe2UiExtract shrines`, `ShrineCatalog`).** All 72 rows of `Shrines` (row size 0x122) as
  `{id, lesser, buff, seconds, names, descriptions}` in ten languages. Columns, each found by what it holds and checked on named rows: `Id` +0x0;
  `Player_ShrineBuffsKey` +0xD, a key into `BuffTemplates` (665 rows), whose key at +0x8 is the `BuffDefinitions` row, so
  `AccelerationLesser` -> `acceleration_lesser` (template 414) -> `shrine_acceleration`; `IsLesserShrine` +0x80 (set on exactly the six `*Lesser`
  rows); `Description` +0x81 and `Name` +0x91, keys into `ClientStrings` (`ShrineColdActivation` is the flavour line, `ShrineColdName` the name);
  `Duration` +0x59, whole seconds (45 ordinary, 20 lesser and CTF, 60 the unique rows, 12 or 10 PvP and royale). The 15 ordinary rows above reproduce the
  15 buffs of `LeaguePieces.ShrineBuffs`. Several rows share a buff: the rows 0-52 (old, PvP, CTF, royale and lesser rows) give ids without `_2`, so six
  of them are shared by an old row and a lesser one; `ByBuff` returns the lesser shrine for those six (UNSURE: that the old rows are not placed in
  the world, as `LeaguePieces.ShrineBuffs` assumes) and the first row otherwise. The +0x25 key (33 rows) is the monsters' buff, not the player's.

## 8. Rogue exiles

`Metadata/Monsters/RogueExiles/` (base `RogueExileBase`, extends `Monsters/Monster`; `RogueExiles` 14 rows = MonsterVarieties 2184-2197):
`Str/ExileWarrior1-2` "Taua, the Ruthless" / "Taua, el despiadado", "Raok, the Bloodthirsty"; `Dex/ExileRanger1-2` "Bronnach, the Manhunter",
"Adrienne, the Malignant Rose"; `Dex/ExileHuntress1-2` "Nisha, the Fierce", "Izel, Atziri's Chosen"; `Int/ExileWitch1-2` "Vasa, of the Death
Akhara", "Ciara, the Curse Weaver"; `Int/ExileSorceress1-2` "Nyassa, the Flaming Hand", "Hesperia, the Arcane Tempest"; `StrDex/ExileMercenary1-2`
"Ulfred, the Afflicted", "Drusian, the Artillerist"; `DexInt/ExileMonk1-2` "Sondar, the Stormbinder", "Doran, the Deft" (Spanish names in the
same rows). Icon `RogueExile` (854) is shown only while `boss_life_bar` = 1 (static boss life bar on) and hidden at 0 and on death; states
`disable_life_bar`, `light`, `no_talk`, `fleeing`, `lock_on` (MEASURED handlers). They use player skills (`PlayerClass`; `RogueExileModBonuses`
456 rows); engage lines are audio only. Map content: Hunting Grounds, Surprising Alliances, Fleeing Exile, Azmeri Bloodline (possessed
on a spirit's death), Rites of the Rogues. `EntityInfoRogueExileUniqueItem` "Has {0} Equipped" / "Tiene equipado {0}".

## 9. Incursion: Vaal Beacons and the temple (Fate of the Vaal)

- **Beacon in a map** (`IncursionInfoPopup`: energise Beacons to collect 6 Energised Crystals that open Atziri's Temple):
  `Metadata/MiscellaneousObjects/LeagueIncursionNew/IncursionPedestalEncounter` (icon `IncursionArchitectUpgrade`, listed today as "Foco
  vaal"): `activated` 0-1 untargetable (idle / encounter running), **2 targetable** (`ready_to_interact_01`), **3 done** (icon
  `IncursionEncounterComplete`, 993); `open` 1 = portal to the Vaal Ruins open; counters `alive_mons`, `alive_bosses`, `progress`, flags
  `wave_encounter`, `mini_encounter`, `secondary_encounter` (MEASURED handlers; what moves 1 → 2 is server side). Crystals
  `.../IncursionPedestalCrystal_1..6` (`activated` 1 = lit). `.../AtziriShrineEncounter`: title "Ancient Beacon" / "Foco antiguo", "Vaal Beacon" /
  "Foco vaal" once the player has flag `IncursionSourceVaalKnown`; body `ObjectDisplayTextIncursionTokensAcquired0..6` "Energised Crystals
  Acquired: N …" / "Cristales energizados obtenidos: N …" (at 6: "Activate to open a portal to the Vaal Ruins" / "Actívalo para acceder a las
  Ruinas vaal"); `activated` 2/3 ready / claimed (LIKELY); ProximityTrigger radius 100.
- Fight: blood-bather packs, mini-bosses "Quadrilla Sergeant" / "Sargento cuadrila", "Corrupted Abomination", "Royal Sentinel" / "Centinela real",
  "Royal Colossus" / "Coloso real", "High Priest" / "Alto sacerdote", "Unchained Beast" / "Bestia desencadenada" (MonsterVarieties 2662-2675);
  HUD `IncursionBarDisplayName` "Monsters Killed" / "Monstruos matados"; no timer in the scripts.
- **The temple**: hub `IncursionHub` "Vaal Ruins" / "Ruinas vaal", temple areas `IncursionTemple` "Atziri's Temple" / "Templo de Atziri",
  `IncursionTemplePresent` "Lost Temple" (WorldAreas 429-431). Hub objects `Metadata/Terrain/Gallows/Leagues/Incursion/Objects/`: `HubInteractible`
  = the **Temple Console** ("Temple Console" / "Consola del templo"; states `usable`, `insertarmready`, `open`, `active` (1 = untargetable),
  `backonline`), `HubTransition`, `HubDoor`, `AccessChamberRitualBowl` ("Access Chamber Ritual" / "Ritual de la Cámara de acceso", targetable when
  `disconnected` = 0). The console's window places **room cards** on a grid (`Incursion2Rooms` 37 rows: Garrison / Guarnición, Commander,
  Armoury, Smithy, Generator, Spymaster, … Architect's Chamber, Atziri's Chamber, vaults; tiers 2-4 renamed). Rooms in the temple show minimap
  icons `Incursion<Room>Active/Inactive` (939-990, biome rooms 1029-1040), doors `IncursionDoorLocked/Open` (39/40), benches `IncursionCraftingBench*`
  (41-43; states `active` 1 used, `busy`, `single_use_consumed`), medallions (992). Window strings (en / es): "Temple Console", "Room Cards" /
  "Cartas de sala", "Temple Mods" / "Mods. del templo", "Place a room" / "Colocar una sala", "Click to face Atziri" / "Haz clic para enfrentarte a
  Atziri", "Temple Complete" / "Templo completado", "Completed Temple Rooms ({0}/{1})" / "Salas del templo completadas ({0}/{1})", "Energise {0} more
  Beacons to enter the Vaal Ruins" / "Da energía a {0} focos más para acceder a las Ruinas vaal", `GamepadShowIncursionTempleUseDesc` "View Temple Map" /
  "Ver mapa del templo"; errors "Place up to 3 Restricted Rooms before continuing.", "Temple is not yet complete. Are you sure you want to leave the area?",
  "Atziri's Chamber is not connected to the rest of the temple."
- **The console's window, read live (2026-11-27, 0.5.5f; dumps `ui-tree-InGameState-20261127-115000/121908/125033.txt` of the play copy;
  reader `UiSemantics.TempleMap.cs`, pure `TempleGrid`).** One holder (`[0,1,17,2,8,0]` that day) holds: the 9x9 grid, 81 buttons
  named `"(row, column)"` in one child; Atziri's Chamber `"(9, 4)"` alone in another; the Room Cards list (`Cartas de sala`, a card
  = 4 children: frame, two marks, caption); the bar with "entrar al templo" + `<<xbox_button_rb>>`, the crystal counter
  `<<incursion_temple_tokens>> 2/60` (icon `Incursion2TokenCounterIcon`) and six 36x36 pips; Temple Mods (`mod_label`). The cells have
  no text: a room or path is named by its **tooltip** (a path's tooltip is its title alone, a room's adds its effect and tier,
  "Guarnición nivel 1"); an empty cell has none (MEASURED).
  - Orientation: row 0 holds the Vestibule at `(0, 4)`, rows grow toward Atziri (screen up-right), columns screen down-right; the cross
    moves along the axes: up = row + 1, right = column + 1 (right (1,4)→(1,5), down (2,4)→(1,4), left (3,4)→(3,3)) (MEASURED).
  - Idle, only cells with a room carry the navigable bit (0x0E). **A card held** (A on it): its frame child (index 0) is drawn, the list
    slides left (x −274), "Cerrar [B]" becomes "Cancelar [B]", and **exactly the cells the card can go on** take the navigable bit:
    Camino held, 7 free cells, each beside a path or the Vestibule, none beside a room alone; a room card had 12 (MEASURED). So paths
    lead on and rooms hang off them; a room beside rooms only is cut off (LIKELY, `TempleGrid.Reached`). A placed room adds its
    effect to Temple Mods at once (Laboratorio de alquimia: "Rareza … +10%").
  - In the temple, LT + up opens the same window as its map (no cards); its cells showed **no "you are here" or completed mark** in
    the element tree (visible dump 12:50; flags and children as in the hub). Where the player stands and which rooms are done must
    come from memory (cell fields or the room entities' `Incursion<Room>Active/Inactive` icons): not found yet.
  - Inside the temple only near entities are in the list (entities dump 12:42, 32 within ~230 units): `RoomDoor`,
    `RoomBlockerVisuals` (shut doors), the benches; no room icons. The bench `IncursionBenchCampaignCurrency` "Mesa de trabajo regia"
    carries the icon **"IncursionCraft"** (not the table's `IncursionCraftingBench…`), states `active, single_use_consumed, busy, benchtype`.
  - **Where the player stands and which rooms are done: what the files and the 2026-11-27 log say (offline pass, same day; scratch
    dumps only, nothing shipped).**
    - *How the area is built.* `IncursionTemple` (WorldAreas 430, Topologies 1301) and `IncursionTemplePresent` (429, Topologies 1300) are
      assembled from room files: `Terrain/Gallows/Leagues/Incursion/Graphs/incursion.dgr` (past; `Size: 7 10`, 26 nodes named after rooms:
      entrance, alchemylab, armoury, commander, … map_boss, atziri_leadup, atziri_arena) and `incursion_present.dgr` (`Size: 7 7`, 18 nodes);
      room sets `generate.rs` / `generate_present.rs` list the `.arm` files (`Rooms/Past_Rooms/<room>_3open|4open_NN.arm`, `Rooms/Past_Paths/
      cnr|end|quad|st|tri_NN.arm`, `Rooms/Fills/fill_01.arm`, `Rooms/Unique/…`). The two graphs are fixed templates (7 wide, not the console's
      9x9): the console's layout is not in them, so the server must generate the real one from the player's cards (LIKELY; the files
      cannot say how). MEASURED: **every room and path `.arm` is one slot of 11x11 sub-tiles** (`k 11 11` in all 100+ files read; sub-tile
      = 23 grid cells, `rooms.md`), i.e. **253 grid cells = 2750 world units per cell** (grid cell = 250/23 world units, `WorldToGridConvertor`);
      uniques: entrance `past_entrance_01` / `present_entrance_01` 21x11 (2 cells wide), `atziri_arena_01` 21x21, `atziri_leadup_01` 11x31
      (3 long), architect 11x11. Each room places its own `Objects/MinimapIcons/<Room>T<tier>MinimapIcon` at the slot centre (garrison
      `.arm` line 74: `126 126`), a `"checkpoint"` named point and a `CheckpointLocation` (MEASURED in the `.arm` files).
    - *Doors give the lattice.* The entity dump 12:42 (player at grid (527,739)) holds two `RoomDoor` (+ `RoomBlockerVisuals`) at grid
      (633,748) and (518,863): exactly the middle of one edge of a 253x253 slot, ±11.5 (door tile): slot x 391.5-644.5, y 621.5-874.5, the
      player inside (MEASURED arithmetic; checks the 253 pitch). Also "Small unexplored ground left behind at cell 436,1380" (12:37:32),
      so the map is at least 5.4 slots tall. **Not determinable from files:** the grid origin (the slot lattice phase was 138.5 / 115.5
      cells here, a sub-tile multiple +0.5), which world axis is the console's row and which the column, the sign of each, and where the
      Vestibule's 2-wide slot sits against column 4. Calibrate at run time: the spawn is in the Vestibule, the doors snap the lattice, and
      the first completed room next to it fixes the axes.
    - *What "room completed" is.* **`CompletionNotifications` row 9 `Incursion2RoomCompleted`** ("Room Completed" / "Sala completada",
      popup art `QuestMessageBackgroundIncursion`, sound 1263) and row 10 `Incursion2TempleCompleted` ("Temple Complete" / "Templo
      completado"); both MEASURED. Live 2026-11-27 each room completion produced, in this order: the quest tracker line **"Salas del
      templo completadas (N/7)"** (ClientStrings "Completed Temple Rooms ({0}/{1})", N = rooms done, 7 = rooms to do in that temple; N went
      0→1 12:37:30, 2 at 12:39:45, 3 at 12:54:54, 4 at 12:58:38), the popup text "Sala completada" (`Screen TextsAppeared layer 12`, 20 ms
      apart) and, ~0.3 s later, a "Nuevo punto de control" (the room's `Checkpoint_Incursion` / `Checkpoint` entity appearing). So the
      mod already sees every completion twice (counter + popup); what is missing is which room. Room objective (clear / boss / event):
      not in the files; from the log the Garrison/Alchemy rooms are monster rooms ("Fanático sangriento" just before 2/7) (LIKELY).
    - *Which objects flip.* `RoomDoor.ot`: states `locked=0; open=1; is_access_chamber_or_architect; current_unlocked; required_unlocked`,
      `TriggerableBlockage`, targetable while `open` = 0; both doors read `open` 1 at 12:42 (MEASURED dump). `RoomBlockerVisuals.ot`:
      state `active` (1-4 = force wall animation, 0 = down); both 0 at 12:42. `RoomArenaBlocker` / `RoomMonsterBlocker`: `active`, collide
      with `in_active_boss_arena` / `monster_is_incursion_monster`. **`IncursionRoomMinimapIcon.ot`** (base of every `<Room>T<n>MinimapIcon`):
      `define_shared_state = "room_complete = 0; monsters_defeated = 0;"` and a `MinimapIcon` (the leaf names the Active icon, e.g.
      `IncursionGarrisonActive`; the Inactive twin is the table's next row, MinimapIcons 939-990 in pairs Active/Inactive). **These two
      states are the only per-room completion flags in the data** (MEASURED names; nothing says when each flips, LIKELY `room_complete`
      1 on completion). The object has no `Positioned`/`Render` component, and the 12:42 entity dump (369 lines, 32 within ~230 units)
      shows no such entity near the player, so the mod's list does not show them (UNSURE why: filtered, not sent, or not in range).
      MinimapIcons rows have nothing "always shown" (all Incursion rows 939-990: radius 2/2, pointer max distance 250, the common default).
    - *Anything client-side with the layout.* No table (`Incursion2Rooms` 37 rows, `Incursion2RoomPerLevel` 81, `Incursion2EncounterTilePerArea`
      144 of (Area, one id), `Incursion2TempleLevelPerCharacterLevel`, `Incursion2Medallions`) holds a layout or a state; they are static.
      Stats named incursion / temple: `map_incursion_temple_room_level_override` (24282), `map_incursion_temple_level_+` (25888),
      `map_incursion_room_*` (26508-26511, 26578, 26854-26856) are map mods, **no stat counts rooms done or marks the current room**.
      `Rulesets` row 91 `IncursionTempleRules` (and 90 `IncursionHubRules`) exist (flags 1/1 and 1/0), as the Trial's row 49 does with
      its round at +0x1A8: the client keeps one ruleset object per row, filled from server packets (exe-layouts.md "Rulesets"), so the
      temple's room list is most likely there; **not examined in the exe**. The 12:36 log reads "Rulesets: … 1 of this area:
      AncestralOmenRules" in the temple (row 91 not yet present at arrival, LIKELY created on its first packet): the next probe is
      `Rulesets read` on row 91 once a room is done. The mod's region word ("Esquina inferior izquierda" at the spawn, "Borde izquierdo", "Centro
      del mapa") is screen-axis (`MapCorner`, `ScreenProjection.Axes`), not the console's.
    - *Web (2 sources, thin; poe2wiki blocked).* The temple console shows a 9x9 grid with the Foyer and Atziri's Chamber on opposite
      sides; you place rooms and paths from cards; "once you step inside, there is no going back" (poe-vault). No source states the
      completion condition, whether doors lock, or that the temple is physically that grid (UNSURE; the 11x11 slots are consistent with it).
    - *Plan the files support (LIKELY):* (a) slot lattice from `RoomDoor`s + Vestibule spawn, (b) the current slot = floor of (position -
      origin) / 253, (c) on "Sala completada" take the room's cell as the slot the player stands in, and name the next room from the
      console's room/path graph read earlier in the hub (the mod reads those cells' tooltips already), (d) check `room_complete` /
      ruleset row 91 for a data-driven version once measured.
    - *What the plugin does (2026-11-27, unit tests only, not yet heard in a temple).* `TempleSlots` cuts the area's walkable grid
      into 253-cell slots: the slot lines are the phase whose lines the fewest walkable cells cross (each slot is walled, doors
      aside; the middle of that run), a slot holds ground at 5% of the fullest's. The console's map (`TempleRun.Layout`, published
      by the map's reader whenever its tooltips are read, in the hub or with LT + up in the temple) is laid on the slots by trying the
      8 turns and every shift: the 81 cells and Atziri's Chamber must hold ground exactly where the map has a room or path, 2 wrong
      at most; two equal fits are told apart only by the spawn slot (at or beside the Vestibule), else nothing is said. The log
      line "Temple: slot lines at …, ground ###./…; the map's N cells lie turned (…) from slot (…), K wrong" (or "fit no single way")
      is the check. `TempleWatch` then says a room's title on walking into it (", completada" once done), marks the room stood in
      as done when the tracker's "(N/M)" rises, and says "Próxima sala: X" with the scanner's way to its slot's middle (nearest not
      done along the paths, Atziri's Chamber once N = M); the map's cells add "estás aquí" and "completada". `TempleRun` keeps the
      last map and the rooms done, with the instance's area hash, in `config/temple.json` (kept by the updater): a restart of the mod
      in the same temple keeps both; another instance starts with none done.
- Dangers: ground buffs `architect_ground_blood*` "Boiling Blood" / "Sangre hirviente" (in `hazards.txt`), `vaal_cloud` "Corrupting Smoke" / "Humo
  corrupto"; wall turrets `Monsters/LeagueIncursion/WallTurrets/WallTurret*`. Bosses (Xipocado, Atziri): [boss-mechanics.md](boss-mechanics.md).
- **Act 3's Ancient Beacons are this object** (MEASURED 2026-11-18, Las criptas venenosas: "Misión: Focos antiguos. Activa el foco
  antiguo", then "Activa cinco focos antiguos adicionales" once `IncursionPedestalEncounter` reached `activated` 3). The tracker names them
  by `AtziriShrineEncounter`'s first title, so the beacon carries that title as its `Subject` and the quest matcher reads it: listed under
  Quest and sounded as a quest object while the tracker asks for them; elsewhere an encounter with its Vaal voice.
- Not in the files: the grid's layout and connections (window data), what the beacon waves are and how long.

## 10. Essence

- Monolith `Metadata/MiscellaneousObjects/Monolith` (+`Monolith_Landmark`, big `SuperMonolith` with `SuperMonolithController.fight_status` 1 started,
  2 over; small `MiniMonolith` around each prisoner, no icon): icon `Essence` (27), Targetable while `disabled` = 0; **Transitionable 1-4**: 1 intact,
  2-3 cracking (`CrackLevel1/2`), **4 shattered** (untargetable, icon hidden, deleted 5 s later, sound `OpenEssence`); `num_essences`, `has_greater`,
  `has_corrupted`, `is_corrupted` (2 = Vaal shatter) (MEASURED). Listed today as "Esencia: <monster>".
- The prisoner's essence is its monster mod (`Essences.MonsterMod`; `Mods.Name` e.g. `MonsterEssenceModFire1` "Essence of Flames" / "Esencia de
  llamas"): Body / cuerpo, Mind / mente, Enhancement / mejora, Abrasion / abrasión, Flames / llamas, Ice / hielo, Electricity / electricidad, Ruin /
  ruina, Battle / batalla, Sorcery / hechicería, Haste / celeridad, the Infinite / infinito, Seeking / búsqueda, Insulation, Thawing, Grounding,
  Alacrity, Opulence, Command; corrupted Hysteria, Delirium, Horror, Insanity; Abyss, Breach. Freed: hidden buff `monolith_monster_freedom` (694).
  Text `MonolithHelperText` "The monster is imprisoned by powerful Essences." / "Este monstruo está aprisionado por Esencias poderosas."
- Dangers (ground objects of essence monsters, MEASURED paths under `Metadata/Monsters/EssenceModDaemons/`): `EssenceModCold1/ColdEssenceDeliveryObject`,
  `EssenceModFire1/FireEssenceModSolarOrb`, `EssenceModMana1/EssenceManaBlastZone`, `EssenceModSpeed1/SpeedEssenceTimeTrap`, `EssenceModChaos1/ChaosEssenceVine`,
  `EssenceModDefense1/EssenceBoneWall` (`tilted`), `EssenceModHysteria/HysteriaOrbDaemon`, `EssenceModInsanity/EssenceInsanityProxTrigger`.

## 11. Ritual groups (Forbidden Rites, 0.5.5)

Rituals now come in groups per campaign area: `RitualWorldAreaGroups` (41 areas, e.g. `G1_2` boss `Metadata/Monsters/Hags/UrchinHagBoss`,
`G1_3` `MudBurrower/MudBurrowerHeadBoss`; flag `<area>_GroupRitualCompleted`) and `RitualAreaCompletionFlags` (38,
`ForbiddenRitesAreaComplete<area>`) (MEASURED). The altar is unchanged (`Terrain/Leagues/Ritual/RitualRuneInteractable`: `current_state`
1 ready, 2 running, 3 done → icon `RitualRuneFinished`; already listed). New lines: "You have completed all of the Rituals in the Area" /
"Has completado todos los rituales del área" (`RitualHUDButtonPopupCompleted`), "You have already completed this area's Rituals before."
Ritual wisps: §5.

## 12. What the plugin needs

Minimal additions, ordered by value to a blind player. Paths are exact (`@` tails stripped as today); "sure" is how sure the signal is.

**Host first** (each unlocks several rows below): (a) expose `Transitionable.CurrentStateEnum` (+0x120 is declared in `TransitionableOffsets`;
verify on one Abyss pit or Essence monolith); (b) check in one entity dump whether the `StateMachine` list carries client-only states (Expedition
`in_placing_range`) and whether `ExpeditionPlacementIndicator` is in the entity list; (c) try `ShrineOffsets` +0x30 (Shrines row pointer).

| # | Mechanic | Rule (what to key on) | What to say / sound | Sure |
|---|---|---|---|---|
| 1 | Verisium Remnant (campaign and maps) | List `Metadata/MiscellaneousObjects/Expedition2/Expedition2Encounter` (+`Expedition2EncounterQuest`) in Encounters while `activated` ∈ {0,1,2,5,6} (icon `Expedition2RemnantActive`); name "Remanente de verisium" (KeywordPopups 346) | `activated` → 1 "Remanente: abre el tomo de runas"; → 5 "Oleadas del remanente"; → 6 "Remanente: recompensa lista"; → 7 drop it. The Tome window is a window (generic reader; its strings in §1.4) | MEASURED states (code comment) |
| 2 | Expedition markers | New Encounters entries (or an "Expedición" category) for `Metadata/MiscellaneousObjects/Expedition/ExpeditionMarker` by its minimap icon: `ExpeditionChest1/2/3` "cofre", `ExpeditionEliteMonster` "élite", `ExpeditionRegularMonster` "monstruos", `ExpeditionLeagueSpecificMonster`, `ExpeditionBoss` "jefe"; `ExpeditionRelic` (`ExpeditionPOI`) "reliquia"; drop when `expedition_detonated`/icon gone | where the treasure is before placing charges | MEASURED paths and icons; kind ↔ icon LIKELY |
| 3 | Expedition placement | While placing (indicator entity present, or HUD "Colocando explosivos"): on each move say how many markers have `in_placing_range` = 1, by kind ("cubre 2 cofres, 1 élite"); `ExpeditionPlacementIndicator.blocked` = 1 → "no se puede colocar"; distance and side of the indicator from the player and from the last `ExpeditionExplosive`; a soft tick per marker entering range. After each placement read the HUD "Explosivos colocados: X/Y". Fallback without client states: markers within a radius of the indicator (radius to measure live) | the blast's reach, the chain's end, the count left | paths/states MEASURED; readability of client states UNSURE |
| 4 | Expedition detonator | `ExpeditionDetonator.explosives_placed` → 1 "Detonador listo"; `activated` → 1 "Detonando"; each `ExpeditionExplosive.activated` → 1 a muffled thud at its place | the chain's progress | MEASURED |
| 5 | Delirium fog | Player stat `is_in_affliction_fog` 1 → 0: urgent "Fuera de la niebla" (and 0 → 1 "En la niebla"); while in the encounter, a short tick every few seconds outside it | the one way to keep the encounter alive | stat MEASURED; that it is set on the player LIKELY |
| 6 | Delirium shards and Grand Mirror | List `Metadata/MiscellaneousObjects/Delirium/DeliriumShard*`, `DeliriumMirroredBoss`, `DeliriumAddDeliModsToRares`, `DeliriumBossSpawnsGrandMirror` while `visible` = 1 and `detonate` = 0 (mod's names: "fragmento: jefe", "portal", "élite", "pausa la niebla", "modificadores"); `DeliriumGigaMirror` while `enabled` = 1 "Espejo grande" | where the events are | MEASURED |
| 7 | Simulacrum | `DeliriumSimulacrumObject`: `active` → 0 "Oleada N de 7 lista: interactúa con el espejo"; → 1 "Oleada N"; → 2 "Simulacro completado"; `wave` gives N | wave progress | MEASURED states; label text LIKELY |
| 8 | Azmeri spirit | List MonsterVarieties ids starting `Metadata/Monsters/TormentedSpirits/TormentedSpiritofthe` (not `…PossesedDaemon…`) while `active` = 1, named by MonsterVarieties ("Espíritu del búho"); an enemy with buff `tormented_spirit_power` is said "poseído"; with a `SpiritOf*Touched` mod "tocado" | follow the fleeing wisp; know which rare it reached | MEASURED ids, state, buff, mods |
| 9 | Abyss | With (a): list `MiscellaneousObjects/Abyss/AbyssCrack` segments in state 8 (open) as a trail to the pit ("grieta"), nearest first; `AbyssNodeBase` state → 2 "El abismo se abre", → 4 "Abismo cerrado", → 3 "Abismo fallido"; troves are chests already | follow the fissure, know when the pit fights | MEASURED comments; reader needs (a) |
| 10 | Breach | `BrequelInitiator.encounter_state` → 1 "Fisura abierta", → 2 "Fisura estabilizada: monstruos en el centro" (if the HUD line is not already read), → 3/4 "Fisura cerrada"; hive: list `Brequel/BrequelSkillObject` while `ready` = 1 ("habilidad de fisura"), say Ailith's life when low (`Monsters/Breach/NPC/ChayulaFarmerWild*`) | progress; the ring's edge stays unknown (ControlZone) | MEASURED states |
| 11 | Shrines | Name before use from the Shrines row (c), else after use from the player's new `shrine_*` buff (§7 table: name and effect) | what the shrine did | buff ids MEASURED; row pointer UNSURE |
| 12 | Strongboxes | `Metadata/Chests/StrongBoxes/*`: name from `Chests.Name` (§6); `started` → 1 "Emboscada"; `started` → 0 with `opened` = 0 "Caja fuerte lista para abrir"; `opened` → 1 drop | when the box can be opened | handlers MEASURED, meaning LIKELY |
| 13 | Rogue exiles | Enemies starting `Metadata/Monsters/RogueExiles/`: say "Exiliado: <nombre>" once when `boss_life_bar` → 1 | who and when the fight starts | MEASURED |
| 14 | Vaal Beacon | `IncursionPedestalEncounter.activated` → 2 "Foco listo", → 3 "Foco completado", `open` → 1 "Portal a las Ruinas vaal"; read the `AtziriShrineEncounter` world body (crystal count) on approach | beacon progress | MEASURED handlers |
| 15 | Essence | With (a): monolith state → 4 "Esencia liberada"; name the prisoner's essence from its `MonsterEssenceMod*` mod name | when the fight starts | MEASURED |
| 16 | Hazard alarm | Add to the hazards extractor or a league list: `expedition_ele_fire_tornado`, `expedition_ele_cold_tornado`, `expedition_ele_lightning_tornado`, `affliction_demon_cold_degen`, `affliction_corpse_degen`, `abyss_desecrated_ground`, `monster_mod_abyss_mana_siphoner` (prefix covers `_outer`), `abyss_mod_apparition_beam`, `breach_hand_mage_storm_lightning_aura` (check why the extractor skipped them) | standing in harm | MEASURED buffs |
| 17 | Ritual groups | Altar `current_state` → 3 "Ritual completado"; the area line "Has completado todos los rituales del área" is HUD text | group progress | MEASURED |

Cannot be had from the files (one look in a run settles each; no planning on the user's play): the Expedition charge count, reach and radius
values and the blast order; Delirium's fog edge distance and how a shard is set off; Breach's ring radius; how many fissure segments an Abyss has;
the Tome and Temple Console windows' trees; which strongbox summons which packs; the weakened-Abyss-monster mark.

## 13. What the plugin does (2026-11-14, unit tests and the data step only; never played)

Built on §12 as one table (`LeaguePieces`: objects by file, the states that keep one listed, the state changes that are news, the
shrine buffs), one pure news logic (`LeagueNews`, `PlacementNews`, tests `LeagueTests`) and one watch (`LeagueWatch`, setting
`AnnounceLeagues`, on by default). Every file, state, icon, buff and monster name a rule matches was found in the install by the data
step "game names" (`catalog/game-names.txt`, rule `LeaguePieces`); that step now also reads the states a script declares with
`define_shared_checkpoint_state` (the Vaal Beacon's `activated`) and the client's own `define_state` (`in_placing_range`, the
placement indicator's `blocked`).

- **Listed** under Encounters (one hook in `EntityCatalog.Classify`): the Verisium Remnant while `activated` is 0, 1, 2, 5 or 6, untargetable
  or not; each Expedition marker by its icon ("Cofre de expedición", "Élite de expedición", "Monstruos de expedición", "Monstruos
  especiales de expedición", "Jefe de expedición"), with no sound and kept out of the encounters' one voice (kind `expedition_marker`);
  the Logbook relic while its icon is `ExpeditionPOI` and `exploded` = 0; each Delirium shard by its event ("Fragmento de delirio:
  portal", "…: jefe", "…: pausa la niebla"…) while `visible` = 1 and `detonate` = 0; the Grand Mirror while `enabled` = 1; an Azmeri spirit
  by its MonsterVarieties name while `active` = 1 (not its possessing daemon); a Breach Hive skill while `ready` = 1. The game's own name
  (Render, then the world title) wins over ours, but for the markers.
- **Said** (`LeagueWatch`), each change once per object and area (what an object shows when first seen is no news, but an exile already
  fighting): the remnant's tome (→ 1), waves (→ 5), reward (→ 6), spoiled (→ 3, 4, 8); "Detonador listo", "Explosivos detonados" (the
  game's lines); the Delirium mirror walked through; the Simulacrum's "Oleada N de 7" (the `wave` index + 1), a wave cleared, its end; a
  Breach open, "Fisura estabilizada", "Fisura estable / inestable colapsada"; a strongbox's ambush and "ya se puede abrir", by its name; a
  rogue exile as its life bar comes on ("Nombre, exiliado renegado"), once; a monster an Azmeri spirit possessed (buff
  `tormented_spirit_power`), once; the Vaal Beacon ready, complete, its portal open; a ritual won (`current_state` 2 → 3); an Abyss pit
  closing (icon → `AbyssPitInactive`, failed or not); a shrine just used by its name and effect, from the player's new `shrine_*_2` buff
  (15 rows; `buff-names.json` holds only debuffs and curses, so the §7 table's texts are phrases); the Delirium fog, "En la niebla" and
  "Fuera de la niebla" (urgent), from the player stat `is_in_affliction_fog`, only once a mirror of the area has been walked through.
- **Expedition placement**, defensive: while `ExpeditionPlacementIndicator` is in the entity list or a marker, relic or remnant reads
  `in_placing_range` = 1, what the charge at the cursor would blow is said as it changes, at most every 700 ms ("Cubre 2 cofres, 1
  élite", "No cubre nada"); `blocked` → 1 "No se puede colocar aquí"; a new `ExpeditionExplosive` "Explosivos colocados: N" (the
  distinct charges seen in the area; one undone is not taken off). Without the client states all of it stays silent.
- **Hazard alarm**: `Poe2UiExtract hazards` takes the league buffs of §12 row 16 (list `LeagueGround`). They were skipped because their
  descriptions say only "You are taking … Damage over time" ("inside the Tornado", or nothing of where), which neither a ground type nor
  the extractor's "standing in" rule catches. The fog stat joins `catalog/game-ids.txt` (key 10259).

**Log lines to read in a first session:** "League piece seen: <file>: <state=value, …>; icon <icon>" (each followed object's states as
first read and at each new combination: it confirms every rule, the marker icons, whether `in_placing_range` reaches the host at all
and whether the placement indicator is in the entity list) and "League monster seen: <file>: buffs …" (a mechanic's monster's buffs, once
per file, and any possessed monster's).

**Left, each for its reason** (as of the afternoon; §14 closes the fissures, the pit, the Essence and the shrine's name): Abyss fissures (an `AbyssCrack` carries the `AbyssCrackActive` row from its construction, hidden until
state 8, and the host's MinimapIcon reads the row, not whether it is shown: an open fissure cannot be told from a closed one without
`Transitionable`'s state); the pit opening and the Essence shattered (§12 rows 9, 15: `Transitionable`'s current state, unread); Breach's
ring (ControlZone); a shrine named before use (the Shrines row pointer, unvalidated); the lesser shrines (older buff ids shared with other
shrines, Spanish names not in this research); Ailith's life; the charges' thud and a tick outside the fog (a new sound needs the user's
ear); the remnant's Tome and the Temple Console (windows: the generic reader). LIKELY only: which marker icon is which find; `started`
→ 0 of a strongbox meaning "can be opened" (the box may open itself after the ambush, `opened` → 1, which is not said); remnant value 3
as spoiled (the script's comment says a recipe was pending as the detonation began, so it may still run, → 5, which is said).

## 14. Second pass: the exe and the files the first pass skipped (2026-11-14, evening)

Asked by the user ("no puedes investigar un poquito más? buscar más a fondo en los archivos del juego, o el mismo exe"). Two studies: the
exe as a file ([exe-layouts.md](exe-layouts.md), "League components") and the parts of the files the first pass did not open. Dumps and
scripts in the session's scratch folder only (`files2/`: `dumper.exe` of `tools/research/gamedata` with `EXTS=.ot|.ui,.xml|.ao,.epk|.csd`,
tables through `dat.py`).

**What the first pass missed in the files.** There are no `.otc` or `.aoc` files: the client part of an object is the `client { … }` block
at the end of its own `.ot`, and it holds the client-only states, the Transitionable hooks and the minimap icon calls. Only 127 `.ui`
files exist (tutorial panels, `hud.ui`, settings): the Ultimatum, Tome, Temple Console, Delirium, Breach and Ritual windows have no layout
file. `GameConstants` (121 rows) holds nothing of the leagues.

- **Essence** (`Metadata/MiscellaneousObjects/Monolith.ot`, MEASURED). `Transitionable { num_states = 4 }`: 2 and 3 play `CrackLevel1` and
  `CrackLevel2`, 4 plays `Shatter`, removes its collision and deletes it 5 s later; the client at 4 does `DisableTargetable`,
  `HideMinimapIcon` and takes the `EssenceImpale` effect off `this.monster`. Shared states `disabled`, `num_essences`, `has_greater`,
  `has_corrupted`, `is_corrupted`, `exalted_count`, `immediate_kill`. `MiniMonolith.ot` (the small crystals around it: `is_mini_monolith`,
  4 states, no icon, no target) and `SuperMonolith.ot` (a map's great one, never deleted) are the same thing. The held monster carries the
  stat `monster_inside_monolith` (Stats 4785) and, freed, the hidden buff `monolith_monster_freedom` (BuffDefinitions 694); no buff marks it
  while held. Essence names are Mods rows `MonsterEssenceMod*` (4782-4846; `Essences.MonsterMod`).
- **Abyss** (`AbyssCrackBase.ot`, `AbyssNodeBase.ot`, MEASURED). A fissure has 16 states: 1 closed, 2-7 opening, **8 fully open** (the one
  state its icon `AbyssCrackActive` is shown in), 9-11 and 12-14 closing slowly, 15-16 closing quickly (icon `AbyssCrackInactive`). A pit
  has 4: 1 closed, 2 opening and spawning (icon shown), 3 failed (icon `AbyssPitInactive`), 4 won (icon hidden). `AbyssStartNode` has the icon
  `Abyss`. How many segments a fissure has is decided as the area is built. The game's words (KeywordPopups 351, es): "abismo", "foso",
  "grietas": monsters born near are weakened; killing them closes the fissures; once closed all the way to the pit, the pit opens.
- **Expedition** (`ExpeditionHighlightable.ot`, MEASURED). Client states on a marker, a relic, a remnant: `in_placing_range` (the charge at
  the cursor would reach it), **`in_range`** (the charges already placed reach it: the "placed" glow), `glow_epk`, `placed_epk`,
  `inherent_explosion_indicator`. Shared state `inherent_explosion_radius` (default 0): `FaridunExplosive` 80, `OilWell` 110,
  `ExplodingFill_BoomBarrel` 60, objects that blow with the chain. The base count of charges, the blast radius and the placement range are
  in no file (only the scaling stats `map_expedition_explosives_+%`, `map_expedition_explosion_radius_+%`,
  `map_expedition_maximum_placement_distance_+%`); the HUD line `SideEncounterExpeditionPlacedCount` "Explosivos colocados: {0}/{1}" gives
  the total at run time. Each charge waits until most monsters of the one before are dead (web, poe2db.tw/us/Expedition).
- **Breach.** `BrequelInitiator.encounter_state`: 0 inactive, 1 expanding, 2 enraged, 3 closing enraged, 4 closing not enraged. Every
  `ControlZone { }` of the Breach files is empty: no radius, no growth, no duration in any file or table. Across the game 343 files have a
  `ControlZone` block; its keys are `condition` ("players", "local_player"), `radius` (0 to 80; 25 to 60 common), `on_enter`, `on_exit`,
  `on_empty`, the flags of the exe study, `required_quest_flag`, `disable_quest_flag`; a script can set the radius later
  (`SetControlZoneRadius`: 0, 15, 30, 200 seen).
- **Delirium.** `AfflictionConstants` (18 rows): `FogBankInitialDepth` 10, `BaseFogBankMaxDepth` 100, `FogBankSpawnDelayMs` 400,
  `SpecialEventShardSpawnDonutMinRange` 30, `…MaxRange` 100, `MinimumDistanceBetweenEvents` 100, `SimulacrumWaves` 7. The fog is laid by
  depth over the ground's nodes, not as a circle: there is no radius to read. A mirror timer exists (stats
  `map_killing_rare_monsters_pauses_delirium_mirror_timer_for_x_seconds`, `…any_monster…_for_x_ms`; a unique kill pauses it 10 s, a rare
  3 to 5 s: web, poe2db.tw/us/Delirium). A shard has no trigger of its own in its file: "shatter when you get near them" (KeywordPopups).
  The campaign's encounter (`Terrain/Gallows/Act4/4_2_2/Objects/DeliriumEncounter.ot`) has a state `fog`, 1 on and 2 off.
- **Shrines.** One object file for every kind (11 `ShrineVarieties` rows differ only in looks): the kind is the Shrines row the server
  sends, kept in the component (exe study). The six lesser shrines are Shrines rows 24-29, 20 s, buffs `shrine_acceleration`,
  `shrine_brutal`, `shrine_regen`, `shrine_massive`, `shrine_resistance`, `shrine_defence` (BuffDefinitions 252, 253, 255, 265, 268, 266,
  through `Player_ShrineBuffsKey`).
- **Strongboxes.** The box's kind changes the loot, not the monsters: Chests tags `martial_strongbox` (Blacksmith's), `caster_strongbox`
  (Arcane), `armourer_strongbox`, `jeweller_strongbox`, `currency_strongbox` (Researcher's), `waystone_strongbox` (Cartographer's),
  `basic_strongbox` (Large, plain, Ornate). The packs come from the area's culture (`MonsterSummonDaemonBase.ot`:
  `PreloadStrongboxPacks('Ezomyte' / 'Maraketh' / 'Vaal' / 'Karui')`); `ChestSummonStrongboxImplicit` summons 5 to 10 packs (Cartographer's 6
  to 12, Abyss boxes 4 to 8).
- **Trial of Chaos.** The objective of each round kind is `UltimatumEncounterTypes.Name` (en / es): Slay "Mata a todos los monstruos",
  Survive "Sobrevive", Collect "Implanta los núcleos de alma", Escort "Escolta a la estatua", Sacrifice "Sacrifica monstruos", Destroy
  "Destruye los ídolos", Boss "Mata al jefe". HUD strings (ClientStrings): `UltimatumWindowRound` "Ronda {0}/{1}",
  `UltimatumBarDisplayName` "Progreso del desafío", `UltimatumReturnToRingBannerLabel` "Vuelve al círculo",
  `UltimatumSelectModifierDesc`, `UltimatumWindowBeginButton` "Aceptar prueba", `UltimatumWindowTakeRewardsButton` "Tomar recompensas",
  `MapOverlayMonstersRemainingN` "Quedan {0} monstruos". Idols: still in no file.

**What the plugin does with it** (unit tests and the data step only; never played):

- **A monster in an Essence's crystal is out of the fight until it shatters** (`EssencePrison`, `EssenceWatch`, hook in
  `EntityCatalog.IsHidden`). The user: "me quedaba atacando como tonto pensando que podía darles pero no podía porque tenía que
  interactuar para romper eso, después que se rompa ahí sí pueden sonar otra vez" (2026-11-14). The held monster is alive, hostile and
  targetable (the game aims A at it to free it), so every enemy sound took it for a foe. It is now held while it stands in a crystal
  (within 30 world units, the rule that already named the crystal by its monster) whose transition is below its count and that the
  game still lets be used; the transition unread, by that alone. The small crystals (`MiniMonolith`) hold nothing for the plugin: they
  have no target and no icon to check a transition against and were never measured. A monster carrying the game's hidden buff
  `monolith_monster_freedom` is never held again in the area, whatever a crystal reads. Looked at every 200 ms, whatever the league
  announcements' setting. A targeted held monster is still said as the essence ("Esencia: Cretino de sangre, A").
  **The held monster's pack (2026-11-17, entity dump in the Gruta del titán, the user standing at a crystal):** its minions stand
  20 to 35 cells around the crystal, alive, hostile, targetable and `Idle`, each with the buff `hidden_monster_disable_minions` (the held
  rare carries it too); no `MiniMonolith` entity was awake there. They rang as enemies ("siguen sonando los enemigos") and, counted as
  a fight, kept the crystal's own sound quiet. A monster with that buff within 600 world units of a whole crystal is now held with it
  (`EssencePrison.PackBuff`, `PackReachWorld`) and freed when the crystal shatters. Live: the six minions and the rare out of play,
  "Fight: any False", `league_essence` heard again.
- **Said:** "Esencia agrietada" (transition 2), "Esencia más agrietada" (3), "Esencia liberada: el monstruo ataca" (4); "El foso del
  abismo se abre: monstruos" (pit 2); a pit's end once, by its transition or its icon, whichever reads first.
- **Listed:** an Abyss fissure while fully open ("Grieta del abismo"), ringing as the Abyss so the nearest leads along the fissure; a
  shattered crystal is dropped at once, not five seconds later.
- **Expedition:** a find the charges already placed reach is named "…, cubierto"; "Explosivos colocados: N; M sin cubrir" (or "todo
  cubierto"), once any find reads as reached (which is what shows the client's state is read at all).
- **Shrines:** a shrine is named before it is used ("Santuario de aceleración" in the list of chests and in its sound's entry),
  from the Id of the Shrines row in its component (+0x28) looked up in `catalog/shrines.json` (72 rows, 10 languages, command `shrines`,
  data step of its own); an Id the catalog does not know is not believed, and the object keeps the name it had. The six lesser shrines
  are said as they are taken, by the game's name and what the buff does (`LeagueNews.LesserShrines`, `Announcements.LesserShrine`); the
  ordinary shrine of the same name ends in "_2", which the host's own suffix looks like, so it is asked first.
- **Logged for a first session:** "Shrine row: "<Id>", known / not in the catalog" (once per Id: it confirms the field); "Essence crystal: <file>: transition N of M, in play …, holds …" and "Essence holds: <monster>:
  buffs […], monster_inside_monolith N" (whether the game's own stat can replace the rule by place); a Breach's "zone radius N" in its
  "League piece seen" line (whether its ring is kept in ControlZone +0x3E); the dev command "entities" prints each Transitionable's
  state, count and raw bytes and each ControlZone's radius.

**Live, 2026-11-14 evening (kehgan in the Act 1 town, unattended):** the plugin loads with the new readers, no error line; "Shrines: 72
rows, 10 languages"; the transition reads on the six objects of the town that have one (1 or 2 of 2, never out of range); the one
ControlZone in town reads radius 0 and its file sets none; inventory and skills read as before. No shrine, crystal, fissure or league
object is in a town: those rules stand on the files, the exe and the unit tests until a session's log shows them.

**Still left:** the Breach's ring (said from nothing until a log shows the radius moving); the Delirium fog's edge (no field); the number
of charges and their reach (the HUD line, a window to find in play); the round objective of a Trial of Chaos round without pieces (the
HUD's line); the Tome and Temple Console windows (no layout file: the generic reader).

## 15. Third pass: the rulesets, the community's measurements, the HUD tracker (2026-11-14, night)

The user again: "hemos agotado todas las opciones de investigación entonces? no puedes intentar nada?". Three ways not yet tried.

**1. The league mechanics are in the client's rulesets, not in components** ([exe-layouts.md](exe-layouts.md), "Rulesets"): the Breach's ring
(centre, size 0 to 100, state; radius 300 × (size / 100) ^ 0.6 cells), the Expedition site's charges (how many, which are placed), the Trial
of Chaos' round and its ten rounds, and in the crystal's own component the essences it holds.

**2. What others measured** (web, read 2026-11-14; each is the source's claim, not ours):

- **Expedition**, PoE2, the open-source ExpeditionIcons plugin (github.com/exCore2/ExpeditionIcons, `ExpeditionIcons.cs`, last commit
  2026-10-12), measured in the game: blast radius 28 grid cells in a map and 34 in a logbook, placement range 90 and 108, each
  × (100 + the area's stat) / 100 in integers ("rounding here is extremely important to get right, this is taken from the game's code");
  `GridToWorldMultiplier = 250 / 23f`. The values inherited from PoE1 (30 and 87) were "short for both". The count of charges it reads
  from a UI element, there being no constant. `FaridunExplosiveRadius = 75`, `OilWellRadius = 140`.
- **Essence:** "Interacting with it three times shatters the prison and frees the monster" (timesaver.gg): the three transitions.
- **Abyss** (poe2db.tw/Abyss): our reading holds; the monsters the pit spawns take the rarity of the weakened ones killed and steal their
  modifiers; a closed pit may leave an Abyssal Trove.
- **Delirium** (maxroll.gg, poe2db.tw): the fog spreads from the mirror in a large circle that then moves forward and fades behind;
  "staying outside the mist for longer than 4 seconds ends the encounter"; a progress bar runs from the mirror to the map's boss; a
  unique killed pauses the timer 10 s. No tool reads the fog from memory.
- **Breach** (poe2db.tw, maxroll.gg): a bar shows the time until it closes; filled, the Breach is Stabilised; kills keep it open. No
  number for its speed or radius, and no tool reads the ring.
- **Trial of Chaos** (poe-vault.com, for 0.2; maxroll.gg): ten rooms, bosses in 4, 7 and 10; the only circle rule of a round is the Blood
  Altar's; 7 Ruin fails the run. No "Destroy the Idols" round is described anywhere: the table's row may be unused.
- **Layouts:** GameHelper2 (upstream) and `imkk000/poe2-offsets` agree on Transitionable +0x120 (read as a short), Shrine IsUsed +0x24,
  StateMachine values +0x160; upstream's commented-out Shrine row at +0x30 is the table handle of our exe study. Nobody publishes a
  Breach, Expedition, Ultimatum or Monolith layout: the rulesets are, as far as was found, new.

**3. The HUD's encounter tracker was already read, only never said.** The right-hand column the vitals readout takes its "Encuentro de
ritual. 100 Tributo" from is where the game writes `SideEncounterExpeditionTitle`, `SideEncounterExpeditionPlacedCount` ("Explosivos
colocados: {0}/{1}") and `SideEncounterDeliriumTitle` (the three `SideEncounter*` families of ClientStrings).

**What the plugin does with it** (unit tests; the chain to the rulesets seen in a running game, in town: "Rulesets: session 0x…, 1 of
this area: AncestralOmenRules"; what is inside the Breach, Expedition and Trial rulesets not yet, a town having none):

- **Breach** (`RulesetReader`, `RulesetNews`, `RulesetWatch`): "Fisura a un cuarto", "a la mitad", "a tres cuartos" as its size passes
  25, 50 and 75; "Fuera del anillo de la fisura" (urgent) and "Dentro del anillo de la fisura" as the player crosses the ring, only after
  having been inside, with a band around the line and three seconds between two such lines.
- **Trial of Chaos:** "Ronda N de 10" as the round changes.
- **Expedition:** "Explosivos colocados: N/T" with the site's own total (the tracker's line when it shows one, else the ruleset's count,
  else the charges seen), then "M sin cubrir" or "todo cubierto". A find is covered by the game's state `in_range`, else by standing within
  28 cells (34 in a logbook) of a charge placed (`ExpeditionReach`): the least it can be, the area's increase not being read.
- **Essence:** the crystal's entry names its essences ("Esencia: Cretino de sangre. Esencia de llamas, Esencia del cuerpo"), each row
  believed only when it leads to an item's file and has a name in `catalog/item-names.json`.
- **The tracker** (`EncounterNews`): a line of a new kind is said once per area ("Encuentro de expedición"); a count out of a total as it
  steps, once it has stood 0.7 s; a bare number running on (the tribute) stays in the vitals.
- **Every step is checked before it is believed:** the session by its pointer back to the area the host reads, a ruleset by standing at
  the row the game's files give its name (`catalog/game-ids.txt`, "ruleset <name> <row>", data step 5) and by its pointer back to the session, a ring's numbers by their range, the charges by placed ≤ total ≤ 60, the round by
  round < total ≤ 20. **Log lines to read in a first session:** "Rulesets: session …, N rulesets: …", "Rulesets read: breach state …,
  quarter …; charges …; trial round …", "Essence contents: …".

**Still left after three passes:** the Delirium fog's edge and its four seconds (nothing found that holds them); the Trial's round kind and
bar; the Ritual's circle; the maximum placement distance of a charge (said by the game refusing the place, `blocked`).

## 16. Fourth pass: the fog's band, the Trial's room, what no public source has (2026-11-14, late)

The user: "no hay nada más que puedas investigar para lo que no pudiste encontrar? más datos públicos en repositorios de github, guías
en internet", and then: "investiga hasta que realmente, realmente, realmente no tengas ninguna opción más". What was left after §15 and
where each ended.

**From the exe** ([exe-layouts.md](exe-layouts.md), "The Delirium fog, the Trial's room, the Ritual's sacrifice"; the fog's computation
in full in [evidence/delirium-fog-port.md](evidence/delirium-fog-port.md)): the fog is a band of depths along the ground with a front
and a rear on two clocks; the Trial's room gives its kind and the objective's text; its bar is a float of the session; the Ritual's
sacrifice is a float of the altar's Render component; a charge's placement limit is 90 cells of path (108 in a logbook).

**From public sources** (read 2026-11-14; each the source's claim):

- Nobody publishes a reader of the Delirium fog, the Trial of Chaos' state, a Breach's ring or an Expedition's charges for PoE2: checked
  in `Gordin/GameHelper2`, `imkk000/poe2-offsets`, `GTAteemo/PoE2GameHelper`, `zeaxth1bee/poe2helper`, `Drackrath/poe2_pointer_api` and
  the `exCore2` plugins (ExileCore2 itself ships its offsets only as a binary). PoE1's `exApiTools/UltimatumCheck` reads the choice
  panel's modifiers from UI classes, no round, objective or timer.
- `imkk000/poe2-offsets` `ritual.go` reads the Ritual's reward window and tribute only (window vtable, tribute pool, cost entries of 12
  bytes), and names a float on the Render component "sacrifice percent" at +0x4BC of an older build: the same field the exe study found
  at +0x46C in 0.5.5f.
- Upstream (`Gordin/GameHelper2`, `AreaInstanceOffsets`) places the area's stats, int32 pairs, at +0x158 (`MapMods`), read by nothing of
  theirs but an offset viewer. Logged once per area ("Area stats: …"). The names in the logs up to 2026-11-17 were the host's old enum,
  off by thousands of rows: by the game's Stats table (key = row + 1) the pairs are `map_area_level_override` (11337), whose value was the
  area level each time (23, 24, 25 in the Act 2 log of 2026-11-17, beside "Area level 25"), `area_culture_hash` (24795),
  `map_restrict_leagues` (15945), `map_ritual_tower_augment_quantity_+%` (20079), `map_ritual_area_groups_enabled` (27211). So the vector
  is the area's stats; the plugin reads one, `map_minimap_revealed` (1319), the map modifier "El minimapa está revelado"
  (`RulesetWatch.MinimapRevealed`, docs/research/minimap.md). Not yet read on a map that has it.
- UI elements carry a name (`GTAteemo/PoE2GameHelper`: string id pointer at +0x0F8, examples "LeftPanel", "UltimatumTitle"); the exe holds
  "UltimatumTitle", "UltimatumLabel", "UltimatumProgressBarLabel", "UltimatumTimerLabel", "UltimatumReturnToRingLabel",
  "UltimatumPopupLabel", "UltimatumVoteCountLabel", and for the Delirium bar only art names (`DeliriumProgressBarFill`, `…Player`,
  `…FillPaused`).
- Delirium (maxroll.gg, gamesfuze.com of 2026-06-08): the fog "slowly moves forward" from the mirror and "fades behind you"; more than 4
  seconds outside ends it; the gauge at the bottom shows how deep the player is. That is the band, seen from outside.
- Trial of Chaos in 0.5.5 (kami-labs.fr, 2026-09-03, a secondary source): Escort gained a short grace before the statue stops; a chest
  at each room's end; leaving and resuming allowed; rounds 4, 7 and 10 are bosses. No "Destroy the Idols" round is described anywhere.
- The Ritual's circle: a dark mist keeps the player in (a wall, not a timer); no radius published.

**What the plugin does with it** (unit tests only; no league content has been played):

- **Delirium** (`FogMath`, `FogReader`, `FogNews`, in `RulesetWatch`): the band and the player's depth are computed as the game's bar
  does. **Nothing is said until, in that encounter, the result has agreed five times with the game's own stat** well away from both edges
  (and not disagreed more than one time in five). Then: "La niebla te dejó atrás: se fue <lado>" (urgent, again every 3 s: there are four),
  "Vas por delante de la niebla: vuelve <lado>", "La niebla se disipa detrás de ti: avanza <lado>" (the rear within 30 cells of depth),
  "Estás en el borde delantero de la niebla: frena" (the front within 12). The side is where the ground's depth rises or falls most
  within 34 cells, as a side of the screen. The stat's own "En la niebla / Fuera de la niebla" stays as it was. A map with only row 42
  gets nothing of this.
- **Trial of Chaos:** the room's objective in the game's own words as it changes ("Sobrevive"), the first of a run included; "Progreso
  del desafío: 25 / 50 / 75 %"; whatever is on screen under an element named "Ultimatum…" as it appears or changes its words (a clock is
  not said; the walk of the interface is every 3 s, the elements found are looked at each 0.4 s).
- **Ritual:** "Altar de ritual listo: úsalo para revivir a los monstruos y empezar" as its `current_state` goes from 0 to 1; the
  sacrifice float is logged with the altar's states, nothing is said from it.
- **Log lines to read in a first session:** "Delirium fog: front …, rear …, player … of …; the game says in/out; agreed N, not M",
  "Delirium fog: <why no sample>", "Trial objective: Survive = "Sobrevive"", "Trial HUD: <element> = "<text>"", "Area stats: …",
  "League piece seen: …RitualRuneInteractable: …; sacrifice …".

### The independent review before the release (2026-11-14)

A second reader went through every reader and rule of the three passes against the exe notes, looking for a line said wrongly or a foe
left silent. What it found, all fixed and under test:

- **Essence:** a crystal held by its transition alone could keep a freed monster silent if the transition stuck; now either the
  transition or the target saying "over" frees it, the freed buff frees it for good, and the small crystals are left out.
- **Delirium fog:** the stat unread reads as "out", so agreeing with it outside the band proved nothing: trust now needs five
  agreements while the game says "in", nothing is judged before the mirror's clock starts, and a line is said only when the game's word
  at that moment does not contradict it. The stat's own "Fuera de la niebla" is not said as an encounter ends (the ruleset says it is
  over), nor on top of the reader's "la niebla te ha dejado atrás". A direction probe across a thin wall (a depth more than one and a
  half probes away) is ignored. The depth grid's rows are bounded and addressed in 64 bits.
- **Breach:** the nearest ring among those growing (states 1 and 2) only, and each ring keeps its own quarters and inside/outside.
- **Trial of Chaos:** the screen's elements are told apart by address, not name (a popup has one label of a name per choice, which
  made them say each other over and over); the bar's quarters are said once a round even when it wavers; the interface is walked every
  3 s until an element is found, every 8 s after.
- **Essences of a crystal:** rows read alone before pairs (pairs first could give every other row and look right).
- **Not taken:** the review asked that a living, hostile monster of a league family its rule does not list ring as an enemy. The one
  such family is the Azmeri spirits (`TormentedSpiritofthe…`, the `…Viper` rows included): wisps nothing can hit. Ringing one as an
  enemy would be the Essence fault again, so an unlisted wisp stays silent.

**Where it ends.** Nothing more is on the client for: the fog in a map that has only the endgame rules (the whole map is fog there, and
the stat still says in or out); the four seconds outside the fog (the server's); the Trial's ring centre and radius and its timer's
source (server events); the Ritual's circle (a wall of the server's). Each of those is now either said from the game's own stat or text,
or logged for the first session to show.

## 17. First live Expedition (2026-11-26, the owner in Las piedras de Serle, map level 54)

What the owner's log showed (`accessibility.log`, 11:12-11:23) and what was changed for it:

- **The HUD tracker's legend is pictures.** "Encuentro de expedición", "Explosivos colocados: 0/5" and "Colocar explosivos" with
  the buttons drawn as two images and a bare "+" text between them; the screen reader paired them ("Colocar explosivos [LT más cruceta
  arriba]") but the tracker reader took only texts and said "+". `EncounterReader` now walks the tracker's whole visible tree and
  `EncounterLines.Build` pairs each button picture with the label fewest levels away (as the screen reader does, at most 3), a bare "+"
  between two pictures making a chord: "Colocar explosivos, LT más cruceta arriba". **Entering placement is LT + D-pad up** on the pad.
- **The markers carry no minimap icon** (`ExpeditionMarker: …` logged with no icon), so none was listed or counted. Their kind is in
  the model: `ExpeditionMarkersCommon` (dumped 2026-11-26 with `tools/research/gamedata/dumper`, 14 rows of an id and a model, no icon
  column) gives RegularMonster `monstermarker_set.ao`, EliteMonster `elitemarker_set.ao`, Armour/Currency/Gem/League/Map/Trinket/
  Unique/WeaponChest `ChestMarkers/Chest*.ao`, GenericChest1-3 `chestmarker_signpost_set.ao`, `chestmarker2_set.ao`,
  `chestmarker3_set.ao`, TreasureDestinationChest `ChestMarkers/ChestMetamorph.ao` (all under
  `Metadata/Terrain/Doodads/Leagues/Expedition/`). A set loads as one of its variants (`chestmarker3_02.ao`), so the match is by part;
  the ExpeditionIcons plugin classifies the same way (its `ExpeditionIcons.cs` ~1002: "elitemarker", "monstermarker", else chest; it calls
  chestmarker3 a runes chest, not taken). `LeaguePieces.MarkerIcon` turns the model (the host's `Animated.ModelPath` and animated path)
  into the icon the kind stands for; `ChestOf` names a chest by what it holds ("Cofre de únicos de expedición"). No row exists for the
  league-specific monster or the boss marker. **First log line to read:** "League piece seen: …ExpeditionMarker: model …".
- **Where to take the charge** (`PlacementGuide`): while the placement indicator is in the entity list and has stood still 600 ms at a
  new spot (4 cells from the last said, or the nearest changed), "Siguiente: <find>, N pasos, <direction>" for the nearest find no
  placed charge reaches and this one would not. Whether the indicator reaches the host is still unconfirmed: the owner had not entered
  placement in the log.

### 17.1 The owner's first placement (2026-11-26, 11:42-11:48) and what was changed for it

- **The client states reach the host**: `in_placing_range` 1 on the markers the charge at the stick would blow, `in_range` 1 once a placed
  charge covers them; "Cubre 2 cofres, 1 élite…" was said as the charge moved. **The placement indicator is not in the entity list**, so
  the charge's own place, a refused spot and the guide from the charge stayed silent.
- **Placement mode** is told by the game's legend "Colocar explosivo [A] | Salir del modo de colocación [B] | Ajustar colocación [stick
  derecho]" (the right stick moves the charge). `label:placing` (ClientStrings `ConsoleActionPlaceExplosive`, "Place Explosive", all ten
  languages) joins `catalog/trials.json`; "Colocando explosivos" / "Fuera del modo de colocación" are said as it shows and goes.
  (`GamepadActionStopPlaceExplosive` "Exit Placement Mode" is in ClientStrings2, which the step does not read.)
- **The guide is from the player** while placing and the charge covers nothing: "Más cerca de ti sin cubrir: <find>, N pasos, <dir>", a
  remnant, chests, elites and explosive objects before plain monsters.
- **What is left is said by kind** after each charge ("Sin cubrir: 1 remanente, 2 cofres, 30 monstruos"; "65 sin cubrir" told nothing).
- **The Verisium Remnant**: the one a charge covered went 2 → 3 at the blast → 5 waves → 6 reward → 7, so **3 is not spoiled** (no longer
  said); the one no charge reached went 2 → 8. A charge must reach a remnant for its recipe to run, and its modifiers apply to what that
  charge and every later one digs up, never earlier ones (poe2db.tw/Expedition; epoe.io 0.5.5e guide; forum thread 3150033). With every
  charge placed and a remnant uncovered: "El remanente de verisium no está cubierto: su receta se perderá".
- **After the blast** the markers stay in the ground with the states they had, and were still said as "Monstruos de expedición": once the
  area's detonator reads `activated` 1 they are no longer listed (`ExpeditionReach.Detonated`).
- **Objects that blow with the chain** (every `.ot` of 0.5.5f read for `inherent_explosion_radius`): `…/Leagues/Expedition/Objects/
  ExplodingFill_BoomBarrel` 60, `…/Logbook_Basin/Objects/FaridunExplosive` 80, `…/Logbook_Basin/Objects/OilWell` 110 ("Oil Derrick" /
  "Torre petrolífera": "Explota cuando se detona / Los explosivos subsiguientes tienen un radio de detonación mayor"). All three are
  ExpeditionHighlightable (the same placing states) and set `expedition_detonated` as they go: listed as "Objeto explosivo" until then and
  counted in "Cubre …". No script reads the radius beyond drawing the ring; the Oil Derrick's bonus is the game's text only.
- **Order of blasts** (poe2db, 0.5): charges go off in the order placed, each waiting until most monsters the one before dug up are dead.

### 17.2 The owner's second round of findings (2026-12-02) and what was changed for it

The owner: "Los monstruos salen en el escáner, haz que salgan solo las cosas de verisium y el detonador… siento que aún falta un poco de
info, saber cuando las bombas están conectadas entre ellas, si el stick derecho realmente hace algo… siento que tengo más resultados al
moverme con el personaje que solo al usar el stick derecho".

- **The scanner lists no buried find**: markers (chests, monsters, elites), relics and explosive objects are left out
  (`LeaguePieces.InScanner`); the Verisium Remnant, the detonator and the other league objects stay. Placement still says what a charge
  covers and what is left, from `LeagueWatch`, which never read the scanner.
- **Why the right stick seemed to do nothing**: the charge it moves (`ExpeditionPlacementIndicator`) is a client-only object, and the
  host's per-frame walk drops every id from `0x40000000` (`EntityFilter.IgnoreVisualsAndDecorations`), so the guide fell back to the
  player and only walking changed it. "Cubre …" did follow the stick (the markers' own `in_placing_range`). Now, while the legend shows,
  `LeagueWatch.VisualIndicator` walks the client's visuals (`AreaInstance.ScanVisuals`, as `BossEffectWatch` does) for the indicator's
  path, holds it and reads it again each poll: its place feeds the guide ("Desde la carga, sin cubrir: cofre, 5 pasos, arriba") and its
  `blocked` state the refusal. **Unconfirmed until a session log shows** "Placement indicator among the client's visuals: #…" (or "not
  among the client's visuals after 20 polls", which would mean it lives elsewhere).
- **A charge joined to the chain**: the legend's help lines join `trials.json` (ClientStrings, both measured in the 0.5.5 tables:
  `GamepadExpeditionHelpOutOfRange` "Fuera del alcance", `GamepadExpeditionHelpPlacedAllExplosives` "Volver al detonador"; data step
  `trial data` 5). "Fuera del alcance" is said in the game's words as it shows, "Al alcance" as it goes (set there, the charge joins the
  chain); a place the indicator refuses otherwise "No se puede colocar aquí" / "Se puede colocar aquí"; "Volver al detonador" once.
  Whether the help lines sit in the HUD layer, where "Colocar explosivo" was found, is unconfirmed: the mode also counts as on while
  "Fuera del alcance" shows, in case it replaces the legend's first line.
