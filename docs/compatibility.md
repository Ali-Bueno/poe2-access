# Surviving game updates

What a PoE2 patch can break, what follows it on its own, and what needs a person. Code: `LayoutProbe`,
`InGameFields`, `ControlFields`, `EntityFields`, `FlagBits`, `PassiveTreeFields`, `CompatibilityReport`,
`WorldLayoutWatch` (plugin); `AreaLayoutSearch`, `AreaInstanceLayout`, `OffsetHealer`, `StructShapes`, `StructRemap`,
`GameStatesSearch` (host, `host/GameReader`); `GameDataSetup` (start-up, `host/Poe2Access/Launcher`). Which fields have how many of these, and
the gaps: [field protection audit](research/field-protection-audit.md).

## What depends on the game's build
| Layer | Examples | After a patch |
|---|---|---|
| The host's reader (`host/`, from GameHelper2) | 3 byte patterns (the state object, the window cull twice); struct offsets in `GameOffsets` (area, entities, components) | Found again at run time by the searches below; the constants are kept at the current build's values. |
| The plugin's own offsets (`GameLayout`, ~86) | control name and text fields, UI manager focus fields, in-game layer fields, Render name, Targetable flag, dat row columns | The ones below are found again at runtime; the rest are checked only by the readings that use them. |
| Data from the game's files | `catalog/item-sounds.json`, `area-names.json`, `ui-catalog.json`, `dat-columns.json`, `passive-tree.json`, `gems.json`, the extracted sounds | Regenerated on the player's machine by the mod's start-up when the game's files change. |
| Static data read through the plugin's offsets that the files also hold (a passive node's name, kind and links, a skill's name) | `PassiveTreeCatalog`, `GemCatalog` | Read from the regenerated catalog by Id, the memory read kept beside it: [static data from the files](#static-data-from-the-games-files). |

## Found again at runtime (host)
The host's offsets are compiled in, so a patch that moved them silenced the whole world until a new host shipped: 0.5.5f
moved `AreaInstance` (level, hash, player +8; entities, terrain +0x28) and enemies, radar and items went quiet while the
menus kept reading. History says this is the common case: `AreaInstance` moved in 0.5.4, 0.5.4c, 0.5.5 and 0.5.5f. The
host's searches (once a patch to GameHelper2, now in `host/`) read those fields wherever they are.

