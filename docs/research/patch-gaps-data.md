# Where the data of the patch-note gaps lives (offline, 2026-11-30, build 0.5.5h install of 17 Nov)

Follows [patch-notes-gap-analysis.md](patch-notes-gap-analysis.md) rows 4, 5, 7, 8, 10, 11, 13. Nothing was read in a running
game. MEASURED = read from this install's files/exe or a prior live log; LIKELY = consistent with them; UNSURE = open. The
install's ClientStrings (9,661 rows) holds no string for a free reroll, the last waypoint, Atlas markers or an Arbiter counter.

## 1. Breach bar (time left, time added)
- No HUD text or layout: no `.ui` file and no ClientStrings key names a Breach bar; the only Breach strings are the
  notifications (`BrequelBreachEnragedNotification` ...). MEASURED.
- Ruleset row 92, encounter record (stride 0x48, vector at +0x190, `GameLayout.cs:559-578`, `RulesetReader.cs:65`):
  +0x8 duration, +0xC elapsed (advances dt x (1 + int at +0x18 / 100); reset on each packet), +0x10 float countdown
  (-dt per frame, proof C, exe-layouts.md:496), +0x0/+0x4 size from/to, +0x38 state. The plugin reads +0x0..+0xC, +0x24, +0x38
  only; the ring size (= the bar's percent, 100 = Stabilised) is already `BreachRings.ValueOf`.
- Time left: LIKELY `duration - elapsed` scaled by `1 / (1 + int(+0x18) / 100)`, or the +0x10 countdown (C). Time added per kill =
  the jump of these two between packets (each packet resets elapsed, 0x172A4E7). UNSURE which one the sighted bar shows.
- One live look: log +0x0..+0x20 of the record each second plus a packet marker across 3 kills, and compare with the bar.

## 2. Delirium bar (depth, time left, shards, fog direction)
- Depth, front, rear, most, paused are exactly what the bar draws (0x3B74E0, art `DeliriumProgressBar*`, `PShad_DeliriumProgressBar`);
  already read by `FogReader.Read` (FogSample: Front, Rear, Most, Depth, Deeper, Shallower, Paused). MEASURED (exe-layouts.md:556,
  evidence/delirium-fog-port.md section 3).
- The bar shows no time: it has no text; "time left" is the rear's arrival at the player's depth. Derivable (LIKELY, no new
  field): solve `FogMath.Rear(row, clocks)` (FogMath.cs:63) for the time it reaches the player's depth; clocks R+0x78/+0x7C, end R+0x84
  (+inf while running). Endgame row 42 has no clocks (bar = `map_endgame_fog_depth` x 40 / 4000), so no time there.
- Shards: entities `Metadata/MiscellaneousObjects/Delirium/DeliriumShard*` (`...Boss`, `...Boss2`, `...EliteUpgrade`, `...PauseFog`,
  `...SeethingChyme`), states `visible`/`detonate` (league-mechanics.md:509, already listed). Their depth = `FogReader.DepthAt` on the shard's
  cell (private today); distance = grid distance to the player. LIKELY. The bar draws no marker for them in code I could see: UNSURE
  whether "set depths" are on the bar itself.
- Live: row 40 vs row 42 in a map (log both pointers, fog-port UNSURE at line 319) and the bar's visible text, if any.

## 3. Enemy buffs on a monster bar
- BuffDefinitions (3,218 rows, 0x15F): the shown-on-enemy flag is not named by dat-schema (schema labels +0x10 `Invisible`,
  +0x2F `ShowCount`, +0x8F `UIStackMode`, +0x94 `IsSkillBuff`; +0xFF and +0xFE are unnamed). Counting all rows
  (scratch `bkall.txt`): **+0xFF = 1 on exactly 51 rows**, which are the ailments (ignited, chilled, frozen, shocked, poison, bleeding),
  exposures, Decay, `snipers_mark`, `freezing_mark`, `voltaic_mark`, `hunters_mark`, `witch_hunter_mark`, `cross_slash_mark`,
  links, withered, maim, hinder, pinned, broken_armour_debuff, sundered_armour... **+0xFE = 1 on 99 rows**: curses
  (`curse_*`), chill/shock auras, scorched, sapped, parried, grasping vines. +0x10 `Invisible` = 1 on 1,619 rows (all trackers such as
  `mark_tracker`, `mark_immunity`, `hidden_monster`). LIKELY that +0xFF (marks/Decay/ailments) is the monster-bar set and +0xFE the
  curse/aura row; UNSURE until a monster with each is hovered.
- `catalog/buff-names.json` has no flag: it keeps type 2 or 5 rows with a shown name (`BuffNameExtractor.cs`, columns `BuffColumns.cs`);
  569 English ids, only 31 of the 51 +0xFF rows.
- Player buffs: `host/GameReader/RemoteObjects/Components/Buffs.cs:34` (`UpdateData`): Buffs component +0x160 vector (A,
  exe-layouts.md:84) of pointers; entry +0x8 definition (name = first field, type byte +0x67 via `BuffDefinitionsOffset`), +0x1C time
  left, +0x28 source entity, +0x40 charges (`host/GameOffsets/Objects/Components/Buffs.cs`). The same component is read on monsters
  (`EnemyStateWatch.cs:86` -> `EnemyStates.FromBuffId`). The aimed monster needs only `entity.TryGetComponent<Buffs>` plus a
  new read of definition +0xFF/+0x10 (same pointer as +0x67; Rule 7: document, validate on the 51-row set).

## 4. Rares on the minimap in maps
- `MinimapIcons` has `RareMonsterAlive`, `RareMonsterDead`, `UniqueMonsterAlive/Dead` rows, but no `.ot` of Monsters, MiscellaneousObjects or
  Terrain (6,380 dumped) names them, and the exe holds no such string: they are not attached by the monster files. MEASURED.
  So a far rare probably is NOT an entity with a MinimapIcon component; the client draws it from rarity (UNSURE).
- Filter: `EntityCatalog.Listing.cs:169` iterates only `area.AwakeEntities`; `Sighted` (:512-517) returns `InView(place)` for an
  Enemy unless `drawn` (:559-574), which needs a `MinimapIcon` component with a non-empty `IconName`; `MinimapPointer.Drawn`
  (MinimapPointer.cs:11) is then true at any distance for a non-character. So a far rare is dropped when off screen, kept only if it
  carries that icon. minimap.md:36 measured campaign monsters at ~200 cells with no icon.
- Live: far rare in a map, `entities all` for its component list (MinimapIcon? icon name) and whether it is awake past ~200 cells.

## 5. Runic Ward
- A real resource: Life component's 4th vital, `LifeOffset.Ward` +0x2E8 (host/GameOffsets/Objects/Components/Life.cs:14; exe builds
  vital objects at 0x1A8, 0x200, 0x240, 0x2E0, 0x330, order-only naming, exe-layouts.md:80,106). Current +0x30, Total +0x2C inside
  the vital. `GameReader` `Life` (Life.cs:30-40) exposes Health, EnergyShield, Mana only: adding Ward is one property. Stats:
  `maximum_ward` (key 25169), `base_maximum_ward`, `on_ward`, `no_current_ward` 26448, `on_low_ward`, `missing_ward`; ClientStrings
  `ItemDisplayArmourWard`, `SkillPopupCostValueWard` "{0} Runic Ward", `SkillPopupNotEnoughWard`. Vitals needs only Current/Total.
