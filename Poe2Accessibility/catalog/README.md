# Plugin catalogs

Every file in this folder except this README ships with the plugin: the build copies the whole folder into
`Plugins/Poe2Accessibility/catalog/` (`DeployToHost` in `Poe2Accessibility.csproj`), and the package takes that same copy.
A new catalog needs no change to the project file or the package script, only a line here.

**Made by** names a `tools/Poe2UiExtract` command:
`dotnet run --project tools/Poe2UiExtract -c Release -- batch "<game folder>" <command> Poe2Accessibility/catalog/<file>`
(`item-names`, `monster-names` and `world-titles` are standalone commands: `-- <command> "<game folder>"`). The ones marked
**start** are also rebuilt from the player's own install by `Poe2Access.exe` on the first start and after each game patch
(`host/Poe2Access/Launcher/GameDataSteps.cs`); the shipped copy stands in until then. **Read by** is the plugin class
(`Poe2Accessibility/Services/`) that loads it.

| File | What it holds | Made by | Read by |
|---|---|---|---|
| `action-types.txt` | the game's action names | `action-types`, start | `AttackData` |
| `area-layouts.json` | how many layouts the game's files have for each campaign area (one: the map never changes) | `area-layouts`, start | `AreaLayouts` |
| `area-maps.json` | areas met fixed or varying in play, over the files' count ([how](../../docs/research/map-hints.md#fixed-and-variable-maps-2026-11-23)) | by hand | `AreaLayouts` |
| `area-names.json` | area names per language | `areas`, start | `LandmarkTable`, `GameNewsNotes` |
| `attack-names.json` | the names said for unblockable monster attacks, per language and skill id (the game names none) | by hand, from [dodge timing](../../docs/research/dodge-timing.md#attack-names-2026-12-03) | `AttackNames` |
| `attack-reach.txt` | how far each monster clip's blow reaches and lands | `attack-reach`, start | `AttackData` |
| `boss-mechanics.txt` | boss fights' hides, hide-and-seek states, phases, adds, the adds that are walls, unhurtable buffs, movement rules, mechanic lines | `boss-mechanics`, start | `BossMechanicsCatalog` |
| `bar-buffs.json` | the buffs a monster's life bar may show: each buff Id with the flag that marks it (`debuff` +0xFF, `curse` +0xFE or `both`; which one is the bar's is not settled) and its name per language | `bar-buffs`, start | none yet |
| `buff-names.json` | harmful buffs' names per language | `buff-names`, start | `HarmfulBuffs` |
| `class-mechanics.json` | class resources, limits, buff names, skill types | `class-mechanics`, start | `ClassMechanicCatalog` |
| `code-fields.txt` | what the game's code reads, to catch a field a patch moved | `tools/exe_reader/durable.py` from two builds' exes, or by hand with `tools/exe_reader/signatures.py` ([exe layouts](../../docs/research/exe-layouts.md)) | `CodeFieldCatalog`, tests |
| `cull-skills.txt` | granted effects that deal Culling Strike | `cull-skills`, start | `CullSkills` |
| `cosmetic-art.json` | the cosmetic (microtransaction: pet, skin, effect, portal) each Cosmetics-panel icon shows | `cosmetic-art`, start | `CosmeticIcons` |
| `currency-art.json` | the item each currency icon shows, for prices | `currency-art`, start | `CurrencyIcons` |
| `dat-columns.json` | the dat columns the plugin reads (all of them, or the step fails and the old file stays) and each table's row size, by which a compiled offset is judged | `dat-columns`, start | `DatColumns` |
| `dodge-timings.txt` | dodge timings measured in development | by hand, from `BossWatch` "Dodge timing" log lines | `DodgeTimings` (seed) |
| `endgame.json` | map objectives, contents, the Atlas's graphs | `endgame`, start | `EndgameCatalog` |
| `exe-names.txt` | the names the source matches by their text (a control of the UI tree, a table's path) and whether the game's exe held each as a whole string; one it held that the running exe lacks is said | the tests' dev command `exe-names <exe>` (a test keeps it equal to the source) | `ExeNames`, at attach with the code fields |
| `experience.json` | the total experience each level starts at | `experience`, start | `ExperienceTable` |
| `game-ids.txt` | the game's numbers for animations and stats | `game-ids`, start | `GameIds` |
| `game-keys.txt` | the Ids of the tables a player meets, to tell what a patch added | `game-keys`, start | `GameNews` |
| `game-names.txt` | the names the plugin's rules match (buff and animation Ids, trap and door scripts and states, boss tails, minimap icons, the Trial map's art, the rulesets read), each found in the game's files; a name gone fails the step, which names it, as does a path of `path-names.txt` | `game-names`, start | none (the check is the step; `GameNames` lists them) |
| `gems.json` | skill and support gems by base item Id: kind, effects, skills, tags, attribute shares; names, tag names, support texts and skill names per language | `gems`, start | `GemCatalog` (skill names for `PlayerSkills`, the gems for `GemIndex`, which names the Build Planner's gems through `GemNames` and a moved gem without a tooltip) |
| `hazards.txt` | buffs from standing in harmful ground | `hazards`, start | `HazardGround` |
| `hit-times.txt` | when monster attacks land | `hit-times`, start | `DodgeTimings` |
| `important_tgt_files.txt` | named tiles: exits and other ways on, places to visit, boss arenas (told apart by `MinimapMarks.IsWay` and `ArenaBoss`); a key without `:x-y:y` is the whole tile, marked at its middle | vendored (formerly GameHelper2's Radar table) | `LandmarkTable` |
| `inline-icons.txt` | the markup images texts show as pictures | `inline-icons`, start | `InlineIcons` |
| `item-bases.json` | every base a character wears or wields by base item Id: item class, level, base armour, evasion and energy shield; names per language | `item-bases`, start | `ItemBaseCatalog` (`IItemBases`: the base a build plan names) |
| `item-names.json` | currency item names for inline item art, quest item names for radar-table labels | `item-names` | `ItemNames`, `LandmarkTable` |
| `item-sounds.json` | item base id to the drop sample the game plays | `item-sounds`, start | `ItemDropSounds` |
| `landmarks.json` | areas `important_tgt_files.txt` lacks, and corrections to it | by hand | `LandmarkTable` |
| `map-hints.json` | GGG's map cues by area | by hand, from [map hints by act](../../docs/research/map-hints-by-act.md) | `MapHintTable` |
| `map-mod-texts.json` | the Map Modifiers panel's own description blocks (`map_stat_descriptions.csd`, shaped as `mod-texts.json`; the stat_descriptions it includes are `mod-texts.json`), plus `keys`: the in-memory key (Stats row + 1) of every stat either file describes | `map-mod-texts`, start | none yet |
| `mod-stats.json` | every modifier by its Mods Id: its stats in the order its values follow, each with the least and most it rolls; the modifiers whose values are not told apart; the stats the description file says have no line | `mod-stats`, start | `ModStatCatalog` (`ItemModLines`: an item's modifier lines without its tooltip, the texts taken from `mod-texts.json`) |
| `mod-texts.json` | the game's stat description blocks (`stat_descriptions.csd`), a block a line: its stat Ids and, per language, its lines as the file holds them (conditions, text, handlers) | `mod-texts`, start | `ModTextCatalog` (`IModTexts`: a modifier line told in one language and said in another) |
| `npc-holds.json` | what holding the interact button does on an NPC: NPC metadata path to the option's label per language (NpcTalk rows whose quick action is `QuickButtonX`) | `npc-holds`, start | `NpcHolds` |
| `monster-names.json` | the radar's boss names as the game names them | `monster-names` | `LandmarkTable` |
| `passive-tree.json` | the main passive tree by graph id: PassiveSkills Id and kind (flags `k n j i`, `a` of an ascendancy, `s` its start), links, class starts, each ascendancy node's ascendancy, the nodes that offer a choice; node and class names per language | `passive-tree`, start | `PassiveTreeCatalog` |
| `path-names.txt` | every `"Metadata/…"` path the source matches an entity by, with the source file holding it; the step `game-names` looks each up among the game's files and its monsters' Ids | the tests' dev command `path-names` (a test keeps it equal to the source) | `PathNames`, in the step `game-names` |
| `places.json` | named map pieces and props from the terrain files | `places`, start | `PlaceCatalog` |
| `rooms.json` | the named rooms of the room files as tile-class patterns, and the class of each tile they can meet, and `titles` (`{language: {ClientStrings key: text}}`: the place banners naming the `title:<key>` rooms) ([rooms](../../docs/research/rooms.md)) | `rooms`, start | `RoomCatalog` (`RoomMatcher`: the rooms on the live tiles) |
| `quest-goals.json` | the areas each quest tracker line ends on entering, per language, and every area's connections | `quest-goals`, start | `QuestGoalCatalog` |
| `shrines.json` | every row of the Shrines table: Id, lesser flag, the player's buff, seconds, names and texts per language | `shrines`, start | `ShrineCatalog` |
| `semantic-fields.txt` | the code reader's semantic rules, read with `code-fields.txt` | by hand ([exe layouts](../../docs/research/exe-layouts.md)) | code-field check, tests |
| `place-marks.json` | the campaign places the game marks on the minimap itself, by the area folder whose rooms place the mark; the scanner waits for the mark there | `place-marks` (standalone, after a patch that changes rooms) | `LandmarkTable` |
| `spectres.json` | every monster row of MonsterVarieties by monster file: its experience multiplier (50 at a multiplier of 100, scaling with its 0.75 power, is the Spirit a spectre of that monster reserves); only on the rows flagged where monsters of its name differ, its main hand's item class and whether it fights ranged or melee ([corpse scanning](../../docs/research/corpse-scanning.md)) | `spectres`, start | `SpectreCatalog` |
| `telegraph-effects.txt` | the effect files monster skills play, by `.ao` path | `telegraph-effects`, start | none yet |
| `telegraph-skills.txt` | what the game draws before a monster skill lands | `telegraph-skills`, start | `AttackData` |
| `trials.json` | the trials' icons and HUD formats per language | `trial-data`, start | `TrialCatalog` |
| `ui-catalog.json` | the menus, from the game's `.ui` scripts | `ui-catalog`, start | `UiCatalog` |
| `voiced-lines.txt` | the English text of every voiced line (NPCTextAudio, NPCTalkDialogueTextAudio, CharacterTextAudio with audio), one distinct cleaned text per line, to tell a voiced line in the chat from one a player typed | `voiced-lines`, start | `VoicedLines` (chat lines left to the voice in English) |
| `world-titles.json` | names objects show only in a WorldDescription, and what it says they are for ("body:" entries); the map legend's words ("legend:"); the name a script gives its minimap mark ("mark:") | `world-titles` | `LandmarkTable` |
| `lang/<code>.json` | the mod's phrases in the game's other languages | `py tools/localization/phrases.py merge` | `Localization` |

The game's own sounds (`../sounds/`, gitignored) are extracted by the `sounds` command, deployed to the development host
only and never shipped; `../assets/` holds the mod's own recorded sounds, which ship.