| Field | How it is recognised | Where |
|---|---|---|
| Area: local player | an entity under `Metadata/Characters/` | `AreaLayoutSearch` |
| Area: server data | a player list leading to inventories, before the player | `AreaLayoutSearch` |
| Server data's player list, a player's inventories, an inventory's size and cells | a list of up to four players, the first with a list of 0x18-byte inventory entries, three in four of those inventories X by Y cells with one pointer per cell, the first few items in them entities under `Metadata/Items/` (at least one item). Judged in the sweep; a move makes the server data read its inventories again (it reads them once per area) | `InventoryLayoutSearch`, `OffsetHealer.JudgeInventories` |
| Ground items (`WorldItem.ItemEntityPtr`) | the pointer of up to four ground items leads to an entity under `Metadata/Items/` (none on the ground: not judged) | `StructShapes.IsItemEntity`, `OffsetHealer.JudgeGroundItems` |
| Area: entity lists | two adjacent MSVC maps, sentinel flagged, root's value an entity | `AreaLayoutSearch` |
| Area: terrain | the tile vector holds X × Y records of one size (a multiple of 8, 0x38 in 0.5.5f) and the walkable grid Y rows of tiles, each as many grid rows as a tile spans cells (23), a row two cells to a byte for X tiles; both sizes come from the terrain, and the cells per tile go to every grid reader (`TileStructure.TileToGridConversion`) | `AreaLayoutSearch` |
| Area: level, hash | level 1-100 in one byte (the next can hold a flag), then 8 bytes of flags and three vectors (any empty); a hash too large to be the top of a pointer, at the measured distance | `AreaLayoutSearch` |
| Entity id (the valid flag follows it) | the list's key equals the id, on the root and its child | `AreaLayoutSearch.FindEntityId` |
| Entity path and components (details pointer, path, component vector, lookup, name map) | the details lead to a wide string under `Metadata/`; the first and last component point back at the entity; the lookup's map names components (half its entries or more, one of `Positioned`, `Render`, `Life`…) with indexes inside the vector. Judged in the sweep on the player and four entities; searched whenever an area shows no world, since every area check asks an entity for its path. `ItemStruct` moves with `EntityOffsets` | `EntityLayoutSearch`, `OffsetHealer.JudgeEntityLayout` |
| Life | every vital points back at its component; one shift lands the measured ones on them (the game has seven vitals, GameHelper reads five). Inside a vital: when the measured back-pointer and total find under three vitals, or find them but none full (a total read one field late takes the current for the total), the pair nearest them under which three vitals point back with a total above zero, life above zero on one and, in the second case, two full with different totals: each vital opens with one pair of equal numbers (27300 and 27300 on 0.5.5f, the eight bytes GameHelper calls its vtable), which read as full on a hurt player with mana spent and moved the total to +0x58 (2026-11-12: every life 27300 of 27300, so no low life, no death, no boss life until the mod restarted). Then the living player's life total must be above zero and its life no higher. Every judgment sets the whole remap (intact clears it), except an intact one with no vital full over a code placement, which is not judged | `StructShapes.PlaceVitals`, `StructShapes.VitalLayout` |
| Buffs | a pointer list that ends in a lower-case id such as `herald_of_thunder` (no buff on the player: not judged) | `StructShapes.IsBuffList` |
| Buff definition's id | the definition row's field nearest its start that reads as such an id, found with the list; names read through the old field are read again | `OffsetHealer.JudgeBuffs` |
| Stat pairs (the list in the stat struct, a pair's size, key and value) | a value check: the `level` stat holds the level the Player component reads, every key small and distinct; the stats pointer is judged through what it finds | `StructShapes.FindStatLayout`, `OffsetHealer.JudgeStatEntries` |
| State machines' definitions (list +0x10, 0xC0 each; trial traps) | every state of up to four machines in the area reads a distinct name (an ASCII word); the reader's offsets are settable for a code rule | `StructShapes.FindStateLayout`, `StateMachine.StateListOffset` |
| Entries of a vector (the component name map, the inventory list) and an inventory's cell | inside the parent the search found: the entry's size (the smallest that fits, as any multiple fits too), then each field nearest where measured; a name map's indexes distinct, four names before a move; an inventory id list distinct with the main inventory's, its pointer not the base pointer 0x10 before the inventory; a cell's pointer leads to an item. Vectors of a struct whose entry changed are read one game entry at a time through the remap (`StructRemap` stride, `HostMemory.ReadStdVector`), and entities met read their component maps again | `EntityLayoutSearch`, `InventoryLayoutSearch` |
| Skills, cooldowns | 16-byte entries with a 0x50-byte vector (0x48 before 1.0) right after | `StructShapes.IsSkillList` |
| Stats | a pointer to key and value pairs with small keys, laid out as the stat pairs were found | `StructShapes.IsStatsPointer` |
| Camera | the game keeps the matrix twice, one copy after the other | `StructShapes.IsCameraMatrix` |
| Positions | a point inside the map that projects near the screen's middle (the camera follows the player); no such point while the measured field still holds a point of the map is not judged: the camera is elsewhere, and the field has not moved | `OffsetHealer.JudgePosition` |
| Game state's area and world pointers | the pointer whose target holds a world / a camera matrix | `OffsetHealer.LocateArea` |
| Game states, when their pattern fails or matches another function | a static in the image's writable data that points at an object beginning with a virtual table, with a run of state slots (at least 8 used; counted, 13 on 0.5.5f), each state beginning with a virtual table of its own, and a stack whose top is one of them, wherever in the object they are | `GameStatesSearch`, `GameStateLayout.IsStateObject` |
| Game state object: stack and state list (every attach) | 13 slots of (object, control block), the used ones distinct and heap-aligned, and a stack of 16-byte entries whose last is one of them. The measured list is kept while it fits; a moved one takes, of the list found and those a slot either side, the one with more states. A list a whole slot off reads as one too: both roles found the same number of slots off rename every state (`WholeShift`). Not found at attach (the game still starting): looked for again every 2 s, said lost after two minutes | `GameStateLayout.Locate`, `GameStates.JudgeLayout` |
| UI element base (`UiElementBaseOffset`: self, children, parent; position, modifier, scale; flags, scale index; size) | on the UI root, before any walk reads through them: its own address; children that are elements whose parent field points back at it; its size, the base resolution 2560 x 1600. The position group (the root at 0,0 with scale 1) and the flags group (the root visible with scale index 3, its descendants not all alike) have no such mark, so each takes the parent's or the size's shift, whichever fits. The plugin's readers of the struct (`UiElementReader`, `UiTreeReader`, `HostMemoryReader.TryRead`) go through the host's remap (`HostStructs`) | `UiElementLayoutSearch`, `OffsetHealer.JudgeUiElementBase` (called by `LayoutProbe.ProbeElementBase`) |
| Window cull (`GameCullSize` pattern) | a check only: a value that is no cull of this window (negative, half the width or more) reads 0 and is said lost. Nothing in memory gives it: 2560 x 1440 reads 0, so it is not the 16:10 base resolution's bar (that would be 128) | `GameWindowCull.Judge` |
| In-game and area-loading states (not by slot) | in play: the current state whose area pointer leads to an area with a local player (looked at on every state change, and once a second until found); loading: the state that was current while the in-game state's area pointer changed, twice the same (a wait after the load starts with the new area, a menu ends with the old one) | `GameStateRoles`, `GameStates.ApplyRoles` |
| The game menu and the other states' names | the menu: the state opened in play and closed back to it over the same area, twice. The rest from the roles found: a state inserted in the game's list moves every one after it, so a state after every role takes the last role's shift, one between two roles that agree takes theirs, the rest keep their slot (`[GameStates] states named by their roles`) | `GameStateRoles.Escape`, `GameStateRoles.Names` |
| Other components with a vector, map, owner or entity pointer | GameHelper's own verifier, run with no one at the keyboard (`OffsetHelperEngine.RunSweep`): a repair only when it is not ambiguous; a component with none of these (Chest, Shrine, Player, Positioned, Base, WorldItem, Animated, Charges, Stack, Targetable, TriggerableBlockage) reads intact on its header alone | `OffsetHealer.Verified` |

A struct that holds what it must is never touched. One that moved is read through `StructRemap<T>`: `TryReadMemory<T>`
checks a generic static (one null test on the hot path) and only moved structs pay for a rebuild, so no read site of the host
changes. The plugin reads through the host too: `HostMemoryReader` calls the host's public `HostMemory` (no reflection), so
its `TryRead<T>` is the host's `TryReadMemory<T>` and follows the remap (the area name row, `LocalInventories`,
`UiManagerLocator`, `UiTreeReader`); elements parsed from a block already read go through `HostStructs.Read<T>`, and a field
offset taken by hand through `HostStructs.Follow<T>` (an item's path in `InventoryReader`).
A pattern not found no longer stops the rest (`PatternFinder` threw, and a missing key in `Core` could take the other
coroutines of the event with it). No pattern is believed alone (`GameProcess.ScanStatics`, `PatternScan`): every match is
counted, in the image's code only, and a displacement that points outside the image is no answer. The state object's
place is proven by what it holds (`GameStateLayout.IsStateObject`): a state list and a stack that fit together, the object
and each state beginning with a virtual table inside the image, no two states sharing one, the current state among them.
While it is not proven, `GameProcess.ProveGameStates` tries the pattern's place again every 3 s; a place that is empty or
holds an object still being built is waited on for 30 s (the game is starting), and only then, or at once when the pattern
gave no place or one that holds no object, the image's writable data is searched for the static that does hold one. Two
different objects that pass are not chosen between, and the pattern's place is believed again if it comes to hold the
object. The cull takes the place both its patterns name, else the one that names a single place. The scan runs off the
frame thread.

Live on 0.5.5f, 2026-11-10, each with the game then closed from its own menu:

| Case | What happened |
|---|---|
| Mod started on a running game | `game states proven +0x45EE348` at attach |
| Mod started before the game | `not proven yet`, the pre-game states read as they came, `the place the pattern gave holds the state object` 6 s later, no search |
| Pattern broken on purpose (one byte), game running | `0 places`, `found by search at +0x45EE348 (1 place(s))` 3 s later, login read |
| Pattern broken, mod started before the game | first search found nothing, the second (6 s) the right static; nothing wrong was said |
| Pattern made to match the cull's reader instead | `not proven yet +0x45A4C00`, 30 s of patience (the cull holds 0), then found by search |

The first version of the proof asked only for the list and the stack, anywhere in the object. Started before the game, its
search took an allocator's table of free blocks for the state object 3 s after attach (`found by search at +0x45ED600 (4
place(s))`, a list "moved to +0x140" with 12 states) and the mod said "Cambiar contraseña" at the login screen. The virtual
tables, the patience and the refusal to choose between two objects are the answer to that; `HostSearchTests` keeps the shape.
A mod started before the game also never read the states when the static was still empty at attach: the object is now
read again every 2 s until it is there (`GameStates.JudgeLayout`), and once more when its place is proven. `WorldLayoutWatch` runs the sweep on a settled area, in the first three areas of a game
process (80-110 ms each); a field missing is said, and a new build read with nothing lost says "El juego se ha actualizado:
el mod lo ha encontrado todo" (`config/game-build.txt`).

**Two fields are judged apart from the sweep,** in `WorldLayoutWatch`, because they need live evidence a single look cannot give:

- `Actor.AnimationId` (`AnimationFieldSearch`): nothing in one reading says "animation", but the game keeps a base layer far from the
  animation that shows (0.5.5f: +0x380 and +0x8B0; +0x398 holds a second layer, 1088 when there is none). The two agree unless a layer
  plays on top: never apart for a run or a monk's blow, a third of the time while a crossbow shoots (`IdleLayerBaseStatic` under
  `PowerShotPiercing`; +0x8B0 shows the shot, which is the field the mod wants). A pair counts when both rest at zero, both take a row of
  the Animation table, they agree at least as often as not, they lie far apart and they take more than one value: 4100 readings of 25
  actors gave this one pair and no other, and so did the Mercenary. The one nearest the measured place is taken. It is read ten times a second until judged, normally in the first
  fight, and then not again. Confirming the measured place takes 20 readings and two ids; moving a field takes 200 and three, so a
  coincidence cannot move a healthy one. After some minutes of enemies acting (60000 readings) with no pair, a lone field that still
  behaves is kept, otherwise lost and said, and the search goes on so the next fight can repair it. Only enemies count for that: a
  player who only runs shows one id, and judged sooner it gave a false alarm half a second after arriving. Simulated: the constant set to +0x8A8 came back to +0x8B0 with `Run` and `Idle` read through it.
- `Positioned.Reaction` (`JudgeReaction`): judged with five monsters around, which say foe. The player is always a friend, so a player
  read as anything else means the field moved. Only then is it searched, as the first byte around it that says friend for the
  player and foe for four monsters in five, with three values at most (a byte of a pointer differs from monster to monster).
  The first, because a byte 0x1B after it reads the same on both (+0x1FB) and the nearest would take that one after a shift back.
  A crowd of minions cannot trigger it, as nothing but the player does. A wrong byte here would hide every enemy behind `IsFriendly`.
  Simulated: the constant set to +0x1E8 came back to +0x1E0 on arriving among monsters, 93 ms after the area loaded.

**Tooltips** (`UiSemantics.TooltipRoot`): the offset followed the element names' shift, but moved alone every item, skill and
passive would fall silent with nothing said. Until a tooltip has been read, the bytes around it are searched for a vector of 0x18-byte
entries whose first element has the owner as parent yet is not its child. Simulated: +0x118 came back to +0x120 on the first item focused.

**Why not only the verifier:** a simulated patch (compile-time offsets shifted by 8 and by -0x18, the same as the game moving
them) showed it spotting Life, Buffs and Actor but calling their repairs ambiguous, and not seeing Render at all: the player
projected to (-287, -3187) and it said intact. The shapes above recovered all five, in both directions, to the exact offsets.

**How it was tested:** real data first (upstream's stale 0.5.5e constants against 0.5.5f), then the simulations above, the
entity id and both game state pointers moved, and the `Game States` and `GameCullSize` patterns broken on purpose: each time
the world came back, with enemies, items and chests sounding (the cull does not touch the world: that one proved only that a
missing pattern stops nothing else).
 To repeat one: shift a `FieldOffset` in `GameOffsets`, rebuild
the host, read the log's "Struct sweep" line, then `git checkout -- GameOffsets`.

Host repairs are forgotten when the game closes (`OffsetHealer.Forget`), so a host kept open for the next game process judges it from scratch.

**Simulated 2026-11-08** (the searches added for the [audit](research/field-protection-audit.md)'s gaps; each constant shifted,
the host rebuilt with `--no-incremental` and restarted in the Act 2 town, then reverted):

| Search | Shifted | Outcome |
|---|---|---|
| Entity layout | details +8, path +0x18, components +0x18, lookup -0x18, map +8, all at once | no world, so the area check searched: all five back where measured before the first area read; friends, portal and waypoint sounded |
| Entity layout | details -8, path -8, components -8, lookup +8, map -0x18 | the same |
| Game states | stack +8, list -0x18, and `InGameState` swapped with `PreGameState` in the enum (a state inserted) | stack +0x10 and list +0x50 found at attach, the in-game state taken from slot 4 (`slot 5 -> 4`); "En juego", the sweep and the sounds as usual |
| UI focus, layer roots | focus, last focused, hovered +8; both UI roots +8 | roots back at attach; the focus back on the third move in the game menu (the first focus read the lagging slot) |
| UI focus, layer roots | the same -0x18 | the same |
| UI focus (review fix) | focus +8, the passive tree opened first and its free cursor moved over six nodes | nothing judged in the tree (the hovered slot changed, no follower); the game menu then moved it back (`UI focus moved from +0x750 to +0x748`) |
| Life (inside a vital) | total, current and regeneration +4, and `semantic-fields.txt` set to match (so the code is believed) | the code rules moved the six Life, Mana and ES fields at attach (`Code fields: … moved: LifeOffset.Health.Current +0x1E4 to +0x1E0 …`), the sweep `life moved from +0x30 to +0x2C`; the player read 513/513 |
| Life (inside a vital) | back-pointer -8, regeneration, total and current -4, catalog untouched (the code refused: not where its rules were made) | the sweep alone: `life moved from +0x28 to +0x24`, 513/513 |
| Inventories | player list +8, inventories -0x18, size and cells +8 | the sweep put them back (`inventories moved from +0x50 to +0x48`), the server data read its inventories again: main and cursor inventories watched; the inventory panel named its grid |
| Inventories | player list -0x18, inventories +8, size -0x18, cells -8 | the same |
| Ground items | not simulated: no item lies on the ground in town (dropping one there could lose it); unit test only | — |
| Co-op list, icon row, `is_dead` | `PlayerInfo` +8; icon row 0x28 in the plugin, the host and `code-fields.txt`; `is_dead` one past the table in the enum | `local player list ok` (the area search moved the player back, the list with it); `Code fields: … moved: MinimapIcon.Row +0x28 to +0x20` and the waypoint named by its icon in the `entities` dump (before the names were read again, none was); `Stat is_dead: the game says 2423, the host's enum 2424` |
| Co-op list, icon row | `PlayerInfo` -0x18; icon row 0x18 everywhere | the same |
| Terrain | `TileStructure` size 0x40 and 24 cells per tile | terrain found as before, tiles `moved from +0x40 to +0x38`, cells `from +0x18 to +0x17`; the wall radar sounded |
| Terrain | size 0x30 (fields packed) and 22 cells | the same, back to 0x38 and 23 |
| UI element base | self, children, parent +8; position group, flags group, size +0x18 | tree back +8, rects and flags +0x18 (the size's shift) before the first walk; the inventory read its items; `layout` all ok |
| UI element base | self, children, parent -8; position group, flags group, size -0x18 | the same |
| Game states | stack -8, list +8, `InGameState` swapped with `EscapeState` | the same (`slot 3 -> 4`). The loading state needs two area changes (left town is not allowed in these tests): unit test only |

**Simulated 2026-11-08, second pass** (the entry layouts, dat keys, state names and value checks; the host or plugin rebuilt and
restarted in the Act 2 town each time, then reverted; a field at the start of its struct can only be moved later):

| Search | Shifted | Outcome |
|---|---|---|
| Component name entry | name +8, index +8, entry 0x18 | `component name entry moved from +0x8 to +0x0` in the first sweep; friends, portal and waypoint sounded |
| Component name entry | name and index swapped (index 0, name 8) | the same |
| Component name entry | name +0x10, index +0x18, entry 0x28 | `moved from +0x10 to +0x0`; the same sounds |
| Inventory entry | id +8, pointers +8, entry 0x20 | `inventory entry moved from +0x8 to +0x0`, the main inventory watched at its own address; "Mano principal", "Segundo set de armas" named by their inventories |
| Inventory entry | pointer at 0, id at 8 | the same |
| Inventory entry | id +0x18, pointers +0x18, entry 0x30 | the same (`moved from +0x18`); the sweep took 312 ms that once |
| Inventory cell | item +8; item +0x18 | `inventory cell moved from +0x8 (+0x18) to +0x0`; the `flasks` command read the belt's three flasks |
| Dat keys | file +8 and name +8; file +8 and name -8; name +0x18 | `dat keys moved from +0x10 to +0x8` (and from +0x20) on the first key read; `cooldowns` named the skills ("Disparo con ballesta") |
| Passive node key | +8; +0x18 | `passive node key moved from +0x8 (+0x18) to +0x0` on the first node; the nodes read in full ("nodo pequeño, sin conexión, a 3 puntos…") |
| Map pin key | +8; -0x18 | `map pin key moved from +0x2D8 (+0x2B8) to +0x2D0` on the world map; the area's pins listed ("Santuario de huesos. Abismo") |
| Game states | a state inserted before `EscapeState` in the enum | at attach `in-game state moved from +0x5 to +0x4` and the states after it named one slot earlier; the menu said "Pantalla desconocida" twice, then `game menu state moved from +0x4 to +0x3` and "Menú del juego"; a trip to character selection logged `WaitingState`, `SelectCharacterState`, `LoadingState`, `AreaLoadingState` |
| Stat pairs | list +8; list -8 with the pair swapped; list +0x18 with a field added to the pair (0xC) | `stat entries moved from +0x100 (+0xF0, +0x110) to +0xF8`, `stats where measured`; `playerstats` read the 250 stats, `level` 22 |
| Buff id | +8; +0x18 | before the sweep the buff read as its description ("Si matas a un enemigo electrocutado…") or empty; then `buff names moved from +0x8 (+0x18) to +0x0` and `herald_of_thunder_79` |
| State machines | list +8 with the stride -8; both +0x18 | `state machine states moved from +0x18 (+0x28) to +0x10` |
| The shrine flag | not searched (see the [audit](research/field-protection-audit.md), section 2) | — |

**Gap pass 2026-11-08, simulated live the same afternoon** (results below the table; before that unit tests and the five archived builds only; the
[audit](research/field-protection-audit.md), section 2). Each is simulated as the passes above: shift the constant and, for a code
rule, the catalogs' value with it (so the code's reading is believed and differs), rebuild with `--no-incremental`, restart, then
revert. Dev commands go to `Plugins/Poe2Accessibility/debug/command.txt`.

