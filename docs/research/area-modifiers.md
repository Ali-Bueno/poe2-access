# Area modifiers and map revives (exe of 0.5.5f/h, read as a file, 2026-11-30)

Asked: where the client keeps the modifiers of the area the player is in (waystone mods, Ancient/boss content, the 0.5.5 Trial
bonuses) and the revives left in a map, and whether the HUD shows them as readable text. Nothing was run or attached; scratch
scripts only (session scratch folder `re-area/`: `rt.py` reuses `tools/exe_reader/reader.py`'s helpers). Provenance:
MEASURED = read in the exe's code or the game's tables; LIKELY = follows from the code but no live read; UNSURE = a guess.

## The area's stats

| Fact | Provenance | Evidence (RVA: bytes) |
|---|---|---|
| The object the GEAL script functions call the area (`0x18CB4C0`) is the host's AreaInstance: `IfLevel`/`IsLevel` read its byte +0xC4, the host's `CurrentAreaLevel` | MEASURED | `IfLevel` impl 0x208F580 `movzx ecx,[rax+0xC4]` |
| AreaInstance base constructor 0x1E86680 puts the same stats-container vtable (0x2FE5BC8, slot 0 = lookup 0x23CA990) at **+0x130 and +0x150** | MEASURED | 0x1E8671C / 0x1E86723 `mov [rcx+0x130],rax` / `mov [rcx+0x150],rax` |
| Container layout: +0 vtable, +8 begin, +0x10 end, +0x18 capacity; elements 8 bytes `{int32 key, int32 value}`, **sorted by key** (lookup is a binary search, 0 when absent) | MEASURED | 0x23CA998 `48 8B 71 08`, 0x23CA9A4 `48 8B 59 10`, 0x23CAA23 `8B 46 04` |
| **+0x130 is the area's full map stats.** GEAL `GetMapStat` (impl 0x207AEE0), `IfMapStat`, `IfMapStatEquals` all look up `area+0x130`; 103 more `add rcx,0x130` sites | MEASURED | 0x207AF0F `48 8D 88 30 01 00 00` |
| **+0x150 is the list of stats the HUD shows.** The Map Modifiers panel (0x5906B0) walks the +0x150 vector (`[area+0x158]..[area+0x160]`), takes each key's value from +0x130, skips zeroes and describes the rest with `Data/StatDescriptions/map_stat_descriptions.csd` | MEASURED | 0x590C09 `48 8B BB 60 01 00 00`, 0x590C10 `48 8B 9B 58 01 00 00`, 0x590C25 call 0x23CA990 with r15 = area+0x130 |
| Unidentified map: if +0x130 has `map_is_unidentified` (key 1355) the panel shows only six summary stats (unidentified, corrupted, quantity, rarity, pack size, map drop chance: keys 1355, 2465, 1044, 1240, 1029, 8204) | MEASURED | 0x590A61 `BA 4B 05 00 00` |
| Both containers are copied from the instance server's packet: session handler 0x21317E0 copies packet +0x130 / +0x150 and calls `AreaInstance::Init` 0x213EB10, which stores them at area +0x130 / +0x150 | MEASURED | 0x213EBEA `48 8D 8F 30 01 00 00`, 0x213EBF9 `48 8D 8F 50 01 00 00` |
| Area level = +0x130's `map_area_level_override` (key 0x2C49 = 11337) if set, else the packet's byte, else WorldAreas +0x26; capped at 100, stored at +0xC4 | MEASURED | 0x213EB7E `BA 49 2C 00 00`, 0x213EBDD `88 8F C4 00 00 00` |
| Key space: **key = Stats.dat row + 1** (11337 = row 11336 `map_area_level_override`, 1355 = row 1354 `map_is_unidentified`), the rule `GameIdExtractor.StatKeyFromRow` already uses | MEASURED | the two immediates above against the Stats table |

**What the current `AreaStats.VectorOffset = 0x158` reads.** It is the begin pointer of the +0x150 container: the right vector
(the display list, values included), not garbage. The "same garbage everywhere" came from naming: `GameIds.StatName` knows only
the 21 stats in `game-ids.txt`, so every other key fell back to the host's drifted `GameStats` enum. By Stats row + 1 the
campaign pairs are `map_restrict_leagues` (15945) = 1052, `map_ritual_tower_augment_quantity_+%` (20079) = -70,
`area_culture_hash` (24795), `map_ritual_area_groups_enabled` (27211) = 1, `map_area_level_override` (11337) = the area level:
campaign defaults the server sends, none with player-facing text (LIKELY: none had a description to check against).
`RulesetReader.AreaStat(key)` should look a key up in +0x130 (what `GetMapStat` does); the list to speak is +0x150.

The mods arrive as stats, not Mods rows: their text comes from `data/statdescriptions/map_stat_descriptions.csd` (present in
the index beside `endgame_map_stat_descriptions.csd`), the same file format `tools/Poe2UiExtract/StatDescriptionFile.cs` already
parses for `mod-texts.json`. The 0.5.5 Trial bonus has its own stats (`map_items_drop_exceptional_chance_+%`, key 25443, and
per-slot siblings); whether the server puts it in +0x150 is UNSURE until a Trial area is read.

## Revives

| Fact | Provenance | Evidence |
|---|---|---|
| The count is a byte at **+0x7A7D** of the session's first listener ("game" object X, ctor 0x2112F30, 0x8128+ bytes); every reader shows `max(byte - 1, 0)` | MEASURED | portal tooltip 0xFEDF53 `0F B6 88 7D 7A 00 00` then `dec ecx`; death screen 0x3B2B79 / 0x3B443F |
| Written from the instance server's per-player records (packet +0x110, 0x68-byte records; the one whose id matches X+0x184): record byte +5 → X+0x7A7D | MEASURED | 0x211B684 `88 87 7D 7A 00 00` (handler 0x211B5E0, called by 0x21317E0 for each listener of `[session+0x48]..[+0x50]`) |
| X holds the area at +0x1A0 (`[session+0x20F0]`) and the session at +0x1A8 | MEASURED | 0x2113030 `48 8B 82 F0 20 00 00`, 0x2113037 `48 89 81 A0 01 00 00`, 0x211303E `48 89 91 A8 01 00 00` |
| The game finds X as the first element of the vector at session+0x48 | MEASURED | 0x4FFEF3 `48 8B 58 48`, 0x4FFEFD `48 8B 1B` |
| Path from the host: session = `[area+0x5B8]` (live, 2026-11-14, `exe-layouts.md` "Rulesets"), X = `[[session+0x48]]`; believe X only when `[X+0x1A0]` = the area and `[X+0x1A8]` = the session | LIKELY | - |
| Party panel: each member's count is byte +0x3C of the member record (0xFF = none), same strings | MEASURED | 0x23DB70 `41 0F B6 54 24 3C` |

## On screen

- **Map Modifiers panel** (builder 0x5906B0, called from the two HUD roots 0xF90670 and 0xFE08E0, panel at their +0xB90 /
  +0x7B0): child labels of the panel's container (+0x438), each a 0x6F0-byte label (ctor 0x27E5A20, text set through the
  interface at label +0x2C8, vtable 0x2F9C5D8 slot 2). Title `<bigger>{<valuedefault>{MapAreaStatsTitle}}` = "Map Modifiers"
  (clientstrings2 row 150), then one label per described stat, spaced by `MapStatsLabelRowHeightOffset`. Plain label text:
  LIKELY readable at +0x490 by the generic reader. No `.ui` file: built in code (hud.ui has no such element).
