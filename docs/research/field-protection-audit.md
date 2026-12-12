# Field protection audit

Which fields the mod reads have fewer than two independent ways to be found again after a game patch. Read-only audit of the
code at commit `e9fdbd2`, 2026-11-08 (build 0.5.5f offsets); the game's exe was not analysed. Sources: `docs/compatibility.md`,
`Poe2Accessibility/catalog/code-fields.txt` (`Lnn` below is its line `nn`), `host/GameOffsets/Objects/**`, `host/GameReader/**`,
`Poe2Accessibility/**`.

Updated the same day after closing the gaps of section 2 (commits `28bf763`..`61972ec`): the rows changed are those the new
searches cover, and the semantic rules of `catalog/semantic-fields.txt` (added after the audit) are counted as **SEM**.
Updated again that day for the second pass (commits `bc488f1`..`ad7e92d`: entry layouts, dat keys, the game states' names, value
checks) and the code rules of `f8010c7`, `4ed525e`, `b507d8b` ([exe-layouts.md](exe-layouts.md), "The entry fields", "The window cull").
Updated a third time that day for the gap pass (branch `worktree-agent-a0b9d794fbe24ca5f`: the rules of [exe-layouts.md](exe-layouts.md),
"The gap fields", the dat Id columns and the hovered pin's judgment); C39b, the dodge's animated object, was added to the table.

Updated 2026-11-10 (robustness pass, branch `worktree-agent-ae1e78bf8a7f6c159`): the whole-object searches
([compatibility.md](../compatibility.md#the-whole-object-when-nothing-is-near)) widen the reach of the LIVE searches of P1, P5,
P7, L1, L2, L4, K1-K6, K8, K11-K13, K16, K19, D4 and C15 without adding a way (N unchanged; unit tests only).

## How to read the tables

- **n** is how many fields share the row (same struct, same protection).
- **N** is the number of independent ways that can *move the field* to its new place. It counts: **SIG** (byte signature in
  `code-fields.txt`; two sequences must agree, `CodeFieldSearch.cs:40`), **LIVE** (a shape or value judged on live memory, named),
  **NAME** (anchored on a name the game holds), **DAT** (dat-columns extractor), **FOLLOW** (shifts with another field's anchor, so
  not independent of it; marked `(f)` and counted as 1).
- **SEM** is a rule of the semantic code reader (`host/GameReader/Utils/CodeReader`), which reads the field from what the
  code does next to a name the game carries; it reads the exe like SIG but survives a recompiled function, so a field with
  both counts them as two.
- **FILE** (2026-11-10): the same fact read from a catalog of the game's files by an Id (`PassiveTreeCatalog`,
  `GemCatalog`; [file catalogs](file-catalogs.md)). It moves nothing: the reading no longer needs the field, which stays
  as the fallback and is checked against the files. Counted as one way, since a moved field then costs nothing heard.
- Not counted, listed so the picture is complete: **CHECK** (the reading is validated, so a break is noticed, but nothing repairs
  it), **REPORT** (signature that only says the field moved, `code-fields.txt` target `report`). A break of a CHECK-only field makes
  the reading fall back or go silent without a repair.
- **If lost**: *world silent* (enemies, items, exits, radar stop), *menus silent*, *one feature* (named), *cosmetic*.
- Fields that have no run-time protection are marked `none`. Where the doc and the code disagree, see section 3.

## 1. Audit table

### 1.1 Game states and static pointers

| ID | Field | n | Struct | Used by | Protections | N | If lost | Notes |
|---|---|---|---|---|---|---|---|---|
| G1 | static "Game States" pointer | 1 | `StaticOffsetsPatterns` | everything | pattern, proven by what it points at; LIVE `GameStatesSearch` whenever the proof fails: pattern absent, ambiguous or matching elsewhere (`GameProcess.ProveGameStates`, since 2026-11-10) | 2 | world and menus silent | said after two minutes with no state (`GameStateService`) |
| G2 | `CurrentStatePtr` +0x10 (the last stack entry's object) | 1 | `GameStateOffset` | current state (login, select, loading, in game) | LIVE `GameStateLayout.Locate` on every attach: a stack of 16-byte entries whose top is one of the listed states | 1 | menus and world mode silent | `GameStates.JudgeLayout` |
| G3 | `States` +0x50 | 1 | `GameStateOffset` | state addresses | LIVE `GameStateLayout.Locate`: 13 slots of distinct heap-aligned objects; of a list and one a slot off, the one with more states | 1 | world silent | |
| G3b | slot indexes (0 = AreaLoading, 4 = InGame) | 1 | `GameStates` | `InGameStateObject`, `AreaLoading` | LIVE `GameStateRoles`: in play the state that leads to an area with a local player, loading the one current before two new areas | 1 | world silent | loading needs two area changes |
| G3c | the game menu's slot (3 = EscapeState) | 1 | `GameStates` | "Menú del juego", screen messages off in the menu | LIVE `GameStateRoles.Escape`: the state opened in play and closed back to it over the same area, twice | 1 | cosmetic: the menu said as another state | |
| G3d | the states after the in-game one (PreGame, Login, Waiting, CreateCharacter, SelectCharacter, DeleteCharacter, Loading, the unnamed 0.5.x one) | 8 | `GameStates` | the state said on a change, login and creation hints, appearing texts | FOLLOW the last role's shift (`GameStateRoles.Names`: a state inserted moves every one after it) | 1 (f) | cosmetic: a state said by another's name | a state inserted after the in-game one is not seen |
| G3e | ChangePassword, Credits (slots 1, 2; null in 0.5.5f) | 2 | `GameStates` | the state said on a change | by slot; between two roles that disagree a state keeps its slot | 0 | cosmetic | both slots are null in 0.5.5f, so neither can be current and its name cannot be said wrong; they have no role to be seen in |
| G4 | `GameCullSize` static (black-bar width) | 1 | pattern only | UI rect x (`PluginUiElementReflection.cs`) | pattern; fallback pattern `GameCullSize (alt)` (`StaticOffsetsPatterns`, `Core.UpdateCullData`); CHECK plausible (0 to half the window, else 0 and said, `GameWindowCull.Judge`) | 2 | cosmetic: UI rects shifted on non-16:9 windows | the window's shape does not give it: 2560 x 1440 reads 0, not the 16:10 bar (128) |

Not audited (not read by the mod): the other four patterns, removed on 2026-11-10 (`File Root`, `AreaChangeCounter`, the two terrain rotation ones;
`Core.cs:170-250`, the preload scan is left off in `UpdateFilesData`, `Core.cs:183-196`), `AreaLoadingStateOffset` (`IsLoading`, `TotalLoadingScreenTimeMs`,
`CurrentAreaDetailsPtr`: only `LoadedFiles.cs:107` reads them), `WorldAreaDatOffsets.Act/HasWaypoint`, `Transitionable.CurrentState`,
`StatusEffect.TimeLeft/TotalTime`, `Stack.StackSizeDataPtr/MaxStack`, `TerrainStruct.TileHeightMultiplier`, `AreaInstance.Environments`
(L14, L19, L20, L25, L26, L54 are signatures for fields the plugin never reads).

### 1.2 InGameState and area

| ID | Field | n | Struct | Used by | Protections | N | If lost | Notes |
|---|---|---|---|---|---|---|---|---|
| A1 | `AreaInstanceData` +0x290 | 1 | `InGameStateOffset` | the whole world | LIVE `OffsetHealer.LocateArea` (a block that holds a world); SEM `this "league" 0 with "class"` | 2 | world silent | runs only after 8 s with no entities, every 3 s (`WorldLayoutWatch.cs:95-97`) |
| A2 | `WorldData` +0x368 | 1 | `InGameStateOffset` | camera, area details | LIVE `JudgeCamera` then `LocatePointer` (`OffsetHealer.cs:322`) | 1 | one feature: screen projection (radar falls back to a fixed view, `ScreenProjection.cs:52-60`) | |
| A3 | camera matrix (+0x98 then +0x108) | 1 | `WorldDataOffset` | direction cues | LIVE `IsCameraMatrix` (matrix kept twice) | 1 | one feature: as A2 | |
| A5 | `UiRootStructPtr` +0x2F0, `GamepadUiRootStructPtr` +0x318 | 2 | `InGameStateOffset` | in-game layer container (`UiManagerLocator.cs`) | LIVE `LayoutProbe.ProbeLayerRoots`: an element whose children carry two known layer names; both take the shift of the nearest slot that holds one | 1 | one feature: every in-game panel | 2026-11-10: a slot found elsewhere must also climb to the root its UI manager holds (`LayerSlots.LeadsBack`); said lost on the third failed look, ten seconds apart |
| A6 | `MouseOverHostPtr` +0x300, `MouseOverSubPtr` +0x3F0, `EntityPtr` +0xA8 | 3 | `InGameStateOffset`, `MouseOver*Struct` | mouse-hover target (`TargetNarrator.cs:105`) | none | 0 | one feature: hover narration (controller target display is independent) | `InGameState.cs:94-105`; no dump or GEAL function reads the in-game state's hover chain, and a live judgment needs the mouse over an entity, which a pad player does not do. Measured 2026-12-08 with the pad only: +0x300 is 0 in the hideout and in town (11 samples), and +0x2F0 (the mouse UI root) is 0 too while +0x310 and +0x318 are set: the mouse half is not built in pad mode, so no report can be judged from a pad session |
| A7 | `InGameState.UiManagerOffset` 0x310 | 1 | plugin | UI manager | direct slot (validated by `IsManager`); scan of the state object for element pointers whose manager two elements agree on (`UiManagerLocator.FromStateElements`) | 2 | menus silent | |
| A8 | `CurrentAreaLevel` +0xC4 | 1 | `AreaInstanceOffsets` | area level speech | LIVE `AreaLayoutSearch.IsHeader`; SEM `world IsLevel`, `world IfLevel` | 2 | cosmetic | `Poe2AccessibilityCore.Gameplay.cs:224` |
| A9 | `CurrentAreaHash` +0x11C | 1 | `AreaInstanceOffsets` | area identity (explored map, death place, map hints) | FOLLOW level at the measured 0x58 distance; CHECK value >= 0x10000; SEM `label "Tile hash: "` | 2 | one feature: area memory and guide | if the distance changes it is not found (`AreaLayoutSearch.cs:117-120`) |
| A10 | `LocalPlayerPtr` (+0x5B8+0x20) | 1 | `LocalPlayerStruct` | player entity | LIVE `IsLocalPlayer` (path under `Metadata/Characters/`); SEM `slot GetLocalPlayer "Tile hash: " inline` | 2 | world silent | |
| A11 | `ServerDataPtr` (+0x5B8) | 1 | `LocalPlayerStruct` | flasks, inventory news | LIVE `IsServerData` (falls back to the player gap if nothing fits) | 1 | one feature: flask and inventory news | `AreaLayoutSearch.cs:231-236` |
| A12 | `PlayerServerDataPtr` +0x48, `PlayerInventories` +0x320 | 2 | `ServerDataOffsets`, `ServerDataStructure` | `LocalInventories`, `ServerData.PlayerInventories` | LIVE `InventoryLayoutSearch` (a short player list, the first with a list of inventory entries whose inventories hold items under `Metadata/Items/`) | 1 | one feature: pick-up, hand, flask news, salvage | a move makes the server data read its inventories again |
| A12b | `InventoryArrayStruct` layout (id, pointer, 0x18 bytes) | 1 | `InventoryArrayStruct` | the same | LIVE `InventoryLayoutSearch`: the entry's size (the smallest that fits), its id (distinct, the main inventory's among them) and its inventory (not the base pointer 0x10 before it) nearest where measured; vectors read one game entry at a time through the remap (`StructRemap` stride) | 1 | one feature: as A12 | simulated: entry +8, id and pointer swapped, +0x18 |
| A13 | `TotalBoxes` +0x150, `ItemList` +0x170 | 2 | `InventoryStruct` | `FlaskWatch`, `InventoryWatch` | LIVE `InventoryLayoutSearch` (three in four inventories X by Y cells with one pointer per cell, their items under `Metadata/Items/`) | 1 | one feature: flask belt, pick-up and salvage news | |
| A13b | `InventoryItemStruct.Item` | 1 | `InventoryItemStruct` | the same | LIVE `InventoryLayoutSearch`: the cell's pointer nearest where measured that leads to items (the slots are not read by the mod) | 1 | one feature: as A13 | simulated +8, +0x18 |
| A14 | `Entities` (awake and sleeping maps) +0x718 | 1 | `AreaInstanceOffsets` | all entities | LIVE `IsEntityLists`; SEM `slot GetGameObjectById "Tile hash: " then` | 2 | world silent | the MSVC node shape (nil flag 0x19, key 0x20, value 0x28) is a constant of that check |
| A15 | `TerrainMetadata` +0x8F8 | 1 | `AreaInstanceOffsets` | walls, routes, exits | LIVE `IsTerrain`; SEM `slot IsWalkable "Tile hash: "` | 2 | world silent | |
| A16 | local player list `PlayerInfo`+0x08 | 1 | plugin | co-op partner (`LocalPlayers.cs`) | FOLLOW the area search's local player (`area.Layout.Fields`); CHECK `LocalPlayerList`, `layout` self-test | 1 (f) | cosmetic: no player 2 | |

### 1.3 Terrain

| ID | Field | n | Struct | Used by | Protections | N | If lost | Notes |
|---|---|---|---|---|---|---|---|---|
| T1 | `TotalTiles` +0x18 | 1 | `TerrainStruct` | `IsTerrain`, grid | SIG L49; SEM `leaf IsWalkable`; `IsTerrain` relation (tile bytes = X*Y*0x38) is detect-only | 2 | world silent | `AreaLayoutSearch.cs:302-320` follows the remap |
| T2 | `TileDetailsPtr` +0x28 | 1 | `TerrainStruct` | `IsTerrain`, place names | SIG L50; SEM `leaf IsInSector 2`, `leaf IfInSector 2` (the leaf indexes `[terrain+0x28]` by tile, 0x38 a tile); `IsTerrain` | 2 | world silent | SIMULATED live 2026-11-08 (+8): moved line seen, but the area read before the check kept the wrong tile array (no tile, no tile landmark) until the fix `cd9a64d` (the terrain is read again when its remap changes); then 5227 tile lines and the place names |
| T3 | `GridWalkableData` +0xD0 | 1 | `TerrainStruct` | walls, routes, sight | SIG L51; SEM `leaf IsWalkable`; `IsTerrain`; `WalkableCheck` (detect only) | 2 | world silent | |
| T4 | `BytesPerRow` +0x130 | 1 | `TerrainStruct` | every grid index | SIG L53; SEM `leaf IsWalkable`; `IsTerrain`; `WalkableCheck` | 2 | world silent | |
| T5 | `GridLandscapeData` +0xE8 | 1 | `TerrainStruct` | enemy line of sight (`EnemyCues.cs:309`) | SIG L52 | 1 | one feature: sight layer | not part of `IsTerrain` |
| T6 | `TileStructure` size 0x38 and `TileToGridConversion` 0x17 | 2 | `TileStructure` | `IsTerrain`, every grid reader | LIVE: `IsTerrain` reads both from the terrain (bytes over tiles; walkable rows over tile rows, two cells to a byte); the cells per tile go to `TileToGridConversion` | 1 | world silent | the host's own tile array still reads 0x38 records (place names have `TileGridSearch`) |
| T7 | `Stride` 0x38, `FileOffset` 8, `PathOffset` 8, `IdsOffset` 0x34 | 4 | plugin `TileGrid` | place names, props | LIVE `TileGridSearch` | 1 | cosmetic | |

### 1.4 Entity

| ID | Field | n | Struct | Used by | Protections | N | If lost | Notes |
|---|---|---|---|---|---|---|---|---|
| E1 | `Id` +0x88 | 1 | `EntityOffsets` | every entity | LIVE `AreaLayoutSearch.FindEntityId`; SEM `object GetObjectId 0` | 2 | world silent | |
| E2 | `IsValid` +0x8C | 1 | `EntityOffsets` | every entity | FOLLOW `Id` (`OffsetHealer.cs:151-158`) | 1 (f) | world silent | doc lists it as found by the key (3.1 item 4) |
| E3 | `ComponentListPtr` +0x10 | 1 | `EntityOffsets` | component access | LIVE `EntityLayoutSearch` (the first and last component point back at the entity); SEM `getter Life/Render components` | 2 | world silent | the verifier no longer judges `EntityOffsets` |
| E4 | `EntityDetailsPtr` +0x8 | 1 | `ItemStruct` (moves with `EntityOffsets`) | classification of everything, `IsLocalPlayer` | LIVE `EntityLayoutSearch` (the details lead to a path under `Metadata/`; searched when an area shows no world); SEM `getter Life details` | 2 | world silent | |
| E4b | `EntityDetails.name` +0x8 (the path) | 1 | `EntityDetails` | the same | LIVE `EntityLayoutSearch`; SEM `deref TypeContains arg 3 2` | 2 | world silent | |
| E5 | `ComponentLookUpPtr` +0x28, `ComponentsNameAndIndex` +0x28 | 2 | `EntityDetails`, `ComponentLookUpStruct` | every `TryGetComponent` | LIVE `EntityLayoutSearch` (a map whose entries name components, one of `Positioned`, `Render`, `Life`…, with indexes inside the vector); SEM `getter Life lookup`, `getter Life map` | 2 | world silent | |
| E5b | name/index entry (pointer, index, 0x10 bytes) | 1 | `ComponentNameAndIndexStruct` | the same | LIVE `EntityLayoutSearch`: the entry's size (the smallest that fits), name and index nearest where measured, every index distinct, four names over the entities judged before a move; the entities met read their maps again | 1 | world silent | simulated: +8, name and index swapped, +0x18 |

### 1.5 Components the plugin reads

| ID | Field | n | Struct | Used by | Protections | N | If lost | Notes |
|---|---|---|---|---|---|---|---|---|
| C1 | `CurrentWorldPosition` +0x138 | 1 | `RenderOffsets` | every distance and direction | LIVE `JudgePosition`; SIG two (`Render.WorldPosition`) | 2 | world silent | not judged while the camera is off the player |
| C2 | `CharactorModelBounds` X/Y/Z +0x144 | 3 | `RenderOffsets` | body-edge gaps, weak-point guide | SIG L31 (Y), L32 (Z); X follows; CHECK (2026-11-10) sweep invariant `body sizes` ([compatibility.md](../compatibility.md#live-invariants)): reports, moves nothing | 1 | one feature: enemy and boss gaps | X (the one used) moves with the field through the Y and Z lines' bias |
| C3 | `RenderComponent.NameOffset` 0x160 | 1 | plugin | entity names | LIVE `ProbeRenderNames`; LIVE `ProbeRenderNameByClass` (2026-12-08): the local player's Render name is its class name, which the passive-tree catalog's `classes` holds for the character's path (FILE fact, live search within 0x100) | 2 | cosmetic | judged once per game. Measured 2026-12-08 (section 3b): the first 0x400 bytes of Render hold exactly one wide string, at +0x160, on 24 entities of six kinds; simulated +0x168 live: `entity names moved from +0x168 to +0x160` by the class name "Mercenario" |
| C4 | `Health` +0x1B0 | 1 | `LifeOffset` | `IsAlive` (gates every enemy), player life | LIVE `StructShapes.PlaceVitals`; SEM `label "Life: "`, `geal IsAlive` | 2 | world silent | the living player's total must be above zero and its life no higher |
| C5 | `Mana` +0x208, `EnergyShield` +0x248 | 2 | `LifeOffset` | mana and shield alerts | LIVE `PlaceVitals` (same measurement); SEM `label "Mana: "`, `label "ES: "` | 2 | one feature: alerts | |
| C6 | `VitalStruct` `Total` +0x2C, `Current` +0x30 | 2 | `VitalStruct` | `IsAlive`, percentages | LIVE `StructShapes.VitalLayout` (three vitals point back with a total above zero and a living life; full vitals tell a total read one field late); SEM labels k=1/k=0 | 2 | world silent | simulated both ways (compatibility.md) |
| C6b | `VitalStruct` back-pointer +0x8 | 1 | `VitalStruct` | finding the vitals | LIVE `VitalLayout` (with the total) | 1 | world silent | |
| C7 | `Reaction` +0x1E0 | 1 | `PositionedOffsets` | `IsFriendly` (every enemy) | SIG L30; LIVE `JudgeReaction`; SEM `called "Team: " 1 returns 0` | 3 | world silent | |
| C8 | `AnimationId` +0x8B0 | 1 | `ActorOffset` | dodge and parry warnings, enemy states | LIVE `AnimationFieldSearch`; SEM `geal SetActorType` | 2 | one feature: combat warnings | judged in the first fight |
| C9 | `ActiveSkillsPtr` +0xB08 | 1 | `ActorOffset` | skill names, cooldown pairing | LIVE `IsSkillList`; SEM `field "Active Skills: "` | 2 | one feature: skills | `SkillsOffset` follows (`WorldLayoutWatch.cs:277-278`) |
| C10 | `CooldownsPtr` +0xB20 | 1 | `ActorOffset` | cooldown cues | LIVE `IsSkillList` (vector right after the skills, multiple of 0x48) | 1 (f) | one feature: cooldown cues | follows the skills' shift; no own check |
| C11 | `SkillEntrySize` 0x10 | 1 | plugin | skill list stride | SEM two rules on two functions (`layout:SkillEntrySize`); CHECK `IsSkillList` (bytes % 0x10) | 1 | one feature: skills | |
| C12 | cooldown entry: `EntrySize` 0x48 (L43), `Uses` 0x10 (L39), `MaxUses` 0x30 (L40), `Time` 0x34 (L41), `SkillId` 0x3C (L42) | 5 | plugin | `SkillCooldownWatch` | SIG; CHECK (2026-11-10) `IdLinkCheck` for `SkillId`: some entry names one of the actor's skills, else said as the cooldowns after 20 readings in each of two areas | 1 | one feature: cooldown cues | |
| C13 | `ActiveSkillDetails.SkillId` +0x40 (host and plugin) | 2 | `ActiveSkillDetails` | skill identity | SIG L27, L28; CHECK `IdLinkCheck` (with C12's `SkillId`: one match proves both) | 1 | one feature: skill names | |
| C14 | `LevelKey` +0x58 | 1 | plugin | skill names | SIG L29; SEM; LIVE `SkillLevelKey` (2026-11-10): a key into GrantedEffectsPerLevel nearest it on the player's skills, two skills agree | 3 | one feature | the live search runs only while no listed skill reads where the offset stands; unit test of `DatKeySite`'s search only |
| C15 | `PoiseThreshold` 0x4E4, `Poise` 0x4E8 | 2 | plugin | heavy-stun bar | SIG L44-45; LIVE `PoiseSearch` | 2 | one feature: stun bar | |
| C16 | `StatusEffectPtr` +0x160 | 1 | `BuffsOffsets` | ailments, hazards, enemy states, hidden-monster filter | LIVE `IsBuffList` (not judged with no buff on the player); SEM `callee HasBuff`, `label "Buffs: "`, `geal GetBuffTotalCount` | 2 | one feature family: statuses | |
| C17 | `BuffDefinationPtr` +0x8 | 1 | `StatusEffectStruct` | buff ids | CHECK: the chain `IsBuffList` walks; SEM `called "Buffs: " 1 arg 2 0` | 1 | one feature family: statuses | |
| C17b | `BuffDefinitions.Name` +0x0 | 1 | `BuffDefinitionsOffset` | buff ids | LIVE `JudgeBuffs`: the row's field nearest +0 that reads as a lower-case id, found with the list (names read before are read again); SEM `called "Buffs: " 1 arg 2 deref 1` | 2 | one feature family: statuses | |
| C18 | `StatusEffectStruct.Charges` +0x40 | 1 | `StatusEffectStruct` | charge speech | SIG L18; SEM `called "Buffs: " 1 arg 2 1` | 2 | one feature: charges | |
| C19 | `StatsChangedByItemsPtr` +0x160 | 1 | `StatsOffsets` | rage and stat readouts, stun trace | LIVE `IsStatsPointer`; SEM `geal GetStat`, `geal IfStat` | 2 | one feature: stats | |
| C20 | `StatsChangedByBuffAndActions` +0x1C8 | 1 | `StatsOffsets` | stats | FOLLOW the +0x160 segment | 1 (f) | one feature: stats | |
| C20b | `CurrentWeaponIndex` +0x168 | 1 | `StatsOffsets` | weapon set | FOLLOW the +0x160 segment; SEM `label "Weapon Set: "`; CHECK 0 or 1 | 2 | one feature: weapon-set news | |
| C21 | `StatsStructInternal.Stats` +0xF8 and the key/value pair layout | 2 | `StatsStructInternal`, `StatArrayStruct` | stats | LIVE value check `JudgeStatEntries`: the list and the pair (size, key, value) under which the `level` stat holds the Player component's level, every key distinct; `IsStatsPointer` judges through it | 1 | one feature: stats | |
| C22 | `Name` +0x1B0, `Xp` +0x1D8, `Level` +0x204 | 3 | `PlayerOffsets` | level-up, other players' names, XP | SIG L15-17; level range check; SEM `label "Character Name: "`, `"Experience: "`, `"Level: "` | 2 | cosmetic | |
| C23 | `ObjectMagicProperties.Rarity` (+0x144) | 1 | `ObjectMagicPropertiesOffsets` | monster rarity cues, target narration | SIG L5; SEM `label "Rarity: "`; CHECK (2026-11-10) sweep invariant `monster rarity` ([compatibility.md](../compatibility.md#live-invariants)): reports, moves nothing | 2 | one feature: rarity cues | the sweep's vectors start after it (+0x150) and do not cover it |
| C24 | `Mods.Rarity` +0x94 | 1 | `ModsOffsets` | item rarity speech | SIG L6; CHECK (2026-11-10) sweep invariant `item rarity` ([compatibility.md](../compatibility.md#live-invariants)): reports, moves nothing | 1 | one feature: item rarity | |
| C25 | `ImplicitMods` +0x150, `ExplicitMods` +0x168 | 2 | `ObjectMagicPropertiesOffsets` | monster mod names | SIG L7-8; LIVE sweep vector anchor; SEM `label "Implicit Mods: "`, `field "Explicit Mods: "` | 3 | cosmetic | |
| C26 | `ModArrayStruct.ModsPtr` +0x28 and stride 0x40 | 2 | plugin `GameLayout.ModArray` (`RowOffset`, `EntrySize`) | monster mod names | SIG L36-37 (placing `layout:ModRowOffset`, `layout:ModEntrySize`, no longer a report); SEM `label "Implicit Mods: " 1`, `label "Explicit Mods: " 1` (the dump reads the first entry's +0x28 and prints that Mods row's Id), `scale label "Implicit Mods: "`, `scale label "Explicit Mods: "` (it walks the rest by `index << 6`) | 2 | cosmetic | `MonsterMods` reads the two vectors through the host's remap (C25's protections reach it now) and the entry through the layout; the host's own `ObjectMagicProperties`/`Mods` lists still read `ModArrayStruct` raw, and `Values` stride 4 is hard-coded there (`ObjectMagicProperties.cs:94`): the plugin reads neither; SIMULATED live 2026-11-08 (+8, +8): both moved lines; a magic Grelwood monster's mods read ("de precisión") |
| C27 | `IsTargetable` byte 0x69 | 1 | plugin | in-play filter | SIG L33; LIVE `InPlayFlag`; SEM `label "Targetable: "` | 3 | one feature: in-play filter (everything counts as in play when lost) | |
| C28 | `IsTargeted` byte 0x6B | 1 | plugin | interaction target | SIG L34; SEM `geal DisableHighlighting Targetable 0` (the evaluator clears `[Targetable+0x6B]`, then the highlightable byte 0x6A that `EnableHighlighting` sets); FOLLOW the flag's shift (`EntityFields.cs:173`) | 2 | one feature: interaction target | SIMULATED live 2026-11-08 (+1): moved line; the interaction target said in town ("El bosque singular, A", the portal) |
| C29 | NPC marker row 0x50 | 1 | plugin | quest marker | LIVE `EntityFields.JudgeMarker` (needs an NPC that shows one) | 1 | cosmetic | |
| C30 | `ChestsDataPtr` +0x160 (L9) | 1 | `ChestOffsets` | chest radar | SIG | 1 | one feature: chests | |
| C30b | `IsOpened` +0x168 (L10) | 1 | `ChestOffsets` | chest radar | SIG; SEM `label "Chest open: "`; CHECK (2026-11-10) sweep invariant `chest flags` ([compatibility.md](../compatibility.md#live-invariants)): reports, moves nothing | 2 | one feature: chests | |
| C31 | `IsLabelVisible` +0x21 (L11), `StrongboxDatPtr` +0x50 (L12) | 2 | `ChestsStructInternal` | chest, breakable, strongbox kind | SIG; CHECK (2026-11-10) sweep invariant `chest flags` ([compatibility.md](../compatibility.md#live-invariants)): reports, moves nothing (the label flag, and through it C30's data pointer) | 1 | one feature: chests | |
| C32 | `Shrine.IsUsed` +0x24 | 1 | `ShrineOffsets` | shrine radar | SIG L38 (placed, no longer a report); CHECK (2026-11-10) sweep invariant `shrine flag` ([compatibility.md](../compatibility.md#live-invariants)): reports, moves nothing (five shrines over the areas of a session) | 1 | one feature: used shrines still announced | no code anchor: no dump, no GEAL function, and `GetComponent<Shrine>` has one caller that reads nothing of it (2026-11-08); no live check: no shrine in town, and a used shrine is told only by its use |
| C33 | `IsBlocked` +0x30 | 1 | `TriggerableBlockageOffsets` | barriers, doors | SIG L13; CHECK (2026-11-10) sweep invariant `blockage flag` ([compatibility.md](../compatibility.md#live-invariants)): reports, moves nothing | 1 | one feature: barriers | |
| C34 | `StatesValues` +0x160 | 1 | `StateMachineComponentOffsets` | trial traps | LIVE sweep vector anchor; SEM `field "StateMachine state "` | 2 | one feature: traps | |
| C34b | state list +0x10 and definition stride 0xC0 | 2 | `StateMachine` (settable `StateListOffset`, `StateStride`) | trial traps | LIVE `JudgeStateMachines`: every state of up to four machines reads a distinct name; SEM `label "StateMachine state " 2` (`add rax,[def+0x10]`), `scale label "StateMachine state "` (`lea rax,[rcx+rcx*2]; shl rax,6`), as `layout:StateListOffset`, `layout:StateStride` | 2 | one feature: traps | a live judgment that moved them first is kept; SIMULATED live 2026-11-08 (+8, +8): both moved lines and "Layout: state machine states moved from +0x18 to +0x10" before any machine was judged |
| C35 | charges: `InternalPtr` +0x10 (L22), `current` +0x18 (L21), `PerUseCharges` +0x18 (L23) | 3 | `ChargesOffsets` | flask charges | SIG; CHECK (2026-11-10) sweep invariant `flask charges` ([compatibility.md](../compatibility.md#live-invariants)): reports, moves nothing | 1 | one feature: flasks | |
| C36 | `Stack.Count` +0x18 | 1 | `StackOffsets` | stack counts in item speech and pick-up news | SIG L24; CHECK (2026-11-10) sweep invariant `stack counts` ([compatibility.md](../compatibility.md#live-invariants)): reports, moves nothing (ground items; `StackSizeDataPtr` and `MaxStack` are read for it, so L25, L26 now protect something) | 1 | cosmetic | |
| C37 | `BaseItemTypesRowPtr` +0x18, `DisplayNameRowPtr` +0x10 | 2 | `BaseOffsets` | item base name | LIVE `BaseNameField` (tooltip titles are the fallback, not a re-find) | 1 | cosmetic | |
| C38 | `ItemEntityPtr` +0x28 | 1 | `WorldItemOffsets` | ground items (radar, labels) | LIVE `OffsetHealer.JudgeGroundItems` (up to four ground items lead to entities under `Metadata/Items/`) | 1 | one feature: loot | not simulated live: no item on the ground in town |
| C39 | `AnimatedEntityPtr` +0x280, `ModelInfoPtr` +0x358, `ModelFileRecordPtr` +0x18 | 3 | `AnimatedOffsets` | map-hint model path | none | 0 | cosmetic | no code reads +0x280 (stale upstream field, exe-layouts.md); no named function reads +0x358 or its +0x18 (the `Animated Object: ` dump prints the path through +0x350) |
| C39b | `AnimatedObjectPtr` +0x350 | 1 | `AnimatedOffsets` | the dodge clock and attack reading (`AttackReader`) | SIG L55 (three, after `GetComponent<Animated>` in `IfHasAnimation`, `SwitchAOTypeName` and the animated-object helper the mesh and effect-pack functions share); SEM `field "Animated Object: " 0` (the Animated dump), `geal IfHasAnimation Animated 0`; CHECK `AttackFieldCheck` (the object's path ends in `.ao`, its name map holds `AnimationController`) | 2 | one feature: dodge warnings | added 2026-11-08; SIMULATED live 2026-11-08 (-8): moved line; "Layout: dodge: animated object, attack clock, clip events where measured" in the Grelwood |
| C40 | minimap icon row pointer +0x20 (host `IconName`) | 1 | `MinimapIcon.cs` | NPC and exit classification | SIG L35 moves the host's `MinimapIcon.RowOffset` too; SEM `geal SetMinimapIcon MinimapIcon 0` (the evaluator stores the row at +0x20); names read before are read again | 2 | one feature: icon-based classification | |

### 1.6 UI element base (host `UiElementBaseOffset`) and plugin element fields

| ID | Field | n | Struct | Used by | Protections | N | If lost | Notes |
|---|---|---|---|---|---|---|---|---|
| U1 | `Self` +0x08, `ChildrensPtr` +0x10 | 2 | `UiElementBaseOffset` | every tree walk | LIVE `UiElementLayoutSearch` on the UI root (its own address; children that are elements pointing back) | 1 | menus silent | judged before any walk; the plugin's readers follow the remap (`HostStructs`) |
| U2 | `ParentPtr` +0xB8 | 1 | `UiElementBaseOffset` | roots, panels | LIVE `UiElementLayoutSearch` (the children's parent field points at the root) | 1 | menus silent | |
| U3 | `Flags` +0x168 with the visible bit 0x0B | 1 | `UiElementBaseOffset` | `IsVisibleFlag`, rects | LIVE (weak) `UiElementLayoutSearch`: the root visible with its scale index, its descendants not all alike, at the parent's or the size's shift | 1 | menus silent or reading hidden controls | |
| U3b | position-modifier bit 0x0A | 1 | `UiElementBaseOffset` | rects | none | 0 | one feature: positions | the flag word's bits are tested in thousands of unnamed UI functions (`test`, `shr` then `test`); no string found names a bit (the one function loading `disabled` near a flag read looks it up as a state machine's state, 0xE4DB20 in the hotfix). Measured 2026-12-08: no flip seen in any state pair; about 99% of 19995 elements carry it, and the 92 elements with a nonzero position modifier (+0x108) also always carry bits 0x4-0x7, 0x9 and 0xD, so no live judgment can single 0x0A out |
| U4 | `UnscaledSize` 0x270 | 1 | `UiElementBaseOffset` | on-screen rects | LIVE `UiElementLayoutSearch` (the root's size is the base resolution 2560 x 1600) | 1 | one feature: positions, on-screen tests, passive-tree geometry | |
| U4b | `RelativePosition` 0x100, `PositionModifier` 0x108, `LocalScaleMultiplier` 0x118 | 3 | `UiElementBaseOffset` | on-screen rects | FOLLOW the parent's or the size's shift, CHECK the root at the origin with scale 1 | 1 (f) | one feature: as U4 | |
| U4c | `ScaleIndex` 0x172 | 1 | `UiElementBaseOffset` | on-screen rects | FOLLOW the flags group (the root's 3) | 1 (f) | one feature: as U4 | |
| U5 | `Vtable` +0x0 | 1 | `UiElementBaseOffset` | list item kinds (`UiSemantics.Lists.cs:488`) | CHECK | 0 | cosmetic | the compiler puts a polymorphic class's vtable pointer first: it cannot move short of a new class, so there is nothing to find again |
| P1 | `Element.NameOffset` 0x98 | 1 | plugin | roles, layers, every name test | LIVE `ProbeNames` | 1 | menus silent | the layer search (L-rows) depends on it |
| P2 | `ManagerOffset` 0x90 | 1 | plugin | manager lookup | FOLLOW name; LIVE `ElementFieldSearch.Manager` (2026-11-10): the first elements of a tree share one pointer there and that object, no element, holds their root | 2 | menus silent | also `AdoptManager`; with under three elements to judge it on it only follows; unit test only |
| P3 | `FontOffset` 0xC0 | 1 | plugin | text-field hint test | FOLLOW name | 1 (f) | cosmetic | |
| P4 | `TooltipsOffset` 0x120 | 1 | plugin | item, skill, passive tooltips | FOLLOW name; LIVE `TooltipRoot` search (`UiSemantics.Tooltips.cs:54`) | 2 | one feature: tooltips | |
| P5 | text: tagged 0x360, text 0x490, copy 0x538 | 3 | plugin | all label text | LIVE `ProbeText` (one measurement) | 1 | menus silent | |
| P6 | `TextColorOffset` 0x6D0 | 1 | plugin | colour words | FOLLOW text | 1 (f) | cosmetic | |
| P7 | `Image.TextureOffset` 0x240 | 1 | plugin | icon-only elements | LIVE `ProbeTextures` | 1 | one feature: image-only items | |
| P8 | `AltTextureOffset` 0x238 | 1 | plugin | smaller image class | FOLLOW texture | 1 (f) | cosmetic | |
| P9 | flag bits: interactive 0x1B, navigable 0x0E, text input 0x10 | 3 | plugin | roles on pre-game screens | LIVE `FlagBits` | 1 | one feature: control roles | |
| P10 | enabled bit 0x0D | 1 | plugin | disabled controls | LIVE `FlagBits.WatchLoginButton` (2026-12-08): at login the `login_button` loses one bit of its flags the moment Conectarse is pressed, and that bit is the enabled bit (`BitSearch.ClearedBit`); CHECK: only noticed lost (`FlagBits.EnabledTrusted`) | 1 | cosmetic: all read enabled | no code names it (the stick step tests 0x2000 with 0x40000, unnamed). Seen flipping 2026-12-08: the login button 0x8546EF1 -> 0x8544EF1 0.74 s after A, the options' Guardar 0x8540EF1 <-> 0x8542EF1 as an option toggled; judged live at two logins (`enabled flag (seen flipping) where measured`); a moved bit is unit-tested only |
| P11 | `UiManager.RootOffset` 0x688 | 1 | plugin | manager root | LIVE `AdoptManager` | 1 | menus silent | |
| P12 | `CurrentOffset` 0x748 | 1 | plugin | focus tracking (the core of menu reading) | FOLLOW the root slot; LIVE `FocusSlotCheck` (the slot that takes each element of this manager first while the player moves, three moves) | 2 | menus silent | the inventory grid moves its cursor, not its focus: a button menu judges it |
| P12b | `LastFocusedOffset` 0x750, `HoveredOffset` 0x760 | 2 | plugin | focus tracking | FOLLOW the focus | 1 (f) | menus silent | |
| P13 | `PadStateOffset` 0x768 | 1 | plugin | L3 and stick gestures | FOLLOW root; CHECK sticks within +-1 | 1 (f) | one feature: pad input | |
| P14 | pad button bit layout (`Shift`) | 1 | plugin | every pad button | LIVE `PadButtonCheck` (left trigger seen twice) | 1 | one feature: pad input | |
| P15 | `PlayerStride` 0x240 | 1 | plugin | co-op focus | SIG L48 | 1 | cosmetic | |

### 1.7 In-game layers

| ID | Field | n | Struct | Used by | Protections | N | If lost | Notes |
|---|---|---|---|---|---|---|---|---|
| L1 | `HudLayerOffset` 0x558, `MapOverlayOffset` 0xB90, `DeathScreenOffset` 0xCF0, `SkillBarOffset` 0x610 | 4 | `GameLayout.InGameUi` | HUD, map, death screen, skill bar | NAME (`HUD`, `map_overlay`, `death_screen`, `skill_bar`) | 1 | one feature each | needs P1 and A5 |
| L2 | `InventoryPanelOffset` 0x378, `ChatLayerOffset` 0xA60 | 2 | `GameLayout.InGameUi` | inventory, chat | LIVE shape (`panels_parent`; `textField` + `scrollbar`) | 1 | one feature each | |
| L3 | `TutorialLayerOffset` 0xDD8 | 1 | `GameLayout.InGameUi` | tutorial box | FOLLOW the nearest layer found | 1 (f) | cosmetic | no name, no shape |
| L4 | `BindDisplayOffset` 0x788 | 1 | `GameLayout.InGameUi` | skill picker | NAME (`bind_management_display`) | 1 | cosmetic | a miss is not reported |
| L5 | `PartnerSkillBarShift` 0x1A0 | 1 | `GameLayout.InGameUi` | co-op skill bar | LIVE (named `skill_bar`, another element) | 1 | cosmetic | |

### 1.8 Control subclasses

| ID | Field | n | Struct | Used by | Protections | N | If lost | Notes |
|---|---|---|---|---|---|---|---|---|
| K1 | combo box: items 0x688, parallel 0x6A0, selected 0x518, highlight 0x528, open 0x538 | 5 | `GameLayout.ComboBox` | option dropdowns | LIVE `ComboBoxFits` | 1 | one feature: dropdowns (the only group said when lost) | |
| K2 | slider: value 0x37C, max 0x388, min 0x38C | 3 | `GameLayout.Slider` | option sliders | LIVE `ReadSliderState` | 1 | one feature: sliders | a slider at its minimum proves nothing |
| K3 | inventory grid: cell size 0x33C, server inventory 0x6F8 | 2 | `GameLayout.InventoryGrid` | inventory readout | LIVE `InventoryReader.TryReadGrid`; LIVE `InventoryReader.SizeFits` (2026-12-08): the grid's unscaled size over the cell size is its server inventory's `TotalBoxes` (`GridSize.Matches`) | 2 | one feature: inventory | measured on the bag, a weapon, the main hand, a ring, body armour and belt (section 3b); a flask slot is the exception (a 1x1 element of the 5x2 belt), so either way alone may judge. Simulated all grid fields +8 live: `inventory grid moved from +0x344 to +0x33C` |
| K3c | inventory grid: hovered 0x350, cell 0x358, item entity 0x4E0 | 3 | `GameLayout.InventoryGrid`, `InventoryItem` | inventory readout | LIVE `InventoryReader.TryReadGrid` (the first two shift with the found grid) | 1 | one feature: inventory | split from K3 2026-12-08: the size rule judges only the cell size and the server inventory |
| K4 | `TabButton.SelectedOffset` 0x391 | 1 | plugin | tabs | LIVE (weak: needs a second bar) | 1 | one feature: tabs | |
| K5 | `BindingIndexOffset` 0x370, `SkillDetailsOffset` 0x2D8 | 2 | `GameLayout.SkillSlot` | skill bar | LIVE (binding indexes 0..23; details lead to a GrantedEffectsPerLevel row) | 1 | one feature: skill bar | |
| K6 | passive canvas state 0x3D8, node record 0x2C8 | 2 | `GameLayout.PassiveTree` | passive tree | LIVE `TreeState`, `NodeRecord` | 1 | one feature: passive tree | |
| K7 | `NodeInBuildOffset` 0x70C | 1 | `GameLayout.PassiveTree` | build planner | SIG L46 | 1 | one feature: build planner | |
| K8 | graph: state file 0x160, allocated 0x1A8 | 2 | `GameLayout.PassiveTree` | the canvas's proof, allocations | LIVE `PassiveTreeFields` | 1 | one feature: passive tree | the allocated list is judged by every graph id of the files since 2026-11-10 |
| K8f | graph: content 0x28, edge list 0x58 | 2 | `GameLayout.PassiveTree` | links, the stick's second order | LIVE `PassiveTreeFields`; FILE `passive-tree.json` `links` (`UiSemantics.LinksFromFiles`), compared with the edge list on every record | 2 | cosmetic: the stick's order from each record's own vectors | 2026-11-10, unit tests only; not found in memory is logged, not said |
| K9 | `AllocatedEntrySize` 4 | 1 | `GameLayout.PassiveTree` | allocations | LIVE `AllocatedListCheck.EntrySize` (2026-12-08): the smallest of 2, 4 and 8 bytes at which the list where measured names graph nodes, each once; CHECK: shape of the list | 1 | one feature: passive tree | simulated 8 live: `passive tree allocation entries moved from +0x8 to +0x4` (the report prints the size as an offset) |
| K9f | `EdgeToOffset` 0x8 | 1 | `GameLayout.PassiveTree` | links | CHECK: shape of the edge list; FILE as K8f | 1 | cosmetic | |
| K9b | node record's edge vectors: `RecordInEdgesOffset` 0x38, `RecordOutEdgesOffset` 0x50 | 2 | `GameLayout.PassiveTree` (settable since 2026-11-10) | the stick step's link order | LIVE `RecordEdgesSearch` (the graph file's edge list says how many edges end and start at each record; nine records in ten hold a vector of that many whose first edge names them); CHECK per reading (`RecordEdgeOrder`: every edge names the record, else the order comes from the file's list) | 1 | cosmetic: the link order rebuilt from the file | added 2026-11-10; when nothing fits it is logged, not said; unit test only |
| K10 | `ButtonMenu.SelectedIndexOffset` 0x348 | 1 | plugin | button menus | SIG L47; CHECK index >= 0 | 1 | one feature: button menus | read without a text shift (`UiSemantics.Lists.cs:108`) |
| K11 | class selector id 0x390, index 0x394 | 2 | `GameLayout.ClassSelector` | character creation | LIVE `SelectorAgrees` | 1 | one feature: class selection | |
| K12 | panel title 0x2E8 | 1 | plugin | panel names | LIVE `TitleAt` (weak) | 1 | cosmetic | |
| K13 | text-field hint 0x798 | 1 | plugin | text fields | LIVE `Placeholder` | 1 | cosmetic | |
| K14 | check box state 0x60A | 1 | plugin | toggles | LIVE `Changing` (judged only when the player toggles) | 1 | one feature: toggles | |
| K15 | selectable list index 0x388 | 1 | plugin | lists | LIVE `Changing` | 1 | one feature: lists | |
| K16 | options section active 0x368, row index 0x370 | 2 | plugin | options | LIVE `IsSectionRow` (weak) | 1 | cosmetic | |
| K17 | world-map depth byte 0x566 (1.0: 0x567, `layout:MapSurfaceShown`) | 1 | plugin | world map | LIVE `Changing` | 1 | cosmetic | |
| K18 | `ContinueGreyOffset` 0x3FA | 1 | plugin | name too short | FOLLOW text shift (`UiSemantics.Selectors.cs:79`) | 1 (f) | cosmetic | |
| K19 | a pin element's key, `MapPinRow.ElementPinOffset` 0x2D0 (1.0: 0x2D8; its state bytes do not follow it, `layout:MapPinState`) | 1 | plugin | world-map pins of an area | LIVE `DatKeySite`: a key into MapPins nearest where measured, two pins agree | 1 | one feature: the pins an area lists | simulated +8, -0x18 |
| K19b | the canvas's hovered pin 0x378 | 1 | plugin | the pin under the cursor, which canvas shows | LIVE `ControlFields.ChangingAt` (`HoveredPin`): of the canvas's keys into MapPins within 0x100, the one that changes from pin to pin as the cursor moves (the current area's at 0x358 stays put); CHECK `DatKey.Row` table name | 1 | one feature: world-map pins | 2026-11-08, unit test only; the canvas is now found by either key, so it is found with no pin hovered; SIMULATED live 2026-11-08 (-8 both): the canvas was never found (both keys at the moved place), so the search never ran and no pin was read; fixed `2aca1f2` (the current pin's key is looked for within reach before the hovered pin is proved): "world map hovered pin moved from +0x370 to +0x378", `mappin` named G1_5, `layout` "ok (seen changing)" |
| K20 | dat key layout: `KeyFileOffset` 0x8, `FileNameOffset` 0x8 | 2 | `DatKey` (from `GameLayout.SkillSlot`) | every dat foreign key | LIVE `DatKey`: before any key has read, a key that does not read is searched (once a second) for the file pointer and the name nearest where measured that name the expected table; taken for every key once a key of a second table reads through it | 1 | one feature family: skill, passive, class and pin names | simulated: both +8; file +8 and name -8; name +0x18 |

### 1.9 Dat columns

| ID | Field | n | Struct | Used by | Protections | N | If lost | Notes |
|---|---|---|---|---|---|---|---|---|
| D1f | 10 of the 20 columns of `dat-columns.json` the plugin applies, those whose fact a file catalog also gives: PassiveSkills Name, GraphId, Characters, IsKeystone, IsNotable, IsIconOnly, IsJewelSocket (`passive-tree.json`), Characters.Name (its `classes`), GrantedEffects.ActiveSkill and ActiveSkills.DisplayedName (`gems.json` `skills`) | 10 | plugin `GameLayout.PassiveTree`, `SkillSlot` | passive nodes, class names, skill names | DAT as D1; FILE by the row's Id (`PassiveTreeCatalog`, files first) or the GrantedEffects Id (`GemCatalog`, the game's read first, the files when it is no text or judged moved); CHECK the two compared (`CatalogCrossCheck`, `SkillNameCheck`) | 2 | cosmetic: nothing heard changes | 2026-11-10, unit tests and the shipped catalogs only; a node the files lack and the row a class sees in another's place still read the columns |
| D1 | the other 10 columns, which no catalog backs: Mods.Name, MinimapIcons Label and RowSize, GrantedEffectsPerLevel.GrantedEffect, MapPins x4, WorldAreas AreaLevel and IsTown | 10 | plugin `GameLayout.*Row`, `DatColumns` | names, passive flags, pins | DAT `DatColumnExtractor` / `DatContentColumns` (measured offset stays if the file lacks it) | 1 | cosmetic for names; one feature for passive flags and pin content | plugin applies 20 of them (`DatColumns.cs:21-42`); `WorldAreas.Name` goes to the host only |
| D2 | `WorldAreaDatOffsets.NamePtr` +0x8, `IsTown` +0x14 (host remap) | 2 | `WorldAreaDatOffsets` | area name, town flag | DAT via `PlaceFromCode` (`PlaceWorldAreaColumns`); SEM `world GetAreaName deref 1`, `world IfTownArea deref 1`, `world IfTownOrHideoutArea deref 1` (the area's own WorldAreas row, `[world+0xA0]`, then `[row+0x8]` and `cmp byte [row+0x14],0`) | 2 | cosmetic | the plugin's own read of `NamePtr` (`GameStateService.cs:172`) bypasses the remap (3.1 item 6); SIMULATED live 2026-11-08 (+8, +4): both moved lines (code and semantic); the town named on arrival, the world map pin said "Pueblo" |
| D3 | `WorldAreaDatOffsets.IdPtr` +0x0 | 1 | `WorldAreaDatOffsets` | area id shape | DAT `WorldAreas.Id` (`DatColumnSearch.IsIdColumn`: a string with no blank, distinct on every row, nearest +0), placed with D2; SEM `world GetAreaId deref 1` (`mov rdx,[rax+0xA0]; mov rdx,[rdx]`) | 2 | cosmetic | |
| D4 | a passive node record's PassiveSkills key at +0, `RecordSkillKeyOffset` | 1 | `GameLayout.PassiveTree` | every passive node | LIVE `DatKeySite`: a key into PassiveSkills nearest +0, two records agree | 1 | one feature: passive tree | simulated +8, +0x18 |
| D4c | row id at +0: `CharacterIdOffset` | 1 | `GameLayout.PassiveTree` | the player's class start | DAT `Characters.Id`; FILE `passive-tree.json` `starts` by the player's path (`PassiveTreeCatalog.StartOf`), which reads no Characters row | 2 | cosmetic | 2026-11-10 |
| D4b | row id at +0: `EffectIdOffset` (also the key the files' skill names are found by) | 1 | `GameLayout.SkillSlot` (settable since 2026-11-08) | Parry and cull skills by id | DAT `GrantedEffects.Id` (`DatColumnSearch.IsIdColumn`, nearest +0) | 1 | one feature: start node, parry and cull cues | no named function of the exe reads either table's Id (`IsMalePlayer`, `GetAscendancyName` go through other columns); SIMULATED live 2026-11-08 (+8): "Dat columns: Characters.Id moved from +0x8 to +0x0" and GrantedEffects.Id; `skills` named every skill |
| D5 | `AreaLoadingState.CurrentAreaRowOffset` 0xEA0 | 1 | plugin | area name on load | LIVE `GameStateService.AreaRowOffset` | 1 | cosmetic | said when lost |

## 2. Gap list (fields with 0 or 1 protection, most impactful first)

Closed on 2026-11-08, each simulated live in both directions unless said ([surviving game updates](../compatibility.md), "Simulated
2026-11-08"): the entity path and component lookup (E3-E5, `EntityLayoutSearch`), the game state object and the in-game and
loading states (G2, G3, `GameStateLayout`, `GameStateRoles`), the UI element base (U1-U4, `UiElementLayoutSearch`) with a
plausibility check of the window cull (G4), the terrain's tile size and cells (T6), the UI focus (P12, `FocusSlotCheck`) and the
in-game layer roots (A5), the vitals' inner fields with a value check (C4-C6), the ground item's entity (C38, unit test only: no
item on the ground in town), the player's inventories (A12, A13, `InventoryLayoutSearch`), the host's icon row (C40) and the
co-op list (A16). The plugin reads host structs through the host's remap and a public host API (section 3.1 item 6).

Closed in the second pass the same day, each simulated live unless said ([surviving game updates](../compatibility.md)): the entry
layouts the searches read through (E5b, A12b, A13b), the dat key layout (K20), a pin's and a passive node's key (K19, D4), the game
menu by what it does and the other states' names from the roles around them (G3b-G3e), and value checks on the stat pairs (C21,
the player's level), the buff id (C17b) and the state machines' definitions (C34b, the states' names). The code rules added C11,
C14, C17b, C32, T1, T3, T4 and G4's fallback pattern.

Closed in the gap pass the same day (code rules measured on the five archived builds, [exe-layouts.md](exe-layouts.md#the-gap-fields)):
the mod entries (C26, two code rules and their signatures now placing), the WorldAreas row's Id, name and town flag (D2, D3, code
rules beside the dat columns), the terrain's tile array (T2), the targeted byte (C28, no longer a follower), the state machine's list
and stride (C34b), the minimap icon's row (C40) and the dodge's animated object (C39b, new row: three signatures and two rules). The
Characters and GrantedEffects Ids (D4b) are found in the file by what they hold (DAT), and the hovered pin (K19b) by the key that
changes as the cursor moves (LIVE, unit test only).

What is left:

| Rank | Fields | N | Impact | Why, and what would anchor it |
|---|---|---|---|---|
| 1 | A1, A10, A14, A15, E1, C1, E4b: area pointer, local player, entity lists, terrain, entity id, position, entity path (one shape each) | 2 | world silent | done 2026-11-08: six semantic rules and two signatures ([exe-layouts.md, the world fields](exe-layouts.md#the-world-fields)) |
| 2 | E5b, A12b, A13b | 1 | world silent (E5b), inventories | done 2026-11-08 (second pass) |
| 3 | K19b (the hovered pin), D4b (ids at +0 of Characters and GrantedEffects rows) | 1 | world-map pins, start node, parry and cull | done 2026-11-08 (gap pass), one way each: no named function reads the canvas's keys or either table's Id. K19b needs a live simulation |
| 4 | C26 (mod entries), C32 (shrine used) | 2 / 1 | monster mod names, shrine radar | C26 done (gap pass). C32: no code anchor (no dump, no GEAL, one caller of its getter); a used shrine in play to judge it on |
| 5 | U3b (position-modifier bit), A6, C39, U5 | 0 | rects and cosmetic | D3 done (gap pass). A4 done 2026-12-08: no longer read (the town flag comes from the area row). P10 done 2026-12-08: the login button's flip (N 1). K9 done 2026-12-08: the entry size searched (N 1). U3b: no name reaches a flag bit, and live it never flips alone (section 3b); A6: a mouse over an entity; C39: no named reader of +0x358 (+0x280 is stale); U5: cannot move |
| 6 | G3e (ChangePassword, Credits), a state inserted after the in-game one | 0 | the state said on a change | ChangePassword and Credits are null in 0.5.5f, never current. A state inserted after the in-game one still needs the login screen's own anchor (`login_state_root_control`, `login_frame` in its UI tree) fed to `GameStateRoles` as a role, a live change of the plugin's pre-game reading |
| 7 | single-protection features (C2, C10, C12, C13, C20, C24, C29, C31, C33, C35-C37, T5, K1-K18, P1-P15, A12b, A13b, E5b, K19, K20, C21) | 1 | one feature each | T2, C28, C34b, C40 done (gap pass). For the rest a sweep of 191,188 candidate rules (label, field, called, stride, entry and scale over every dump label ending in `: `; geal, callee, world, object, deref, leaf and entry over every GEAL function of both tables and 48 components) on the five builds found none anchored on the field's own component: Render, Charges, Stack, Base, Mods, the chest data, TriggerableBlockage, the cooldowns and Stats 0x1C8 have no dump or GEAL function reading them, and the UI fields no name at all |
| 8 | G4: `GameCullSize` | 2 and a check | UI rect offset on non-16:9 | done 2026-11-08: a fallback pattern |

## 3. Doc and code mismatches

### 3.1 The doc says something the code does not do

Status 2026-11-08: every item below is fixed, in the doc or in the code (item 6: `HostMemory` and `HostStructs`).

1. `docs/compatibility.md:272-273` says `GameCullSize` "has a search". There is none: `Core.cs:160-166` takes the pattern's
   address, and only `Game States` has a fallback (`GameProcess.cs:272-275`). Line 75-76 (the world came back with `GameCullSize`
   broken) is true but proves nothing, because the cull value does not affect the world.
2. `docs/compatibility.md:6-7,20,79-81,229-233` cite `tools/package/gamehelper.patch`, `Update-GameHelper.ps1` and "the patch leaves the
   `FieldOffset` lines alone". Neither file exists (`tools/package/` holds `New-TestPackage.ps1`, `Publish-Release.ps1`, `README.txt`);
   `host/README.md:15` says the patch was merged into `host/`, and `e9fdbd2` edits `AreaInstanceOffsets` directly. `docs/status-history.md:143`
   repeats the old command. The "Still needs a person" steps (lines 229-233) therefore name a script that is gone.
3. `docs/compatibility.md:38` ("Any other component: GameHelper's verifier ... repair") and `:144-146` ("17 intact"): the verifier can fail
   only on a vector, a map, the owner back-pointer, an entity pointer or a vital with supplied hints (`OffsetHelperEngine.cs:983-996`;
   a bad generic pointer is `Weak`, `:1115-1140`). A component with no vector (Chest, Shrine, Player, Positioned, Base, WorldItem,
   Animated, Charges, Stack, Targetable, TriggerableBlockage, RenderItem, Transitionable) is "intact" on its header alone, so its
   fields are not checked by the sweep. Their protection is the signatures only (or nothing: WorldItem, Animated, Base's live search aside).
4. `docs/compatibility.md:29` lists "Entity id, valid flag" as both found by the key. Only `Id` is searched (`AreaLayoutSearch.FindEntityId`);
   `IsValid` moves along with it (`OffsetHealer.cs:151-158`).
5. `docs/compatibility.md:96` says the in-play flag makes "everything count as in play while unjudged or lost". While unjudged the measured
   flag is used (`EntityFields.cs:53` starts `InPlayTrusted = true`); everything counts as in play only once lost (`EntityFields.cs:178`,
   `EntityCatalog.Classify.cs:354-357`).
6. `docs/compatibility.md:40-41` ("no read site changes") holds for the host's `TryReadMemory<T>` (`SafeMemoryHandle.cs:119`). The
   plugin's `HostMemoryReader.TryRead<T>` (`HostMemoryReader.cs:71-80`) reads raw bytes, so every plugin read of a host struct skips the
   remap: `GameStateService.cs:172` (`WorldAreaDatOffsets`), `LocalInventories.cs:61,68,73` (`ServerData*`, `InventoryArrayStruct`),
   `UiManagerLocator.cs:105` and `UiTreeReader.cs:133,139` (`InGameStateOffset`, `UiRootStruct`). The doc's `report` fields (lines 212-213) admit
   this for three catalog entries only.
7. `docs/compatibility.md:249-250` says `WorldAreas.Name` is followed through `PlaceFromCode`; true for the host's `WorldAreaDat`, not for
   the plugin's own `AreaRowAt` read (item 6).
8. `Poe2Accessibility/Services/Layout/LayoutProbe.cs:10-11` (comment: "element base fields follow the control name") and `OffsetHealer.cs:68`
   (comment: `UiElementBaseOffset` is judged "by the plugin's UI probes") overstate: the probes move only `GameLayout.Element.*`
   (`LayoutProbe.cs:106-109`); nothing remaps `UiElementBaseOffset`.

### 3.2 The code does something the doc does not say

Status 2026-11-08: both are said now in compatibility.md.

1. `catalog/code-fields.txt` L14, L19, L20, L25, L26, L54 carry fields the plugin never consumes (Transitionable state, status
   effect times, stack size data, tile height multiplier). Harmless, but they count in "52 of 52" (51 before the gap pass).
2. `docs/compatibility.md:94` omits `map_overlay` from the in-game layers found by name; `InGameFields.cs:44` has it.

### 3.3 Code that defeats its own protection

Status 2026-11-08: fixed; the host reads the icon row at `MinimapIcon.RowOffset`, which the catalog line moves.

- `Poe2AccessibilityCore.cs:71` maps catalog target `layout:MinimapIconComponentRow` to `GameLayout.MinimapIconRow.ComponentRowOffset`, but the
  icon names that classify entities come from the host's `MinimapIcon.cs:60` (hard-coded `+0x20`). The signature fixes `MinimapIconLabel` only.

### 3.4 Unsure

Status 2026-11-08: the first two are settled (`FollowEntityId` and `Verified` merge their segments with the others; the
state slots are judged by `GameStateRoles`). `Rarity` now has a semantic rule as well.

- `OffsetHealer.FollowEntityId` (`:152-158`) calls `Remap(EntityOffsets, ...)`, which replaces the struct's segments; `Verified` does the same
  (`:528`). If a patch moves the entity id and `ComponentListPtr` by different amounts in one build, whichever runs second would drop
  the other's segment. Not simulated.
- `GameStates.cs:85-86` indexes the 13 state slots as constants; I did not check whether `GameStateHelper` validates the mapping elsewhere.
- Whether `Verified` would repair `Rarity` (C23) when `Details1` moves: its vector anchors start at +0x150, after the field, and a
  segment applies upward from its own offset (`OffsetHealer.cs:528`, `StructRemap.cs`), so I treat it as not covered.

## 3b. What needs the live game before a check can be designed (2026-11-10)

No offset or rule was guessed for these; each says what to measure and where.

| Field | What to measure | Where |
|---|---|---|
| C3 entity names (one fact: a text with a letter on half the entities) | a second fact that tells the name from the other strings of Render: dump 0x400 bytes of the Render component of ten monsters of three kinds and of two players (`peek.py hex`), list every wide string in them and what tells the name apart (does it differ per kind and repeat within one; does the same text appear in the entity's tooltip label) | any area with monsters and another player |
| K3 inventory grid (cell size 0x33C, server inventory 0x6F8) | whether the grid element's unscaled size divided by the cell size equals the server inventory's `TotalBoxes` (X, Y), on the main inventory, the flask belt and one equipment slot; if it does, the pair is an invariant of both fields | inventory open, dev command `dump` on the grid and `flasks` |
| A6 mouse hover chain (+0x300, +0x3F0, +0xA8) | what `MouseOverEntityAddress` reads with only the pad in use (always 0, or the last hovered entity), and whether a non-zero value is always the address of an awake entity; if so, "non-zero and no awake entity, five times" is a sound report | a town with NPCs, mouse then pad; log line `Mouse-over entity 0x…` |
| `RowNoLinkedStepOffset` 0x66 (PassiveSkills row) | read from the files 2026-11-10: a key, null on a main-tree row and set on an ascendancy's, so the gate is applied and over a third of the shown nodes carrying it is ignored and logged (`PlacesOf`). Still to see live: `passivenear` on an ascendancy node says `no linked step True`, and no `Passive stick: … read as skipping the linked step` on the main tree | passive tree open, an ascendancy chosen |
| U3 visible bit, U3b position-modifier bit, P10 enabled bit (host element base and `FlagBits`, other owners' files for the first two) | a control seen to flip each: for the visible bit a panel opened and closed (the element's flags word before and after); for the enabled bit the terms window's Continue as I Agree is ticked | login (terms window), inventory |
| K14, K15, K17, K19b fields found by watching them change | which other bytes of the control change while the value does not (timers, hover animations), over the whole 0x800: only then can a far search by change be made safe | options (check box), a selectable list, the world map |
| `Charges` maximum | where `ChargesInternalStruct` keeps the flask's maximum charges (the mod has only `PerUseCharges` at +0x18), so the charges invariant can use it instead of a bound | flask belt, a flask full and one partly used |
| `invariant: stack counts` | that the larger of `MaxStack`, `MaxStackTab` and the field between them is never under the count of a stack on the ground (gold, currency shards, a full stack) | an area with loot; `structs` twice in two areas, log `Layout: invariant: stack counts holds` |
| A12 inventories of a character with no item at all | whether `InventoryLayoutSearch` (another owner's file) finds the inventories when none holds an item; if not, the sweep says `inventories` lost on a healthy game | a new character before its first pick-up, should the game ever start one without flasks |

### Measured 2026-12-08 (build 26744644, PoE2 0.5.5h, pad only)

Raw facts from the live game, the day before the last week of the old layout. Dev commands `dump`, `dump visible`,
`entities`, `flasks`, `inventories`, `structs`, `layout`, `arearow`; byte reads with `tools/computer_use/peek.py`.

| Field | What was seen | Result |
|---|---|---|
| C3 entity names | Render's first 0x400 bytes on 24 entities hold exactly one std::wstring, at +0x160: the local player "Mercenario", four other players ("Druida" twice, "Guerrero", "Mercenario"), NPCs (El encapuchado, Shambrin, Zarka), four monsters of one kind (PlagueMorph, "Cadáver corrupto"), chests ("Cofre", "Urna" three times), a portal and a checkpoint; caravan guards hold none. A player's Render name is its class name, the passive-tree catalog's `classes` entry for its path (StrDexFourb -> Mercenario) | second way: the class name (N 1 -> 2) |
| K3 inventory grid | unscaled size / cell size = `TotalBoxes` on the main bag (960x400 / 80 = 12x5), Weapon2 (103.18x206.36 / 51.59 = 2x4), main hand (147.4x294.8 / 73.7 = 2x4), a ring (81.4 = 1x1), body armour (2x3), belt (2x1). A flask slot is a 1x1 element (83.6) whose server inventory is the 5x2 belt, the cursor at (3,0): the invariant does not hold there | second way for cell size and server inventory (N 1 -> 2) |
| A6 mouse hover chain | with the pad only, InGameState+0x300 = 0 in the hideout and in town, over 11 samples; +0x2F0 (the mouse UI root) is 0 too, while +0x310 and +0x318 (the pad's) are set | no report can be built from a pad session (N stays 0) |
| U3 visible bit | 0x0B flipped alone on 31 elements as the inventory opened (full dumps closed and open, 19213 elements in common); nothing else flipped | the host's rule holds |
| U3b position-modifier bit | no flip in any state pair; about 99% of 19995 elements carry 0x0A; all 92 elements with a nonzero PositionModifier (+0x108) carry it, but also always 0x4-0x7, 0x9 and 0xD | nothing singles 0x0A out (N stays 0) |
| P10 enabled bit | options' Guardar: 0x8540EF1 -> 0x8542EF1 as an option toggled, and back (said "Guardar X, no disponible"); `login_button`: 0x8546EF1 -> 0x8544EF1 about 0.74 s after A at Conectarse, then 0xC546EF1, then freed | the login watch (N 0 -> 1), judged live at two logins |
| K14 check box (options, two boxes) | idle 5 s: nothing in 0x800 changes; a focus move changes only +0x3F8 (01/00); a toggle only +0x60A (00 -> 01); +0x60B = 01 on both | a far search by change is safe if it ignores +0x3F8 |
| K15 selectable list (character selection item) | idle: nothing changes; each dpad step changes the int at +0x388 by one (2, 3, 4) and a float at +0x40C (0x43BCC0xx, 0x440420xx, 0x4429E0xx: the scroll) | the index moves alone among ints |
| K17, K19b world map canvas (child 5 of `map_control`) | idle: only the qword at +0x80 changes (over 40 samples); pin moves change only +0x378/+0x380 (a 16-byte dat key); the act tabs zero it; +0x566 still idle (the depth toggle not pressed) | a search by change must skip +0x80 |
| Charges maximum | a full life flask: current (+0x18) 75; internal (+0x10 pointer) +0x10 = 75, +0x14 = 75, +0x18 = 10, +0x1C = 10. A charm ("Vial de conexión a tierra"): internal +0x10/+0x14 = 40, +0x18/+0x1C = 30 | the maximum is likely internal +0x10; not proved (no flask partly used: the pad's flask button was not found) |
| invariant: stack counts | a stack of 10 Orbe de aumento on the ground: Stack +0x18 = 10; StackSizeData +0x20 = 5000, +0x24 = 100, +0x28 = 30 (the tooltip said 10/30) | holds on one stack; the logged invariant needs five entities over two areas |
| A4 WorldData area chain | `arearow`: the chain reaches a garbage row (0x261A9FE900) while [AreaInstance+0xA0] holds G2_10_1 | no longer read (the row comes from the area), the row leaves the table |
| `RowNoLinkedStepOffset`, A12 | not reached: the ascendancy view has no pad route found yet (LB switches to the Character screen); no character without items | still open |

## 4. Totals

Counted from the tables of section 1 (sum of `n` per `N`; a `(f)` follower counts as 1).

| N | Fields after the gap pass (after the second pass; after the first pass and the world rules; before the audit) | Rows (after the second pass) |
|---|---|---|
| 0 | 15 (21; 32; 63) | 8 (12) |
| 1 | 163 (166; 149; 149), of which 25 are 1 only because they follow another field's anchor (A16, E2, C10, C20, U4b, U4c, P2, P3, P6, P8, P12b, P13, L3, K18, G3d) | 87 (89) |
| 2 or more | 57 (47; 41; 10) | 47 (40) |
| Total audited | 235 (234; 222) | 142 (141; the gap pass added C39b, the dodge's animated object. Earlier: rows split where a search covers part of one; the game states' other names counted, K19's current pin no longer: the mod does not read it) |

After the robustness pass of 2026-11-10: P2 went from 1 (a follower) to 2, C14 from 2 to 3, and K9b (two fields, N 1) was
added: 15 fields at 0, 164 at 1 (24 of them followers), 58 at 2 or more, 237 audited in 143 rows. The checks that only
report (the sweep's invariants, `IdLinkCheck`) change no N.

After the file catalogs of 2026-11-10 (FILE counted as a way): D1's ten columns a catalog backs (D1f), the graph's
content and edge list (K8f) and the Characters Id (D4c) went from 1 to 2, the edge's far end (K9f) from 0 to 1: 14 fields
at 0, 152 at 1, 71 at 2 or more, 237 audited in 147 rows. The stat key rule gained a check that only reports (`StatKeyCheck`).

Counted from the tables by script, as before: the sum of `n` per `N` over the rows of section 1, a `(f)` follower at its own
number (C28 was `2 (f)` and counted at 2). The figures this section gave after the world rules (156 at 1, 34 at 2 or more) had
not been recounted after them.

After the live measurements of 2026-12-08: A4 is no longer read (its 2 fields left the table), P10 and K9 went from 0 to 1,
C3 from 1 to 2, and K3 split: cell size and server inventory (2 fields) at 2, hovered, cell and item entity (K3c) at 1.
10 fields at 0 (G3e 2, A6 3, C39 3, U3b 1, U5 1), 151 at 1, 74 at 2 or more, 235 audited in 147 rows.

History says where to look first: the area and entity structs moved in 0.5.4, 0.5.4c, 0.5.5 and 0.5.5f
(`docs/compatibility.md:18-19`), and no other field has moved in a real patch yet (`docs/compatibility.md:220-221`).