| Search | Shift | Look for |
|---|---|---|
| Hovered pin (`ControlFields.ChangingAt`) | `GameLayout.WorldMap.HoveredPinOffset` 0x370 and `CurrentPinOffset` 0x350 (the canvas's fields moved +8) | on the world map, the cursor moved over three pins: `world map hovered pin moved from +0x370 to +0x378`, `mappin` names the pin, `layout` says `world map hovered pin ok (seen changing)` |
| Mod entries (code) | `GameLayout.ModArray.RowOffset` 0x30, `EntrySize` 0x48; the two `ModArray*` lines of `semantic-fields.txt` and the two `ModArrayStruct` lines of `code-fields.txt` to 0x30 and 0x48 | at attach `Code fields: … moved: ModArrayStruct.ModsPtr +0x30 to +0x28, ModArrayStruct.Size +0x48 to +0x40`; a magic monster's mods said with its name (outside town) |
| State machine list and stride (code) | `StateMachine.MeasuredStateListOffset` 0x18, `MeasuredStateStride` 0xC8 and their catalog lines | at attach `StateMachine.StateList +0x18 to +0x10`, `StateMachine.StateStride +0xC8 to +0xC0` before any machine is judged |
| WorldAreas name and town flag (code and dat) | `WorldAreaDatOffsets.NamePtr` 0x10 and `IsTown` 0x18, the catalog lines and `WorldAreaNameMeasured`, `WorldAreaIsTownMeasured` to match | `Code fields: … WorldAreaDatOffsets.NamePtr +0x10 to +0x8`; the town named on arrival, the lost hint quiet in town |
| Tile array (code) | `TerrainStruct.TileDetailsPtr` 0x30 and the `Terrain.TileDetails*` catalog lines | `TerrainStruct.TileDetailsPtr +0x30 to +0x28`; `tiles` and the place names as usual |
| Targeted byte (code) | `GameLayout.TargetableComponent.IsTargetedOffset` 0x6C and the two `IsTargeted` catalog lines | `Targetable.IsTargeted +0x6C to +0x6B`; the interaction target said near an NPC |
| Animated object (code) | `AnimatedOffsets.AnimatedObjectPtr` 0x348 and the `Animated.Object` catalog lines | `AnimatedOffsets.AnimatedObjectPtr +0x348 to +0x350`; `fight` and the dodge warnings as usual |
| Class and skill Ids (dat) | `GameLayout.PassiveTree.CharacterIdOffset` and `SkillSlot.EffectIdOffset` 0x8, `dat-columns.json` untouched | `Dat columns: Characters.Id moved from +0x8 to +0x0` (and `GrantedEffects.Id`); the passive tree finds the class's start, `skills` names the skills |
| WorldAreas Id (code and dat) | not simulable: a field at the start of its struct can only be moved later | — |

**Results (2026-11-08, 13:41-13:59, yarkey, dev host, all eight shifted in one build).** At attach `Code fields: 52 of 52 … moved:`
TileDetailsPtr, AnimatedObjectPtr, WorldAreas NamePtr and IsTown, IsTargeted, ModArray row and size, StateList and StateStride, each
"+shifted to +measured"; `Semantic fields: 80 of 80 … moved:` the same nine; `Dat columns: Characters.Id moved from +0x8 to +0x0` and
`GrantedEffects.Id`; `Layout: state machine states moved from +0x18 to +0x10`. Then, feature by feature: a magic Grelwood monster's
mods read ("de precisión"); the dodge reader's animated object, clock and clip events "where measured"; the town named on arrival and its
world-map pin said "Pueblo"; the interaction target said in town; `skills` named every skill. Two protections failed and were fixed,
then passed the same simulation:
- **Tile array:** the moved line came, but the area had been read a second before the check and kept the tile array from the
  compiled place: no tile in `tiles`, no tile landmark in the scanner. The area now reads its terrain again when the struct's remap
  changes (`cd9a64d`): 5227 tile lines and the place names.
- **Hovered pin:** with both pin fields moved the canvas was never recognised, so the hovered pin's search never ran and no pin was
  read (the names spoken came from the pins' own texts). The current pin's key is now looked for within the search's reach before
  the hovered pin is proved (`2aca1f2`): `world map hovered pin moved from +0x370 to +0x378`, `mappin` named G1_5, `layout` "ok".
- Not shown live: the passive tree's class start under the Characters.Id shift (the dat search put the column back where it reads
  unshifted, so the reading is the normal one).
- **A4** (no simulation: a live check, dev command `arearow`): the host's WorldData chain reaches no row in 0.5.5f
  (`[[WorldData+0x98]+0x98]` reads 0) while `[AreaInstance+0xA0]` holds G1_town: in town the area's corner was said and the lost hint
  and map hints were not held back. The town check now reads the town flag from the area row the loading state holds (`8c5bd17`).

Reverted afterwards: `git diff` showed no shifted constant or catalog line; the next attach said `52 of 52 … moved: none` and
`80 of 80 … moved: none`.



**Upstream:** the host is no longer a patched GameHelper2 clone (2026-11-08): its reader lives in `host/`, so an offset that
upstream learns is copied by hand into `host/GameOffsets` (upstream had no commit from 2026-09-14 on).

## Found again at runtime (plugin)
Each field is tried where it was measured first, so a build that did not move it behaves exactly as before; only
when it no longer holds what it must is it looked for nearby (`OffsetSearch`: outward, one 8-byte step either side,
nearest fit wins). Fields of one structure that move together follow an anchor. A field that fits nowhere nearby is then
looked for through its whole object ([below](#the-whole-object-when-nothing-is-near)).

| Anchor (how it is recognised) | Followers | Where |
|---|---|---|
| Control name: the root or a layer carries a known name (`root_control`, `HUD`, `map_overlay`, …) | font, manager pointer, tooltips | `LayoutProbe.ProbeNames` |
| Element's manager pointer, checked on its own once the names are found (2026-11-10): the root and the first of its children and theirs (16 at most, 3 at least) hold one pointer there, and the object it leads to is no element and holds their root in its first 0x1000 bytes. Tried where the name's shift puts it, then nearby, then through the element; with nothing to judge it on it stays with the name and nothing is said (log `Layout: element manager where measured` / `moved from …`) | — | `ElementFieldSearch.Manager`, `LayoutProbe.JudgeManagerField` |
| Label text: tagged text plus two equal stripped copies, on 5+ labels, all three moved alike; else each on its own ([below](#found-with-nobody-touching-it)) | text colour | `LayoutProbe.ProbeText` |
| Image texture: 5+ images reach an art key (`Art/…dds|`) through the pointer, far fewer through the next slot (the smaller image class's pointer sits one step before) | the smaller class's texture | `LayoutProbe.ProbeTextures` |
| UI manager root slot: holds the root of the elements that point at the manager (2 elements must agree before an unproven manager is trusted; the direct in-game slot is taken only as measured) | focus, last focused, hovered, pad state | `LayoutProbe.AdoptManager` |
| UI focus, on its own: while the player moves through a menu, the slot whose element, once left, turns up in a previous-focus slot: the one 8 after it takes it when the focus is cleared (a panel closing), or, at every move of the pad, any slot takes it while the hovered slot (0x18 after) takes the new element with the focus (1.0: focus +0x838, hovered +0x850, the element left +0xA70). Three moves judge it, and the measured slot keeps its place once it moved. Until then, while the measured slot has held no element of the manager, the likely slot is read from: the one that counted a move, else the one whose hovered slot holds the same element, so the first control is said in the first frame. The passive tree's free cursor fills the hovered slot alone and is never taken (the inventory grid moves its cursor, not its focus, so a button menu judges it) | last focused, hovered | `LayoutProbe.ObserveFocus` (pure `FocusSlotCheck`) |
| In-game layer roots (InGameState's mouse and gamepad UI roots): an element whose children carry two known layer names; neither slot holds one, the nearest slot that does gives both their shift, and such a slot counts only when its element's parents end at the root its own UI manager holds (2026-11-10: a container of a stale tree has the names too) | — | `LayoutProbe.ProbeLayerRoots` (pure `LayerSlots.LeadsBack`) |
| In-game layers by name (`HUD`, `map_overlay`, `death_screen`, `skill_bar`, `bind_management_display`) or shape (inventory: child `panels_parent`; chat: `textField` and `scrollbar` below) | the objective box (no name or shape) follows the nearest one found | `InGameFields` |
| Positioned cell: the one pair of integers in the first 0x800 bytes of the Positioned component that is, within a cell, the Render place of the most sampled entities and at least three in four of them (living or lifeless things, not corpses, which a blow throws cells away; 16 at most, in 3 cells at least; a body between two steps disagrees, as one of the player's wolves did on 2026-12-12); nothing is measured beforehand, so there is no place to try first. Found live on 0.5.5f at +0x444 from 16 entities of the Ardura caravan (2026-11-13; the world place lies at +0x490 as two floats); tried again every 2 s until found, again in a new game process | — (an entity the game does not draw has no place until it is found: a boss's cover is then not led to) | `EntityPlaces` (pure `PositionedGridSearch`), dev command `positioned` |
| Entity names: half of 30 monsters, characters and players read a name; settled only by a batch that reads, said lost once two different batches read none | — | `LayoutProbe.ProbeRenderNames` |
| Targetable in-play flag: set on what is always in play (players, waypoint, stash, checkpoint, living monsters) and, of an NPC's story variants (one Render name), on at most one; the nearest byte that fits when the measured one does not | targeted flag; the measured byte is used while unjudged, everything counts as in play once lost | `EntityFields` (pure `InPlayFlag`) |
| Targetable quest-state flag (five bytes after the in-play flag, GameHelper's `MeetsQuestState`): 0 on what the quest has not reached, which is then out of play — the Grelwood's rune seals (`TreeOfSoulsNailStake1-3`) before their step, a reforging bench, a relic locker; 1 on 823 other targetable entities of 47 dumps (2026-11-11) | moves with the in-play flag; believed only once everything surely in play reads 1 there, else nothing is left out by it (no warning) | `EntityCatalog.IsInPlay`, `EntityFields.QuestStateTrusted` (pure `InPlayFlag.QuestStateHolds`) |
| NPC quest marker: the NPC component's dat reference leads to the MiscAnimated row `NPCQuestMarker…` on some NPC (a town with no marker proves nothing; the self-test lists the row ids it sees) | — | `EntityFields.HasMarkerAt` |
| Control flag bits: interactive is on most controls with a click sound and on no plain label; text input on combo boxes and text fields and on no label (some buttons carry it too); navigable on what the in-game controller focus lands on, rarely on its container (grids left out); a bit is kept while half its carriers still have it | — | `FlagBits` (pure `BitSearch`) |
| The Trial of the Sekhemas' floor (`GameLayout.TrialFloor`, measured on one map of 0.5.5f): the links read must fit the map on screen (`TrialMap.Fits`: columns and rooms counted from its buttons); when they do not, the floor is found by shape (`TrialFloorLocator.Find`) and the lines the map draws are a second source (`TrialMapLines`). In the spoken report since 2026-11-12 as the part "trial map links" ("los caminos entre las salas del mapa de la Prueba"): a map that neither the floor nor the lines drawn give links for, still so five seconds after it first had none; the log says each step ("Trial floor: …") | what a run carries: the slot's vector whose every key names an effect of `trials.json` (`UiSemantics.FindTrialEffects`, tried again every 2 s) | `UiSemantics.TrialMap` |
| WorldAreas name, MapPins columns: dat columns of `dat-columns.json`, each told by an anchor row at the data step (`WorldAreas.Name`: G1_1, "The Riverbank") | — | `DatColumns` |
| A skill's stats at its gem's level (`GrantedEffectStatSetsPerLevel.AdditionalStats` +0x81 and `…AdditionalStatsValues` +0x2C, rows of 0xB9; `GameLayout.StatSetLevelRow`, read by `SkillStatSets`): the keys are the list of Stats keys that names `maximum_number_of_crossbow_heat_stacks`, the values the int list as long as the keys on all 41558 rows with Rapid Shot's 26 to 65 in the Heat's place (+0x91 is as long as two key lists together and fails on the rows with float stats). Compiled constants until 2026-11-12 | at run time the two lists must pair and the keys be of Stats.dat, or nothing is read and the report says so | `DatColumns` |
| Enabled flag bit: nothing tells it apart (a disabled control is rare), so it is only noticed lost: under 20% of the controls on two different pre-game screens (one screen, such as a login still connecting, says nothing); then every control counts as enabled, until a screen shows the bit working | — | `FlagBits.EnabledTrusted` (pure `EnabledBitCheck`) |
| Pad state: sticks within ±1, triggers within 0..1, else no input (no phantom L3 gestures) | — | `GamepadReader` |
| Pad buttons: the left trigger is reported both as a pressure and as a button bit; the bit set in nearly every frame it is down alone and in nearly none with both up gives how far all the buttons moved | every button | `PadButtonCheck` |
| Passive tree graph: the tree state holds the graph file (named `Metadata/PassiveSkillGraph.psg`); its content an edge list whose sampled edges join node records; the state's allocated list holds graph ids of those records, at most one in ten unknown (a class override node), and is moved only onto a list of three or more ids all known when under one in ten of its own is (gathered off the frame thread; said lost on the second such reading) | links, allocations | `PassiveTreeFields` (pure `AllocatedListCheck`) |
| Passive node record's own edge vectors (+0x38 the edges ending at it, +0x50 those starting at it; the stick step's order): judged once per game process, off the frame thread, against the graph file's edge list, which says how many of each a record has. On 64 records (8 with edges of the kind at least) nine in ten must hold a vector of that many edges whose first names the record at the right end; each vector nearest where measured within the record's first 0x100 bytes. Log `Layout: passive node links where measured` / `moved from …`; when nothing fits, a log line only (`Passive node links: … fit nowhere`): the reader's own check then takes the order from the file's list, so nothing read is wrong | the stick's link order | `RecordEdgesSearch`, `PassiveTreeFields.JudgeRecordEdges` |
| Skill level key (ActiveSkillDetails +0x58, placed by the code at attach): on the skills the player lists, read where it stands; while none has read there, a key into GrantedEffectsPerLevel nearest it (then anywhere in the first 0x200 bytes), taken once two skills agree; every reader of the offset follows (log `Layout: skill level key …`). +0x58 is still tried first and a skill that reads there takes it back: at an area's load on 2026-12-03 two skills held only their supports' keys (+0x1F0), which were taken, and the player's skill list and every monster skill id were lost until the game closed. A place the code already moved is left to the code | skill names, cooldown names, Parry and cull skills, monster skill ids (attack names, per-skill verdicts) | `SkillLevelKey` (`DatKeySite`) |
| Skill ids, a check only: a cooldown entry's skill id (+0x3C) and the id in a skill's details (+0x40) have the code as their only source, each alone; some entry must name one of the actor's skills. One match proves both (log `Layout: skill ids where measured`); none in 20 readings with ids on both sides, in each of two areas, is said as the cooldowns ("cuándo están listas tus habilidades"), log `Layout: skill ids NOT FOUND`. Which of the two moved cannot be told, so nothing is moved | — | `IdLinkCheck`, `SkillCooldownWatch.JudgeIds` |
| Tile grid (GameHelper's `TileDetailsPtr`, read raw): record size = the grid's bytes over its sub-tiles; the file pointer and path where half the sub-tiles name a `.tdt`; the three id bytes where neighbours from one file differ by one step (90% in the Act 1 town) and selectors stay 0..7; searched on every grid, and a layout the search finds wins (the reading's own check looks at the paths and selectors only) | place names, props | `TileGridSearch` (pure), `PlaceNarrator` |
| Item base name (GameHelper's `BaseOffsets`, no static check): a normal or magic item's tooltip title holds it (each item counted once, case ignored; ground labels do not count); two titles in a row that miss start a search of the row pointer and the name nearby, taken once a second title agrees; none anywhere: titles are used instead | — | `BaseNameField` (pure), `InventoryReader` |
| Local player list: entry 0 is GameHelper's player and there are at most two (else no player 2, the partner radar stays silent); read beside the local player field the area search found, so it moves with it (`layout`: "local player list ok") | — | `LocalPlayers` (pure `LocalPlayerList`) |
| Minimap icon row (the host's icon names, which classify NPCs and exits): the code catalog's `layout:MinimapIconComponentRow` moves the host's `MinimapIcon.RowOffset` with the plugin's, and names read before it moved are read again | — | `MinimapIcon.RowOffset` |
| Player 2's focus, hover and pad state: player 1's UI manager fields plus `PlayerStride` (0x240); they move with player 1's (`LayoutProbe`), and the pad is read only while it is plausible | — | `FocusTracker.Seat`, `GamepadReader` |
| Player 2's server inventories: ServerData's player list (+0x48) has a second entry with an inventory list (+0x320); unreadable or missing, player 2 has no pick-up, hand or flask news | — | `LocalInventories` |
| Player 2's skill bar: player 1's located field plus `PartnerSkillBarShift`, named `skill_bar` and another element than player 1's | — | `InGameFields.PartnerSkillBar` |
| Skill bar slots: the class found twice in each of the twelve frames, alone (children 1..12) or in co-op (nested in the first child) | — | `UiSemantics.SlotElements` |
| Area row of the loading state: points at a world-area row with a name and an id shaped like `G1_1` (searched only in game, when it must hold the area) | — | `GameStateService.AreaRowOffset` |
| Dat keys (row, then the file at +0x8 whose name sits at +0x8): before any key has read, a key that does not read is searched once a second for the file pointer and the name nearest where measured that name the table the caller expects; that layout reads the key, and every key once a key of a second table reads through it | — | `DatKey`, pure `DatKeySearch` |
| A struct's dat key (a passive node record's PassiveSkills key at +0, a map pin element's MapPins key at +0x2D0): a key into the table nearest where measured, taken once two structs agree. The canvas's hovered pin is judged as a control field (below): the canvas holds two keys into MapPins (the hovered and the current pin) and a table name cannot tell them apart | — | `DatKeySite` |

### The whole object, when nothing is near
Added 2026-11-10 (unit tests only, `RobustnessTests.Wide`: no build has moved a field this far yet). Near where a field was
measured the nearest fit is the likeliest; far from it no place is likelier than another, so a search of the whole object
(`OffsetSearch.Only`) takes a place only when two facts agree there and no other place holds another answer. Two places with
the same content (two slots of one pointer) are one answer, the nearest. A healthy field never reaches it: each runs only
after the near search failed, a few times per game process or behind a timer, since it reads whole objects on the frame thread.

| Field | Object searched | Proof far from where measured | Where |
|---|---|---|---|
| Control name (font, manager and tooltips follow) | each of the root, its children and theirs, up to `Element.ProbeBytes` (0x800); in game only, as the two below | two elements carry two different known names there; near, one name is enough | `ElementFieldSearch.Name`, `LayoutProbe.WideName` (3 tries) |
| Label texts (tagged, text, copy; the colour follows) | 400 labels, 0x800 each; the three fields at one shift, from the tagged text at the element's start to the copy at its end | as near: five labels read a tagged text and a text equal to its copy; one shift only | `ElementFieldSearch.TextShift`, `LayoutProbe.WideTextShift` (3 tries) |
| Image texture (the smaller class follows) | 150 images, 0x800 each | as near: five images reach an art key through the pointer and under half as many through the next slot; one place only | `ElementFieldSearch.Texture`, `LayoutProbe.WideTexture` (3 tries) |
| Control subclass groups (`ControlFields.Shift`: slider, combo box, inventory, tabs, skill slots, passive canvas and node, class selector, hint, title, options section) | the control, 0x800 from its start, after three misses nearby; every 30 s at most | the group's own check fits at one place of the control, and at the same place on a second control (until then it is only noted, never read) | `ControlFields.Shift` |
| In-game layers with a name or shape | the layer container, 0x2000 | the tree shows a child of the container (its child's child for the skill bar and the bind screen) that carries the name or shape, and one slot of the container holds its address; slots of two such elements are not chosen between (player 2's skill bar) | `LayerSlots`, `InGameFields.LocateFar` |
| Passive tree: graph file | the tree state, 0x800; every 10 s at most (the canvas's search asks every candidate state) | named `Metadata/PassiveSkillGraph.psg` and leading to an edge list; near, the name is enough | `PassiveGraphSearch.File` |
| Passive tree: content pointer and edge list | the file's first 0x200 bytes, the content's first 0x400 | as near (sampled edges reach node records, some join two, half the drawn groups or more), and every pair that fits leads to the same list | `PassiveGraphSearch.Edges` |
| Passive tree: allocated list | the tree state, 0x800 | three or more ids, each once, all nodes of the graph, and no second such list; tried first as far from where measured as the graph file moved (the state's fields move together) | `PassiveGraphSearch.Allocated` |
| A struct's dat key (passive node record, map pin element) | twice as far as it was measured, 0x200 at least; every 10 s at most | a key whose file names the table, every key found leading to one row, and a second struct agreeing (as near) | `DatKeySearch.SiteWide`, `DatKeySite` |
| Heavy stun record | each Actor, 0x1000; every 5 s at most | four in five of five or more monsters share the head {5, 8.0, 0} with a threshold at exactly one place | `PoiseSearch.AgreedOnly`, `WorldLayoutWatch.PoiseFar` |

Not widened, and why: entity names (one fact only: a text with a letter on half the entities; any other string of the Render
component would pass far away); the fields found by watching them change (check box, selectable list, map depth, hovered
pin: far from the measured place other bytes change too, timers and animations); the UI manager's root slot and the in-game
layer roots (already searched through 0x1000 of their object).

### Control subclasses
Their fields sit after the base control, so when it grows they all move as far as the label text did
(`LayoutProbe.TextShift`); that is where each is tried first.

| Group (judged on a live control of that kind) | Fields | Where |
|---|---|---|
| Combo box: the selected entry reads as text and, while closed, the highlight rests on it (the entries vector has a copy right after it, so the entries alone fit at +0x18 too) | selected, highlight, open flag, both vectors | `UiElementReader.ComboBoxFits` |
| Slider: value within min..max, both within ±1,000,000, value above the minimum (a slider at its minimum fits beside zeros almost anywhere, so it proves nothing) | value, max, min | `UiElementReader.ReadSliderState` |
| Inventory: the cursor cell holds an item element whose entity is under `Metadata/Items` (an empty cell proves nothing) | grid cell size, hovered item, cell, server inventory; item element's entity | `InventoryReader.TryReadGrid` |
| Tabs: exactly one tab of a bar (two or more siblings with the tab click sound) has its byte set, the others 0 | tab selected | `UiSemantics.TabSelectedOffset` |
| Skill bar: the 24 slot elements hold distinct binding indices 0..23 | binding index | `UiSemantics.BindingOffset` |
| Skill slot icon: its skill details lead to a GrantedEffectsPerLevel row (an empty slot proves nothing) | skill details | `UiSemantics.SkillDetailsShift` |
| Passive tree canvas: its state object holds `Metadata/PassiveSkillGraph.psg` | canvas state | `UiSemantics.TreeState` |
| Passive node (a child of a group of that canvas): its record leads to a PassiveSkills row | node record | `UiSemantics.NodeRecord` |
| Class selector: its index and the class id beside it name the same class of the first row (`ClassSelector.FirstRowClassIds`; a variant highlighted proves nothing) | index, class id | `UiSemantics.SelectorAgrees` |
| Panel title (only under `panels_parent`): an ancestor of the panel reads a title there | title | `UiSemantics.TitleAt` |
| Character creation's Continue: nothing fixed to judge it by, so it follows the text; a wrong byte only adds or loses "Name too short" | grey byte | `UiSemantics.ContinueGrey` |
| Text field hint: reads as words other than the field's font face (the field holds its font 0x50 before the hint) | hint | `UiSemantics.Placeholder` |
| Options section (weak): on a focused options row, the section two levels above its list has the active byte set and the row's index after it | active, highlighted row | `UiElementReader.IsSectionRow` |
| Check box, selectable list, quest map depth, the world map's hovered pin: nothing static, so judged the way they were measured, by watching them change: the shift whose value changes as the player toggles or moves is the field; another shift that changes twice while the expected one stays put takes its place (for the pin, of the canvas's keys into MapPins the one that changes from pin to pin as the cursor moves; the current area's stays put) | state, selected index, hovered pin | `ControlFields.Changing`, `ChangingAt` (pure `ChangingField`) |

A shift other than the expected one is trusted once two controls agree on it (`ControlFields`); weak groups (tabs, panel
titles, options sections) need a second control even where measured, and a control that fitted nowhere is tried again later. Only combo
boxes and the area row are said when lost: a grid is recognised by reading it and a slider at its minimum proves
nothing, so their misses are only logged.

The child order of the in-game layer container changes between sessions: layers are never found by index.

Outcomes are logged once each ("Layout: HUD where measured", "moved from +0x558 to +0x560", "NOT FOUND"); parts not
found are said once together ("Aviso de compatibilidad: no encuentro el chat y la barra de habilidades…"). A new game
process (`OnAttachedChanged`) logs the game exe's size and time and checks everything again.

**Dev commands after a patch:** `structs` runs the sweep and logs it ("Struct sweep: 24 intact, 0 moved, 0 lost, 9 not
judged"; those have no field that can be checked, or nothing live to judge it on, such as a ground item in town; the eight
`invariant: …` lines count over areas and say "not judged" until five entities were read). A part the sweep finds lost is
only said on the second sweep in a row that finds it so: run `structs` twice. `sounds` logs what really played since last asked ("output peak 0,950;
started: enemy 128, boss 42, dodge 5…; beds heard: waypoint"): the oracle for audio, since a log of speech says nothing of it.

**Self-test:** dev command `layout` (write it to `Plugins/Poe2Accessibility/debug/command.txt`) starts every search
`LayoutProbe.SelfTestShift` (0x18) off target and logs whether it comes back ("element names ok; … UI manager
FAIL (found 0x…)"). For the area row and the control groups judged so far it lists every other offset within reach
that also fits ("combo boxes FAIL (also fits at +0x18)"); any of them could be taken for the true one after an update.
Parts with a judgment of their own report it ("in-play flag ok", "quest marker ok", "interactive flag ok (also fits
0x12: …)", "pad buttons ok (shift 0)", "passive tree graph ok; links ok; allocations ok", "tile grid ok (990 of 990
sub-tiles name a tile; …; a search finds it too)", "item base names ok", "selectable lists ok (seen changing)"), or
"not judged yet" with what they need. Run it on each new build of the plugin at login, at character creation (class
selector, name field), in town (an NPC with a quest marker), in the options, the inventory (a tooltip), the passive
tree, and with the left trigger pressed alone (2026-10-25: all ok, every part judged live).

### Found with nobody touching it
Added on 2026-12-11 after a drill: the mod with every number of 0.5.5h on the 1.0 game read button names instead of their words,
every box "desmarcado", no tooltip, and no control until the fourth move, all in silence. Three searches that ask for no measured
place and no move of the player, checked by the same drill (login and options read whole from the first frame):

- **The label's three texts** (`LabelFieldSearch.Texts`): a label says its own text at exactly three places. The three that six
  different texts agree on are theirs (the fonts repeat too, but there are three of them); a label with markup repeats it at two
  only, and so names the place of the tagged text. 1.0 had moved the tagged text alone, which no one shift brings back. Works at
  login too, where 150 childless elements or more are evidence enough to say the texts lost.
- **The label's colour** (`LabelFieldSearch.Color`): the one place where nearly every label holds an opaque colour and they show
  the most different ones (1.0: 18 colours at +0x838; next, 5 values that are no colour).
- **The tick of a check box** (`CrowdFlag`): forty controls or more of the box's class (the same virtual table) around it; at the tick's place
  all hold 0 or 1 and a fair part of them each (1.0's options: 62 and 41 of 103 at +0x612; next, 8 and 95). Where there is no
  crowd, the box seen changing still settles it.

**What the searches remember.** What they found moved is kept in `config/layout-memory.txt` for that build of the game and of the
mod (`LayoutMemory`), and is where the next start reads from; every check still runs. Either one's update makes it stale.

**Tooltips gone silent are said** (`UiSemantics.NoteTooltipSilence`): twenty controls that hold tooltip entries none of which
reads, or option boxes with none, before any tooltip is read in the session.

**A menu that says nothing is noticed** (`MuteMenu`), whatever broke it: six directions in a row, opposite ones among them, in a
menu where none focused a control and none was followed by speech. The log keeps it (`Mute menu:`), and when no control was read yet
in that game process the menus are said lost and the interface is written to `debug/ui-tree-…`.

### The Atlas's nodes and the leagues' session
Added 2026-11-27, after an audit found them the only readings of the month that a moved field would have made wrong or
silent with nothing said ([audit](research/robustness-audit-2026-11-27.md)).

- **An Atlas node's three dat keys** (EndgameMaps, WorldAreas, EndgameMapAtlas) are `DatKeySite`s (`AtlasNodeFields`): each is
  looked for by the table it names, on the nodes of a scan, and taken once two nodes agree. On an element not yet known to
  be a node they are read where they are, with no search and nothing learnt (`DatKeySite.RowAt`): map_control's selected
  field is another thing on the act maps, and a search would take that thing's keys for a node's.
- **Its grid and status** sit right after the keys and have nothing to be told by. They are read where the game's code puts
  them (`AtlasNode.Grid`, `AtlasNode.Status` in the code catalog), else as far from where measured as the keys moved
  (`DatKeySearch.SharedMove`: the one move shared by the keys that nodes proved, `DatKeySite.ProvedMove`; nothing while none
  is proved or when two differ), never both. Three builds of
  September to November hold all five fields 0x10 before, which is the move this follows. `AtlasState.Plausible` then
  judges every scan (log `Atlas scan: 542 nodes, 368 catalogued, status bits 0:362 1:4 2:0 3:2, 368 cells in range`), and
  two scans that read wrong say "los nodos del Atlas".
- **The selected node** on map_control is a `ControlGroup`. It is read where it is known to be (one read, `SelectedNodeOf`),
  and the field is proved by its own reading once the node it names changes on the same control (`ControlFields.Proved`).
  Only while that reads no node is the control looked over (`ChangingField`: of its pointers to a node, the one that changes
  as the cursor moves; a pointer counts when the element sits where a node does, a child of a child of map_control, and its
  key is found again): at most twice a second, and ever more seldom, down to once in eight seconds, while nothing there may
  be a node, which is every act's map. Another map_control is looked over at once.
- **The rulesets' session** (`RulesetReader`): when no pointer of the area or the game state leads to an object that holds
  the area where a session did, each is tried as a session whose fields moved (`RulesetSessionSearch`): the area's pointer
  within 0x400 of where it was, and an array near where the rulesets' was that holds, at some row, a ruleset pointing back
  to it with that row's number in it. The three places are then read from there (`Layout: rulesets moved …`). A ruleset is
  believed only when it holds its row's number (an int32 the base constructor stores; found again within 0x20 when all the
  area's rulesets agree on another place). Every area has a session (43 of 43 in a day's log, each with
  AncestralOmenRules at least): none found in two areas, or rulesets that cannot be told apart, is said ("los datos en
  vivo de los encuentros de liga"). The Trial's bar is a float of the session with nothing of its own to be told by: the
  game's code places it (`Rulesets.TrialProgress`), and only where it still sits at its compiled place does it follow the
  area and the array when both moved alike, never both.
- **A value no struct can hold** is refused: a line of the catalog or of `config/layout-overrides.txt` that reads a place
  before its struct is logged (`Code fields: … NOT applied`) and the compiled value kept; a stride of nothing reads as no
  vector.

Live 2026-11-28 (kehgan, 0.5.5h; El refugio del zigurat and its Atlas, Villafrey, Marca del rey, the hideout): `Exe names: 102
of 102`, `Code fields: 85 of 85 … moved: none`, `Layout: rulesets where measured` and a session at each of ten arrivals in
six areas (`RitualRules, AncestralOmenRules` in Villafrey; `SailAwayRules, WobblePointRules, AncestralOmenRules` in Marca del
rey); on the Atlas `Atlas node map key`, `area key`, `atlas key` and `Atlas nodes
where measured` at the first scan, `Atlas selected node where measured` at the first hop, the landings as before
("Desaguadero. Bloqueado…", "Foso. Accesible…", "Oasis. Completado…"). With the mod started anew and the teleport map
opened first, 35 s on it among its places: no slow tick, nothing said of the Atlas; the Atlas after it proved its field the
same way. No error or warning in the log. No search has run on a real move: the pure parts have unit tests.

### When a part is said lost
Reviewed 2026-11-10: every place that says a part lost (`CompatibilityReport.Missing`) was asked whether a healthy game can
reach it (a screen without the evidence, a load in progress, a first frame, one bad read). Each now needs proof that holds;
a part found again before it is said is not said (`CompatibilityReport.Note`, 3 s).

| Part | What it takes to be said lost | Where |
|---|---|---|
| `element names`, `element texts`, `image textures` | in game only, two looks ten seconds apart or more (the locator probes once per state, so the probe looks again by itself while in play: `LayoutProbe.LookAgain`); before, the first look said it, on the first frame in game | `LayoutProbe.Missed` |
| `in-game layer roots` | three such looks | `LayoutProbe.ProbeLayerRoots` |
| `entity names` | two different batches of fifteen entities or more read no name | `LayoutProbe.ProbeRenderNames` |
| `interactive flag`, `text input flag` | no bit fits on two different pre-game screens (a screen is told by its controls); until then judged again on the next screen | `FlagBits.Judge` |
| `navigable flag` | no bit fits on two rounds of twelve focus targets, no element counted twice | `FlagBits.SampleFocus` |
| `enabled flag` | two screens under 20%; given back by any screen that shows it | `EnabledBitCheck` |
| `combo boxes` | three misses on at least two different dropdowns (one empty or half-built list is no layout), and no place found in the whole control | `ControlFields.Shift` |
| in-game layers (`HUD`, `map overlay`, `death screen`, `inventory panel`, `chat`, `skill bar`) | three misses in a row with the element shown by the tree and no slot of the container holding it; with no such element under the container (it may only not exist yet), three misses in a row in each of two areas. The objective box, which has no mark, takes the second rule | `InGameFields.Find` |
| `local player`, `entity lists`, `terrain` (no world) | in play, no world for 8 s, then two looks 3 s apart with no area found by the search either | `WorldLayoutWatch.Tick` |
| `area level` | never seen, in two areas | `WorldLayoutWatch.Report` |
| struct parts of the sweep (`life`, `skills`, `stats`, `buffs`, `ground items`, `inventories`, `camera`, `positions`, the entity layout, the verifier's components) | lost in two sweeps in a row: a part lost once is swept again 3 s later in the same area (twice at most), or in the next area, before it is said (log `Struct …: lost in this sweep (…); swept again before it is said`) | `SecondLook`, `WorldLayoutWatch.Sweep` |
| `reaction` | five readings in a row (ten a second) with the player read as no friend and no byte that fits | `WorldLayoutWatch.JudgeReaction` |
| `poise`, `walkable` | two areas; two windows of thirty cells (2026-11-10, first pass) | `WorldLayoutWatch` |
| `cooldowns` | entries that exist and none reads, 20 readings in each of two areas; or no entry naming a listed skill, the same (`IdLinkCheck`) | `SkillCooldownWatch` |
| the dodge fields (`AttackFieldCheck`) | two batches of readings, each counted from nothing, at or under one in five kept | `AttackFieldCheck.Observe` |
| `pad buttons` | two judgments of the left trigger (twenty frames down and twenty up each) find no bit | `Poe2AccessibilityCore.CheckPadButtons` |
| `passive tree links` | three searches ten seconds apart, and no `passive-tree.json` to read the links from (with it the miss is logged and the tree reads on) | `PassiveTreeFields.Edges` |
| `passive tree allocations` | two readings ten seconds apart of a list with under one known id in ten, and no other list | `PassiveTreeFields.JudgeAllocated` |
| `passive attribute choices` | two readings ten seconds apart of a list with an entry that names no node of the tree or no variant row, there and as far on as the allocated list moved (a list read while empty, or with no `variants` in `passive-tree.json`, judges nothing) | `PassiveTreeFields.Choices` |
| `passive tree catalog` | over a tenth of the nodes drawn (64 at least) have an Id the catalog lacks, or over a tenth of the nodes' links compared differ from the graph in memory (the graph's then stand for the whole tree) | `PassiveTreeFields.NoteCoverage`, `NoteLinks` |
| `passive tree graph file` | a hovered passive node, its canvas of ten groups or more, and no state naming a graph file under `Metadata/PassiveSkillGraph`: three readings ten seconds apart | `PassiveTreeFields.NoteNoGraph` |
| `passive tree start` | the tree open, the character readable, no start node found for the class: three readings a second apart (not on an ascendancy's own tree or a class's preview) | `PassiveTreeFields.NoteOwnStart` |
| `item base names` | six different items' titles in a row hold no name anywhere (unchanged) | `BaseNameField` |
| `code fields` (from the file catalogs) | the rows in memory differ from `passive-tree.json` on most of the first 64 nodes read both ways; the game's read of the skill names differs from `gems.json` on most of the player's skills (three at least) in two readings running, 2 s apart; a dat column read at a compiled offset nothing judged (said when the catalogs load and at each new game process, no longer on the first key read) | `PassiveTreeFields.NoteNode`, `PlayerSkills.JudgeNames`, `DatColumns.Report` |
| `stats` (the key rule) | the `level` stat's key (Stats row 0 plus one) reads something else than the Player component's level in two readings 3 s apart, among eight stats or more; a level 1 character lists no `level` stat (live 2026-11-11: 74 stats, strength 15 at key 563; at level 2 the key reads 2), so it is judged from the first reading that has one; the sweep's "stats intact" does not take it back | `StatKeyCheck`, `WorldLayoutWatch.JudgeStatKeys` |
| `code fields` | a field neither the signatures nor the rules read, unless nothing of the mod reads it (Transitionable state, the status effect times, the tile height) or a live judgment finds it or says it lost by itself (`CodeFieldCatalog.Heard`: the area's and entity's fields, the vitals, positions, friend and foe, the animation, the skills and stats pointers, the terrain's four, the stun record, the in-play flag, the dodge's animated object, the monster mod lists); a live invariant that fails | `TakeCodeFields`, `WorldLayoutWatch.NoteInvariant` |
| `effect names`, `game data` | read from files once per game process, whole: nothing transient to guard (unchanged) | `CheckGameNews` |

## Regenerated at start-up (packaged builds)
`GameDataSetup` stamps the install (`app/GameData/game-version.txt`: size and time of `Bundles2/_.index.bin` and of the
exe, `fmod.dll` product version, each step's version) and, when the install changed, rebuilds every catalog made from
the game's files and the sounds from the player's own install (about 35 s, each step independent, old files kept on
failure); a mod update reruns only the steps whose version it raised (`tools/README.md`). The FMOD header version is read from `fmod.dll` (`SoundExtractor`).

`object-sounds` follows the game's own link from an object to its sound (Chests row, `.ao`, FMOD event), so an object a patch
adds has its sound with nobody extending the word list in `Breakables`. If the render fails the objects fall back on the
common break and the other sounds are safe, because it is a separate process. The AOFiles column at +0x15 is read by
offset: a patch moving it leaves the list empty, which costs these sounds and nothing else.

`game-ids` (`GameIdExtractor`) writes the game's numbers for what the mod knows by name, because GameHelper's enums were
generated long ago and a row inserted in a table shifts every name after it. In 0.5.5f the Animation table has four rows the enum
lacks (584, 599, 904, 1087): 500 of its 1084 names were wrong, and every animation the dodge warning sorted by name after row 583
was sorted by another's (Faridun Olroth's `MoltenSlam` read as calm, as did Doryani's beam). Stats moved the same way: Rage read the
stat next to it (`current_rage` is 6996, the enum says 6995). Names now come from the table (`AnimationNames`, `GameIds`), and the
enum only stands in with no catalog. A stat's key is its row plus one, read live: key 1 is `level`, 22270 is
`total_socketed_red_skill_support_gems` with 2, where the enum says a freeze multiplier. Only the stats the mod reads are listed;
the host's dormant-monster check takes `is_dead` from the same list (`Entity.DeadStat`, set by the plugin; 2423 in 0.5.5f, as the enum). The host's
GameStats enum is made from the same table by `game-stats` since 2026-12-14 (1.0, 30,149 rows), so the number it stands in with is
right too, and a unit test fails while the enum and `game-ids.txt` disagree.

`game-keys` (`GameKeyExtractor`) lists the Ids of the tables a player meets and the `.ui` screens. At start the plugin compares it
with the list it saw last (`config/game-keys-known.txt`, `GameNews`): what a patch added is logged, written to
`config/game-news.txt` with what the mod makes of each new buff, and, on the development host only (a plugin run from a
build's `bin/` beside its project file, `GameNews.IsBuildOutput`; the owner, 2026-12-07), said once in play ("Novedades de esta actualización del juego:
efectos 9, zonas 23. La lista está en el archivo game-news.txt"). This is what the mod cannot know by itself: a new buff passes
in silence if no rule names it, a new screen needs a look. For whoever keeps the mod the same list is in git: the diff of
`catalog/game-keys.txt` is the patch. The first run has nothing to compare with and says nothing.

`attack-reach` (`AttackReachExtractor`) lists, per monster `.ao` clip (parents followed, a child's clip replacing its parent's), the farthest reach of its Melee damage patterns and the distance of its `contact` event, as `path|clip=reach/impact`.
`action-types` (`ActionTypeExtractor`) lists the Id of every ActionTypes row (row size guarded at 0xE); a separate step because a step makes one file.
`telegraph-skills` and `telegraph-effects` (`TelegraphExtractor`, docs/research/attack-telegraphs.md) write the danger area of each skill some monster grants (by GrantedEffects id) and the effect `.ao` files they play (by path); two steps over the same tables, because a step makes one file.

A regenerated catalog under half the size of the old one is refused and the old one kept (`GameDataStamp.Collapsed`): a column that
moved with the row size unchanged reads few rows and exits with no error. A step that fails leaves its name in
`catalog/game-data-failed.txt`, and the plugin says it ("parte de los datos del juego tras su actualización"), which until now
stayed in the launcher's log.

`dat-columns` (`DatColumnExtractor`) finds the dat columns names are read from: a display name is the first string column
whose text differs between the English table and its Spanish copy (a string column holds the offset of a string's first
character in 80% of rows; the name differs in a quarter of the rows that have one). In a datc64 a string is 8 bytes, as
wide as the pointer in memory, so the file's column offset is the row offset the plugin reads (0.5.5e: Mods.Name 0x62,
PassiveSkills.Name 0x32, ActiveSkills.DisplayedName 0x8, all as measured live). The plugin applies the file at start
(`DatColumns`, logged "where measured" / "moved from … to …").

Flags and keys are found by what they hold (`DatContentColumns`), each on its own, so a column added between them is
followed too: a flag column is the 0/1 column set on the most rows whose Id carries its word (`keystone`, `notable`,
`mastery`, `jewel`; those rows at least a quarter of its set rows), the graph id the u16 column distinct on every row,
the class list the only key list into Characters, the per-level effect key the key column reaching nearly every
GrantedEffects row, and the ActiveSkills key the one whose target Ids appear inside the effect Ids (0.5.5e: 1160 rows,
the next column 41). A PassiveSkills column a launcher did not write follows the name's shift. The Ids the plugin reads
(Characters, GrantedEffects, WorldAreas; 2026-11-08) are the string column nearest +0 that has no blank and is distinct on
every row, a class's under `Metadata/Characters/` (`DatColumnSearch.IsIdColumn`): the plugin reads the first two there and
the host's `WorldAreaDatOffsets.IdPtr` follows the third.

## Static data from the game's files
Added 2026-11-10 (unit tests and the shipped catalogs only: the game was not run). What a thing is does not change while
the game runs and sits in the game's files, so it is read from a catalog made from them at start-up, by an Id, and the row
offsets in memory become the second source ([candidates, rules and findings](research/file-catalogs.md)). What the game
computes or changes in play is never taken from a file.

| Reading | Order | Cross-check |
|---|---|---|
| Passive node: name, kind, graph id, class start | files by the row's Id (row +0), then the row's columns (a node the files lack, the row a class sees in another's place) | the first 64 nodes read both ways (`CatalogCrossCheck`); log `Passive tree catalog: … agree on 64 nodes` / `DISAGREE on N of 64 nodes` |
| Passive links | files, then the graph's edge list (alone without the catalog; always for a node the files lack, a start's root record and the stick's order) | every record's link set when the tree is read; log `Passive tree catalog: the game files' links and the graph in memory agree on N nodes` |
| Allocated list's judgment | every graph id of the files, plus the ids the records give | — |
| Skill name | the game's read while it is text, then the files by GrantedEffects Id | all the followed player's skills every 2 s (`SkillNameCheck`); log `Skill names: the game's read agrees with the game files on N of M skills` |

After a patch: the launcher rebuilds both catalogs before the game is read, so a moved PassiveSkills, Characters,
GrantedEffects or ActiveSkills column costs nothing heard; the log line says which source moved. What still needs the
plugin's own offsets: the node record's key, the row's Id at +0, the allocated list, the build marks, the stick's order,
the skill's level row and effect key. A catalog that is another build's (a development host, the shipped copy) is told by
the same lines.

The stat keys have no file (`game-ids.txt` holds a stat's row plus one): `StatKeyCheck` reads the `level` stat's key on the
character once per game process; log `Stat keys: key 1 reads the character's level (22): a stat's key is its row plus one`.

## Self-describing tables
A `.datc64` has no column names, but its columns say what they are (`DatColumnKinds`, 2026-11-10): a text is the offset of
a string's first character in the variable section, a key is a row index or the null key (all 0xFE) with eight zero (or
0xFE) bytes after it when it points into another table, a list is a count and the offset of that many items, a flag is a
byte of 0 or 1. Each step's reads are recorded as it runs (`DatTable.Reads`; a search trying offsets runs inside
`DatTable.Probe` and is not a read) and judged when it ends (`DatColumnAudit`): a column read as one kind whose bytes
hold another fails the step, with the table, the offset and both kinds in the log; a blank or constant column, or a table
under eight rows, cannot be told and passes. On the 0.5.x files the 25 start-up steps and the four standalone commands
read 636 columns in 374 table openings and the bytes agree with all 636. The Id read at +0 of every table is also
judged as identifiers (no more than a quarter of its rows may hold a blank: ItemClasses has 14 of 118). The text files
are judged by how they start (`GameFormats`), the bundle index by its header, a bank by its RIFF and FSB5 headers.
`Poe2UiExtract dat-kinds` prints a table's layout by the same judge. What it found the first day: QuestStates' objective
was read at +0x2C, the offset half of an empty list, which only happened to point at the text of +0x59; and the trial
catalog's class names were colour strings in four languages, each language having searched its own column.

## What 1.0 itself broke (build 27308842, 2026-12-11)
The first major patch since the searches exist; what they followed needed nobody. What did:
- **Memory offsets** moved in most classes: signatures and the semantic rules re-anchored them, 79 of 79 and 106 of 106 in the
  exe. The ones no rule covers were read from the exe by hand and wait for a game in play to be confirmed (listed in
  [1.0 preparation](research/patch-1.0-prep.md)).
- **A vector's entry size**: the tooltips' entries grew from 0x18 to 0x20 bytes, so every tooltip and the main menu's "Salir" were
  lost without a sign. `UiSemantics.Tooltips` now tries every pointer of the vector.
- **The stick rule's load sequence** has a new shape (`LinkedSignatureWithOne` beside the old).
- **Labels' tagged text and check boxes moved alone**: the mod on 0.5.5h's numbers lost both without a sign; they are
  [found again](#found-with-nobody-touching-it) now. The **combo box** fields did not move: the +8 first written for them (commit 24e00db9) was
  a misreading of the exe the live search corrected, undone the same day.
- **A buff gone** (`overheated`) raised the compatibility warning: an id removed on purpose reads as one lost.
- **A sound bank gone** (`Breakables_01`): the fallback sound of a breakable is another bank's now.
- **The component name map grew** (found in play, build 27312575): the map behind `EntityDetails+0x28` keeps its entries
  vector at `+0x28`, but a second vector now follows it, so the count `StdBucket` read at `+0x48` was a pointer and the reader
  refused every entity's map. Every entity had a path and no component: no positions, no enemies, no radar, "No se encontró
  nada aquí", items "objeto desconocido", while every layout search said where measured (the searches judge the entries, not
  that count). Now the map is read by its entries alone (`StdBucket` holds only `Data`, at most 50), and the struct sweep calls
  `component lookup` lost when the player's path reads and its map gives nothing. Seen with `peek`: the player's 13 entries
  (name pointer, index 0-12) at the entries vector, `+0x58` holding 0x19.
- **The passive tree's allocated list moved 8 bytes** (found in play, build 27312575): from the state's `+0x1A8` to `+0x1B0`,
  as the graph's edge list did (`+0x58` to `+0x60`). `+0x1A8` then read the vector's own pointers off by one (0, its first, its
  last), which `PassiveTreeFields.AllocatedAt` reads as no list, and `AllocatedListCheck.Judge` took no list for "nothing
  allocated": nothing was searched or logged, and no node read as allocated (an allocated one said "alcanzable", its neighbours
  "sin conexión"). Now no list where measured is `Absent` and is searched like a wrong list; an empty vector where measured is
  searched too (taken only when a list elsewhere can only be this one); a list not found is said lost and still looked for, as a
  short list grows with the points. Seen with `peek` on a level-4 Duelist: `+0x1B0` held 97, 34570, 59779, 59915
  (attack_speed2_, the Crone's quest flag, armour_and_evasion2, projectiles18), the three points spent and the flag.
- **And 8 more** (exe of 2026-12-12, 85874008 bytes): the search found it at `+0x1B8` on every start with a character of
  several points, so that is the measured place now. On a new character (0-2 points) a list of several ids cannot be
  found, and "las conexiones y los nodos asignados" was said lost with the build read "0 de 49 asignados". The search now
  also takes, when no full list fits, a list of one or two known ids that hangs from a start by the files' links
  (`AllocatedListCheck.Rooted`; a linkless granted node rides along).

### A step that runs away, a piece that is gone (2026-12-11)
- **Memory and time.** Release v2026.12.07 took up to 10 GB on 1.0's files: `game-keys`, `places` and `rooms` each unpacked
  the same 27 bundles (110-250 MB) into fresh arrays, three at once, and the collector let the garbage pile up. Bundles now
  unpack into two shared buffers (`BundleBuffers`, a stopped step gives its turn back), a collection is asked past 1.5 GB of
  garbage, and `StepWatch` stops one step (`StepGuard`) whose live memory passes 3 GB over the opened index (a whole run holds
  0.85 GB, peak private memory 5.3 GB with the index) or that runs 4 minutes (the slowest takes 20 s): it fails, keeps its previous
  catalog, is logged `stopped, ...`, and the others go on. A step that never reaches a checkpoint (a tight loop) is left to the
  batch's 10-minute timeout.
- **Partials.** A step that did all it could but left a piece out prints `PARTIAL ...`: its result line says `; partial: ...`,
  the log says `Game data: <step> partial, ...` and `catalog/game-data-partial.txt` lists it. The plugin logs that file and never
  says it; only `game-data-failed.txt` is spoken. Partials now: up to three names of `game names` gone (more is a rename wave
  and fails), tables of `game keys`, the first rows of `game ids`, a stat or the rulesets, known rows of `spectres`, sounds that
  play a stand-in.
- **Row sizes.** `action types`, `passive tree` variants, trial lengths, shrines and spectres need a row *at least* as long as
  measured; the audit still judges every column read. Kept exact on purpose: translated tables must match their English twin.
- **Known rows** prove a column by a majority of those present (`spectres`: at least 2 left, most holding), not by every one.
- **Sounds.** A cue whose sample is gone plays another take of it, else the closest sample of the bank named most like the lost one
  (`SoundFallback`: shared words, ties by name), else an extracted cue of its folder or name; logged `FALLBACK`. The step fails only
  when a cue has none of these.
- **Removed or lost.** `NamedKinds.Judge`: when at most three of the kinds the mod names by id are missing (1.0, a whole rework, took one)
  and the buff table holds at least half of its previous size, the missing ones are content the game removed (`overheated` in 1.0): logged with
  the new ids that read like them (`RenameCandidates`), not said. More missing, or a shrunk table, is said aloud.
- **Still strict (wrong data is worse than old data):** a column of `dat columns` not found, the audit finding a column of another
  kind, the boss census missing, the bundle index not reading, the Animation/Stats Id column not an Id.
- **The drill.** `Poe2Access.exe extract drill "<game folder>" [bytes]` runs ten steps on the real files with every table's rows N bytes
  longer in memory (16 by default): all ten succeed on 1.0.

## Content changes such as 1.0
GGG has said 1.0 shrinks the Atlas to about 70 nodes and changes the passive tree. A content patch moves table columns,
renumbers rows, rewrites graph files and may retune rules; what follows is how each catalog and feature takes it
(audited 2026-11-08; every changed extractor run on today's install came out byte for byte the same, `area-names.json`
apart, which differs only by the 2026-11-05 patch's six hideouts and seven German renames the shipped copy predates).

**Adapts by itself.** Every dat column the extractors read is found by what it holds, nearest to where it was measured
(`DatColumnSearch`: the type, a text, key, key list, string list, integer or flag, plus a value check on a row the data
still has, such as the Breach objective's icon being named Breach, the `frozen` buff's name, `IgnitedGround`'s buff; a row
that no longer exists skips its check). Columns of one type keep their order, so a column inserted between two texts moves
both. Thresholds are shares of the rows, never counts: a 70-node Atlas judges as 1,242 did. The finders are shared:
`EndgameExtractor.Columns` (31 columns over 14 tables), `ProjectileColumns` (skills, projectiles, stat sets; `hit-times`,
`cull-skills`), `BuffColumns` (`buff-names`, `class-mechanics`, `hazards`), `HazardColumns`, `AnimationColumns`,
`AreaExtractor`'s name, `CurrencyArtExtractor`'s art, with `TrialDataExtractor` and `dat-columns` as before. A skill graph
file (`.psg`) of another version is read with the known layout and kept only when it holds together (every link's end a
node, 99% of its nodes PassiveSkills rows); nothing is guessed. The Atlas's directions come from the graph's coordinates
and the drawn nodes, never from node ids or counts; the passive tree's edge-list floor is half the groups the canvas
draws, not a number from today's tree. The stick rule's five constants (0.94, 8.333, 1.5, 0.7071, 4) are read from the
exe at attach (`StickRuleCode`: one load sequence each, found once with the same values on the five archived builds since
25244054), so a retuned rule is followed ("Stick rule: … read from the exe, retuned").

**Validated and reported.** A column not found fails its step: the launcher keeps the previous catalog, lists the step
in `catalog/game-data-failed.txt` and the plugin says "parte de los datos del juego" once (`GameDataSetup.Finish`; the
Collapsed check also refuses a catalog under half the old size). The extractor's log names the column ("…near +0x68: not
found (check with dat-strings)"). Live: after each stick push the node the rule predicts is compared with the one the
game hovers (`StickCheck`: the window seen from the node before the push, the raw stick direction, pushes judged within
300 ms; not the first push after the right stick, the zoom, Y's centring or a popup over the tree, nor a push the rule
expects to move nothing, nor one whose pick changes ten degrees to either side); five misses in the last ten pushes lose the
rule, logged once with the last push, and links and ways are then given by their side only; pushes are still judged, and
two misses or fewer in ten give the rule back (logged "Stick rule holds again"). Until 2026-11-10 three misses lost it for
the session, which a few popups did (passive-tree research), and a loss was said as a compatibility warning, which blamed
a game update for a passing disturbance (four times in two days of play, each "7 hit, 3 missed"); it is no longer said,
the links by their side are its only sign. An Atlas node whose
PassiveSkills id `catalog/endgame.json` lacks is logged, said once ("los datos del Atlas") and read from the game's own
popup. A column the search places elsewhere is logged ("moved from +0x8 to +0x10") and used there.

**Still needs a person.** The `Id` column at +0 of every table, which the searches start from and never move (the three Ids the
plugin reads itself are checked and followed, above). A table
renamed or split, a column whose content changed kind (a key becoming a list), a graph file whose layout changed (not
only its version byte), a value check whose row changed meaning: each fails its step and is reported, then needs
`dat-strings` and a new measured offset. New kinds of content (a league mechanic, a new objective) pass in silence until
`game-keys` lists them (`GameNews`). The stick rule's shape (linked stage, cone, the on-screen filter) is checked, not
re-derived: a new rule is heard as "lost" and needs the exe read again. The 240 recorded pushes
(`tests/Fixtures/stick-walks.txt`) must be recorded again on the new tree before the rule is trusted.

## Read from the game's code
Some fields have nothing in memory to recognise them by: a level, an opened flag, a rarity. `catalog/code-fields.txt` holds 115
lines of them with the machine code that reads each, wildcarded so only the operand is taken (`CodeFieldCatalog`, `CodeFieldSearch`,
called from `CheckCodeFields`; 0.5 s at attach for 659 sequences in one pass, on the exe on disk, nothing touches the game).
A miss keeps the constant, and a miss is the usual result for a function a patch recompiled, so each line has up to eight
sequences from different functions ([how they are made](research/exe-layouts.md#signatures-that-last)). Only a sequence that hits
exactly once counts, and they settle by these rules (`CodeFieldSearch.Settled`):

- each function has one vote for each value it reads, however many of its sequences hit: one rewritten function can be wrong
  with all of them;
- the value needs three times the functions of all other values together, so five against one stands and two against one,
  or a tie, says nothing;
- two sequences confirm the field where it was measured; a field moves only when two functions read the new place.

What the code settles:

- a host struct field moves through `OffsetHealer.PlaceFromCode`, unless a live judgment already placed it, because memory beats code;
- a plugin offset (`layout:`, `LayoutFields`) is set;
- a `report` field, read where a remap does not reach, is only said ("parte de los datos del juego"); none ships since the mod
  entries became plugin offsets (`layout:ModRowOffset`, `layout:ModEntrySize`, 2026-11-08).

`catalog/semantic-fields.txt` reads 80 rules the same way, from what the code does next to a name the game carries
([exe-layouts.md](research/exe-layouts.md#the-semantic-source)); a field both read is settled only when they agree.

`PlaceFromCode` refuses a field that is not where its signatures were made: when the first run flagged a move on the unchanged
build, it was a wrong line in the catalog (the plugin's skill key is +0x58, the host's +0x48 is another field), so a wrong line
must move nothing. **After changing a `FieldOffset` these fields use, update the value in the catalog**, and on any new build
read the line `Code fields: 89 of 89 read in … ms; moved: none`. A value more than 0x400 from the catalog's is not believed.
Six of the 89 lines (Transitionable state, the status effect times, the stack size data, the tile height) are fields the mod
does not read: they count in the 88 but protect nothing heard.

33 of the lines were added on 2026-11-27 and 28 for what the league mechanics and the Atlas read, none of which had any guard: the
rulesets' session and base and the Trial's bar in the session (`Rulesets.*`), the Breach's, the Expedition's and the Trial of Chaos' own fields, the Delirium
fog's ten, the MinimapIcon's hidden byte, the Monolith's essences and the Atlas node's grid and status
([evidence](research/evidence/code-fields-leagues-2026-11-27.json): each signature's site, function and proof, and the value on
seven builds). All read alike on the seven builds kept, but the Atlas node's two: three older builds hold them 0x10 before,
and the catalog reads that move. They are made and checked with `py -B -I tools/exe_reader/signatures.py` (`sites <value>`
lists the instructions that use a displacement, `make <rva>` builds a signature, `check` reads the whole catalog; `POE2_EXE`
names another build). Three lines have one site only (`Rulesets.RulesetRow`, `Ultimatum.Total`, `Fog.RearTime`): their two
sequences cannot disagree. A league or Atlas field the code no longer settles is logged, not said: its reader believes a
value only within its range, and the session and the nodes have their own search (below), so an unread line leaves a
reading that fails, not one that lies (`CodeFieldCatalog.RefusedWhenWrong`).

Three more on 2026-11-28 place the ground item's filter verdict (`WorldItem.FilterResult`, `FilterReady`, `NeverHidden`, the
WorldItem component's +0x70, +0xB0 and +0x54; [item filter](research/item-filter.md), [evidence](research/evidence/code-fields-item-filter-2026-11-28.json)).
They were made and checked on the installed build only (26744644), as the archive of older builds is not on this machine.
`FilterResult`'s two sites are in one function (the getter that caches the verdict). Each failure leaves an item listed: a
verdict not read, not computed, or read as never hidden hides nothing (`GameItemFilter.VerdictHides`).

### Names in the exe
The game names every control of its UI tree in code: the name is a whole UTF-16 string of the exe ("tribute_button",
"name_label_panel", "Skip_Cutscene"), and so is each table's path ("Data/Balance/MapPins.dat"). `catalog/exe-names.txt`
lists every such name the plugin's source matches (its string literals shaped `words_joined_by_underscores` or, since
2026-12-12, `words-joined-by-hyphens`, and every string constant of `GameLayout.cs`), marked `+` when the exe held it as a
whole string when the list was made (136 of 460 on 2026-12-12). Hyphens were added after 1.0 renamed an item tooltip's
prefix and suffix groups and the check said nothing. A name matched by a part of it (`EndsWith`) is still not listed. At
attach the running game's exe is read for the `+` names (`ExeNames`, with the code fields): log `Exe names: 102 of 102 still
in the game's exe`, or the names gone with the file that matches each, said once ("algunos controles de la interfaz por su
nombre, así que alguna pantalla o algún botón puede quedar sin leer"). All 102 are in the seven builds kept. A test keeps the
list equal to the source: a new name fails it until `dotnet run --project tests/Poe2Accessibility.Tests -c Release --
exe-names <the game's exe>` is run. The name being there does not prove the tree still uses it for the same control.

### Names in the game's files
Every `"Metadata/…"` the source holds is a path it matches an entity by, whole or as its start (a boss's piece, a league's
object, a kind of chest): `catalog/path-names.txt` lists the 65 of them (`PathNames`; kept equal to the source by a test,
made by the tests' dev command `path-names`). The data step "game names" looks each up after a patch among the game's files
and its monsters' Ids and fails, naming the path and the source file, when none starts so. The same step checks the five
rulesets the mod reads (`RulesetNames`) against Rulesets.dat. Both reach a player with the launcher of a release, not with
the plugin alone.
Simulated 2026-11-06: `PlayerOffsets.Level` at +0x20C went back to +0x204 and the level read 19; `TerrainStruct.BytesPerRow` at
+0x138 went back to +0x130 and the world read as usual; `Shrine.IsUsed` off by 8 gave the spoken warning. None of these fields has moved in a
real patch yet, so this is proved on simulations and on five past builds that all read the same.

### Live invariants
Added 2026-11-10 (unit tests only). The fields above have no shape to be found by, but each must keep a rule on every entity
that has it. The sweep reads the rule on what the area holds (256 entities, 16 ground items and the flask belt at most) and
counts over the areas of the game process (`InvariantTally`, an entity once per area); `Struct sweep` lists each as
`invariant: …`. A rule holds while at most one entity in ten breaks it (log `Layout: invariant: chest flags holds (41 of 41
keep it)`). It fails when five or more entities break it, they are half or more of those read, and they come from two
areas: log `Layout: invariant: … FAILS (…)`, said once as the code fields are ("parte de los datos del juego, así que alguna
lectura puede ser errónea"). A rule can tell, never repair: nothing is moved by it.

| Invariant | Field | Rule |
|---|---|---|
| `monster rarity` | `ObjectMagicProperties.Rarity` | 0 to 3 (normal to unique) on every entity with the component |
| `item rarity` | `Mods.Rarity` | the same, on the flask belt's items and the items on the ground |
| `chest flags` | `Chest.IsOpened`, its data's `IsLabelVisible` | each byte 0 or 1 (read raw: a bool read through the struct hides any other value) |
| `shrine flag` | `Shrine.IsUsed` | 0 or 1 |
| `blockage flag` | `TriggerableBlockage.IsBlocked` | 0 or 1 |
| `stack counts` | `Stack.Count` | at least 1 and no more than the kind's maximum (`StackSizeData`'s larger of `MaxStack` and `MaxStackTab`; only "at least 1" when that does not read), on ground items |
| `flask charges` | `Charges.current`, `PerUseCharges` | 0 to 10,000 held, 1 to 10,000 a use (the flask's own maximum is not a field the mod has) |
| `body sizes` | `Render.CharactorModelBounds` | three finite sizes, none negative or over 10,000; a weak rule, other floats pass it |

A byte that reads 0 everywhere passes every flag rule: a moved flag is caught only when it lands on something that is not
a bool. The cooldown entry's skill id and the skill's own id have their rule in the plugin (`IdLinkCheck`, above); the
dodge clock's fields theirs (`AttackFieldCheck`).

## After a real patch
The first patch after this work landed by chance at 02:42 on 2026-11-06, with nothing prepared for it: a 73 MB hotfix that moved no
field. The mod said "El juego se ha actualizado: el mod lo ha encontrado todo", the sweep read 17 intact and 0 lost, and enemies, gold and
the radar sounded. `tools/exe_reader/reader.py` tells what moved from the exe alone, before starting the game ([study](research/exe-layouts.md)).

## Still needs a person after a patch
- Normally nothing: the host follows its own offsets (above). When something is said lost, follow the patch-day
  runbook ([patch day](patch-day.md)). The plugin says what it lost: the world ("lo que hay a tu alrededor, así que
  enemigos, objetos y salidas no sonarán"), a struct by name, or attached two minutes without ever reading a game state
  (`GameStateService`, part "game states": "Aviso de compatibilidad: no encuentro el estado del juego").
  "El juego se ha actualizado: el mod lo ha encontrado todo" is said only with no part missing in any check (the
  struct sweep, the UI probes, the data steps); with one missing the build stays unjudged and the line comes once it
  is found (2026-11-12: it was said from the struct sweep alone).
- A part the self-test reports lost after a patch: each search assumes a field moved, not a structure redesigned, so a
  new structure or the fields of one group moved apart still need a new measurement. A wrong part makes its
  reading fall back (a mod without its name, an item without its base name) rather than speak garbage, since every
  string goes through the decoders' checks.
- Run the `layout` self-test (above) and a short session through login, a menu, the inventory and a fight.

## What a search cannot recover
Asked 2026-10-24 to leave nothing fragile. This section used to say every field the plugin reads has a check; an audit on
2026-11-06 showed it did not, and the same day closed that list:

- Heavy stun (`PoiseSearch`, `JudgePoise`): the record starts {int 5, float 8.0, int 0} in every monster, so five monsters that
  agree place it, nobody needing to be hit. Live: found where measured; a constant set 8 too low was corrected.
- Walkable grid (`WalkableCheck`, `JudgeWalkable`): 30 cells the player stood on must read walkable, at least 70% of them. It
  can only tell, not repair. Live: passed; with the reading inverted it said the part was lost.
- Name columns: `Characters.Name`, `WorldAreas.Name`, `WorldAreas.IsTown` and the MinimapIcons row size come from
  `dat-columns`, the WorldAreas ones through `PlaceFromCode`. BaseItemTypes and MonsterVarieties names are found the same way by
  their extractors, and in memory the base name has its own search (`BaseNames`).
- Extractors: MonsterVarieties' lists, the skill's animation key and the Chests AOFiles are found by what they hold, starting
  from the measured offset: with every one of those offsets set wrong, `hit-times` came out byte for byte the same. The other
  tables have a row size guard (`HitTimeExtractor.Sized`): a table that changed is left out and the old file stays.
- Code signatures closed the rest: the terrain's six fields (`AreaInstanceLayout.ReadTerrain` and `IsTerrain` follow the remap),
  `ButtonMenu.SelectedIndexOffset`, `NodeInBuildOffset`, `PlayerStride`, and the stun fields as a second source.
- `ModelBounds` needs no signature of its own: the Y and Z reads place the whole tuple. `TextColorOffset` follows `LayoutProbe`.
  `WorldArea` Act is not read by the plugin.

The code also says two things the mod does not use: +0x348 is a 64-bit optional index with a has-value byte at +0x350, so the
index could be stale while unset (the mod reads the int, as tested live), and +0x4E0 is a float, which reads the same at zero.

What else remains is by design:

- A search finds a field moved near where it was measured (within 0x40 to 0x100 bytes, or a bit renumbered), and the fields
  listed under [the whole object](#the-whole-object-when-nothing-is-near) anywhere in their object when one place alone holds
  the proof. Still reported lost: a field moved far with no second fact to tell it by (entity names, the fields seen
  changing), two places that both hold the proof, and two fields of one judgment moved apart from each other (a control
  group's fields; the three label texts are [found one by one](#found-with-nobody-touching-it)).
- Parts whose evidence is rare are judged late: the quest marker needs an NPC that shows one, selectable lists
  a change by the player; the enabled bit is only noticed lost.
- A structure redesigned rather than shifted (a component split in two, a list that becomes a map): its readings stop and the mod
  says so. No search can promise more; what it promises is that the common patch costs nothing, and that the rest is heard, not
  guessed from silence.
- The screens before the game reach the UI through an element the state object holds, and an element is told by where it keeps
  its own address. Should a patch move that, nothing read as an element and the base search never got a root to judge. Now a
  state with no pointer that reads as an element has its pointers climbed by shape alone (`UiElementLayoutSearch.RootAbove`: an
  object that holds its own address in its first 0x40 bytes, whose parent is one of the same kind that lists it in a vector),
  and the element base is judged on the root reached (`LayoutProbe.ProbeElementBaseAbove`, every 10 s until judged; log
  `UI root found by shape`). Tested on synthetic trees only: no build has moved the self pointer yet.
- Three byte patterns are left, for the two statics the mod reads: `Game States` has a proof and a search, `GameCullSize` (the
  window cull the UI rects use) a second pattern and a plausibility check (above). The four nothing read (`File Root`,
  `AreaChangeCounter`, the two terrain rotation ones) were removed on 2026-11-10; broken on purpose on 2026-11-06 they had cost
  nothing. To try a broken pattern build with `--no-incremental`: a pattern edit alone left `GameOffsets.dll` unbuilt.
- The state object is still told by its shape: slots of (object, control block) pointers and a vector of 16-byte entries. A
  state list kept another way (a map, an array of raw pointers) would be said lost after two minutes, as before.
- The game's process is told by its name and the 2 in its window's title or, if the title is reworded, in the folder it runs
  from (`GameProcessDetails.IsGame`); a new process name for a new store still needs adding by hand.