- **Revives:** no standing HUD counter found. The text `HUDMapPortalsRemaining1` / `…N` (clientstrings2 rows 97/98:
  "1x<<party_revives_icon>> Revive Remaining" / "{0}x<<party_revives_icon>>Revives Remaining") is appended to the **portal
  button's tooltip** (0xFEDC70: "Create a Portal to Town" + the line, only in an area the WorldAreas predicate 0x23DC050 accepts
  and without `disable_player_portals`), to the **party panel**, and the death screen says `DeathScreenRespawnLimited1/N`
  (clientstrings2 13/14, "{} attempts remaining"). Tooltip text exists only while hovered: memory is the read path.
- `map_stats_label` (exe string) belongs to the Trial of Chaos popup (0x179A760), not to this panel.

## Live, 2026-11-30 (kehgan, build of 2026-11-18, 0.5.5h)

- Code fields: the seven new lines read where measured (95 of 95, moved none).
- In the Trial of the Sekhemas hub (G2_13, area level 22) and the Ardura caravan: the shown list held 3 internal stats
  (keys 7584 or 15945, 20079, 27211) with no description, so no line was said, as expected below level 65; 4-5 in all.
- Revives chain: `[session+0x48]` → X with `[X+0x1A0]` = the area (0x3F04EC75400, the host's) and `[X+0x1A8]` = the
  session (0x3F04A8A1000, the one `RulesetReader` found); byte X+0x7A7D = 0 outside a map. MEASURED.
- The plugin speaks revives only in an area the endgame catalog lists as a map (`EndgameCatalog.IsMapArea`).

## Still open (one live look in a map)

1. Area +0x158..+0x160 pairs, named by row + 1, match the Map Modifiers panel's lines; +0x138 holds a superset.
2. `[[ [area+0x5B8] + 0x48 ]]` gives X with `[X+0x1A0]` = area, `[X+0x1A8]` = session; `byte[X+0x7A7D] - 1` = the revives the portal
   tooltip shows (and whether X is the host's InGameState object).
3. The panel's line labels carry their text at +0x490.