- The "appears at 1 life" is behaviour (life 1 + ward), nothing separate. LIKELY. Live: a Runes of Aldur character, read +0x2E8
  Total/Current before and after taking damage.

- **Live, 2026-11-30 (kehgan):** the character panel shows "Barrera rúnica máxima 55"; the vital at Life +0x2E8 points back to its
  Life component and read 100 %; the vitals readout now says it (`Poe2AccessibilityCore.RunicWard`, read by the plugin so a released exe carries it). The game's own name per language comes from
  `local_ward`'s keyword link (es "barrera rúnica", fr "Sauvegarde runique", de "Runenschutz"...). MEASURED.

## 6. Ritual free reroll
- The window is read by the generic text pipeline (`UiSemantics.RitualFavours.cs` only recognises the window by its buttons
  `tribute_button` / `layby_pay_button`, GameLayout.cs:952-954). ClientStrings: `RitualRewardWindowRerollPopup` ("...once per area. Cost: {0}
  Tribute"), `RitualRewardWindowMultiRerollPopup` ("Cost: {0} Tribute"), `RitualRewardWindowRemainingEncounters` "{0} Rituals
  Remaining", `RitualRewardWindowRerollConfirmationText`. No "free" or remaining-count string: the count and the free state are NOT plain
  text in this build; the pulse is a drawn effect. UNSURE whether the popup says "Cost: 0". Live: hover the reroll button
  (tooltip text, `+0x120`) in a free-reroll state and in a paid one, then dump the button's flags/children.

## 7. World map "last waypoint used"
- Pin element fields known (endgame-ui.md section 6/7): +0x358 current-area pin, +0x378 hovered, +0x318 known, +0x319 entered, +0x31E
  waypoint active, +0x2D0/+0x2E0 MapPins/WorldAreas keys. No ClientStrings legend key for it (legend = `WorldScreenLegend*`, 14
  `WorldMapLegends` rows, none about waypoints used). Not in `external/poe2-ui` (only 144 old `.ui`; no world-map layout).
- Best lead: another byte beside +0x31E..0x31F, or a pin art swap. UNSURE. Live: dump the pin element flags and texture key of a
  waypoint just used versus another before/after using one.

## 8. Atlas marks
- Player markers = the game's **Bookmarks** (atlas-navigator.md:138-141): hold Y on an area, up to 16; the side panel text
  "Bookmarks. Press-Hold Y on an Area to create a new bookmark." and the hint bar are plain text, already spoken (atlas-live log
  11:59). The entries after one is created are not captured (panel read 0/16): MEASURED gap.
- Halls/Hive/Grand Expedition: endgame.json maps `MapMothersoul_Female/Male(_Quest)` (PrecursorMap pin) and `MapHive` (DefaultMap pin);
  there is no ocean-map node in `endgame.json` (pins: PrecursorMap 412, Breach 32, Delirium 31, Ritual 36, none for Expedition ocean).
  Plain text exists: `AtlasQuestMothersoulCompleted` "{1}/{0} Patriarch and Matriarch Halls Completed" (+ `...Short`).
- Red failed pin: node state byte +0x32F (bit0 accessible, bit1 completed; bits 4 and 16 seen, "attempted/sealed" candidates,
  atlas-navigator.md:262-270): LIKELY the carrier, UNSURE which bit. The pin art itself is not readable (nodes keep no texture key).
- Arbiter of Divinity: `EndGameArbiterOfDivinityMapUnlockerTitle` "Ancient Mechanism" is the only string; the kill counter has none.
  UNSURE; probably a popup text on the node (read with the other popup lines) or a quest counter. Live: hover the node, dump popup.
- **Live, 2026-11-30 (kehgan, Atlas from the hideout's Map Device):** hold Y opens `endgame_map_pin_editor`: title "Marcador", the
  field "Nombre:", the symbol picker (its text "vacío" is a placeholder) and "guardar" (reached only once a name is typed; Enter in the
  field saves); a saved one offers "actualizar" and "eliminar". The picker's 12 buttons have no text: each keeps its symbol's texture at
  +0x530 (+0x510 its popup art, +0x520 the selection frame): `MapPinsWindow/MapPin{Generic1,Generic2,Generic3,Boss,Breach,Citadel,
  Delirium,Corrupted,Expedition,Ritual,Unique,Tower}.dds` (Generic1-3 drawn as triangle, diamond, star). A row of the Bookmarks panel
  (Y) is a `warp_button` with the name and a picture `MapPinPopUp<symbol>.dds` three levels down. The plugin had said "Misiones" as the
  editor's title, "Nombre: botón" for every symbol and the bare name for a row; now "Marcador", "Torre, botón, 11 de 12", "Símbolo,
  lista desplegable" and "Torre: prueba" (`UiSemantics.MapPinEditor`). The test bookmark was deleted.
- kehgan's Atlas shows two landmarks only (Torre precursora, Las ruinas de Marca del rey): the Arbiter's fortress, the Halls and the
  ocean maps are under the fog, so the failed pins, the kill counter and the Grand Expedition icon cannot be looked at yet.
- World map "last waypoint used": a full `dump` stops at 20000 nodes before `map_control`; not settled.

