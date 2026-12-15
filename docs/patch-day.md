# Patch day

What to do when Path of Exile 2 updates. Most of it happens by itself ([surviving game updates](compatibility.md)); this page
is for when something is said lost, and for checking a new build before anyone plays it. Where every field lives and what
protects it: [field protection audit](research/field-protection-audit.md).

## 1. What happens by itself
| When | What | Where it shows |
|---|---|---|
| `Poe2Access.exe` starts after the install changed | the catalogs made from the game's files and the extracted sounds are rebuilt in the same process (about 33 s on the first run, measured 2026-11-10: 57 s before the index was opened once for the batch and the object sounds and the terrain files were read bundle by bundle; a step that fails keeps the old file, see below; columns that moved are found by their content) | `Poe2Access.log`; `catalog/game-data-failed.txt`; spoken "Actualizando los datos del juego tras el parche…", then "Datos del juego listos", or "parte de los datos del juego…" for a failed step |
| The host attaches to a new game process | the game's code on disk is matched against `catalog/code-fields.txt` | plugin log `Code fields: N of M read in … ms; moved: …` |
| The first three areas of a game process | the struct sweep and the shape searches judge every host struct; the plugin's probes judge the UI and entity fields | `Layout: <part> where measured / moved from … to … / NOT FOUND`, `Struct sweep: … intact, … moved, … lost` |
| Anything lost | said once ("Aviso de compatibilidad: no encuentro …"); a new build with nothing lost says "El juego se ha actualizado: el mod lo ha encontrado todo" | speech log, `config/game-build.txt` |
| New game content | new monsters, skills, buffs, areas, map icons and screens are listed, each with what the mod will make of it from its catalogs (dodge data, buff rule or hazard, area name, icon kind, place in the UI catalog: `GameNewsNotes`) | `config/game-news.txt`, a short summary spoken once |

### When a step fails
A column that moved is found by its type, its shape and a known row's value (a name column by the stable name of one row,
`NameAnchor`); one that is not found, a table whose length is not whole rows, or a catalog that comes out under a quarter of
today's entries (`GameDataCounts`), under half of the previous file or without a section it had fails its step: the previous
file stays, `catalog/game-data-failed.txt` lists the step and the mod says "parte de los datos del juego". The reason, with
the table and column, is on the step's line of `Poe2Access.log` (`Game data: <step> failed in … s: <reason>`). A known-row
check that could not run because the row is gone is logged too (`its known row is not in the table`).

Every step gets a second opinion when it ends ([self-describing tables](compatibility.md#self-describing-tables)): each
column it read is judged from the bytes alone (text, key, list, flag, number) and each text file by how it starts. Run
`Poe2UiExtract dat-kinds "<game folder>" <table> [language] [Id or #row]` to see a table laid out column by column, with
one row's values: it is how a moved column is found again by hand.

| What the log says | Meaning |
|---|---|
| `bundle index` in the failed list; `Game data: bundle index failed: …` | the index would not open or does not look like the game's (no files, no `stats.datc64`): every step failed at once; fix the reader (`SharedBundles`, `BundleIndexCheck`) |
| `Table.Column near +0x…: not found` | the column moved beyond the search or its known row changed: `dat-strings` on the table, then the column's measured offset or known value in its `*Columns.cs` / `NameAnchors.cs` |
| `not a table this reader understands` | a `.datc64` whose length is not whole rows or has no marker: the file format changed |
| `… entries, under the N a catalog of this kind has` | the new file is under a quarter of today's count (`GameDataCounts.Today`): a column probably moved; raise the table's numbers only after reading the real output |
| `the block base_fire_damage_resistance_% no longer reads …`, `n of m lines fit nowhere in the format`, `no description block was read` (mod texts) | `stat_descriptions.csd` is no longer the text format `StatDescriptionFile` reads, or its known block changed: read it with `Poe2UiExtract cat "<game folder>" data/statdescriptions/stat_descriptions.csd 3000`, then the reader or the known texts in `ModTextExtractor` ([the format](research/file-catalogs.md#modifier-texts)) |
| `MISSING n of m cues` (sounds) | a bank or sample the cue list names is gone; the sounds folder is left as it was |
| `column changed kind: <table> +0x… is read as text, but its bytes hold a key` | the extractor still reads the column where it was, and something else sits there now: `dat-kinds` on the table, then the measured offset in the step's `*Columns.cs` |
| `… +0x0 is read as the Id, but its bytes hold display text` | a column was put before the Id: every reader of that table starts at the wrong place (`DatColumnSearch.IdColumn`, `RowOf`) |
| `game names failed …: gone from the game's files: Animation HeavyStun (EnemyStates)` | a name a rule matches by its text (a buff or animation Id, a trap's or door's script and state, a boss tail, a minimap icon, the Trial map's art) is gone: that rule is silent until its class (`EnemyStates`, `ShieldStance`, `TrialTraps`, `TrialDoors`, `GameNames.KnownTails`) holds the game's new name; find it in the `game-keys.txt` difference or with `cat` on the script |
| `<skill> no longer reads with …` (telegraphs), `do not give the known items their samples` (item sounds) | a known row leads somewhere else through a list or key column: the column is another of the same kind; update the offset, or the known row if the game really changed it (`DatAnchors`, `TelegraphExtractor.KnownLines`, `ItemSoundExtractor.Known`) |
| `the .ao format changed: n of m files read start as this reader knows (a version line up to 3)` (also `.ot`, `.act`, `.amd`, `.arm`, `.tmd`) | most files of that format open with a newer version line: read one with `Poe2UiExtract cat`, fix the patterns that read it, then raise its version in `GameFormats.Known` |
| `bundle index failed: … not the container this reader knows` | `_.index.bin` no longer starts with the bundle header LibBundle3 reads (sizes, block count, 256 KiB blocks): the library needs an update before anything is read (`BundleIndexCheck.HeaderProblem`) |
| `… .bank is not the FMOD bank this reader knows` | the bank is not RIFF "FEV " with an FSB5 archive of header version 0 or 1 whose sizes fit: `Fsb5.Problem`, `SoundExtractor` |
| `version N not read as a graph` (`.psg`) | the skill graph's layout changed, not only its version byte: `SkillGraphFile.Parse` against the new bytes |
| plugin log `Dat columns: X read at its compiled offset +0x…, which nothing judged` and the spoken "parte de los datos del juego, así que alguna lectura puede ser errónea" | `dat-columns.json` is missing, or lacks that column and says its table has another row size: rerun `dat-columns`; the offset is `GameLayout`'s |

An optional step that fails is not stamped: it is retried on the next starts, three per game build and step version
(`GameDataStamp.MaxAttempts`, stamp lines `tried`/`gaveup`), then left alone and still listed as failed until a mod update
raises its version or the next patch. A step that is not optional is retried on every start while its catalog is missing.

### Still judged by less than a known row
What a patch could move without the mod telling (2026-11-10), with the reason each is left:

- Which Id a table starts with: +0 is judged as text and as identifiers (no blanks), not as *the* Id; a second
  identifier column put first would pass. Only Characters, GrantedEffects and WorldAreas have their Id searched.
- A stat's key in memory is its row plus one: no file holds the key (a Stats row is an Id, flags, a type and a hash), so
  only memory can check it (key 1 must read the character's level; the plugin does not check it yet).
- Numbers a balance patch may change are used as known rows: the telegraph cone and rectangle sizes, the trigger delay
  1800, experience 525 and 4250334444. A rebalance fails `telegraph-*` loudly; `experience` reads on and says so.
- The telegraph tables' own Id (an int at +0 of GeometryAttack, GeometryTrigger, SpawnObject, EffectDrivenSkill,
  MonsterMortar) is read in place: a number has no kind to contradict. Every geometry skill must find its row through
  it, and the known lines must come out, so a move is heard as a failure.
- GeometryTrigger's markers and its animation: one known skill covers either, not each.
- The plugin's compiled row offsets (`GameLayout`, used without `dat-columns.json`) are judged by the table's row size
  only: two columns swapped inside the same row size are not seen. With the file they are not used.
- The data bundles' own headers, and the `.tdt`, `.xml` and `.ui` files: `.ui` is parsed, not pattern-matched, and its
  catalog has a count minimum; the others are read for names only.
- Item bases: the classes a character wears or wields are a named list (`ItemBaseColumns.Equippable`); a class a patch
  adds is taken by its bases' folder (`IsWorn`) and named on the step's line (`classes taken by their folder: …`): add it there. The level and the three defences are judged by four known
  bases (`ItemBaseColumns`), not row by row.
- Modifier texts: the catalog copies every line of the file, but the plugin applies only the handlers and place formats
  it knows (`ModTextVariation.Arithmetic`); a line with a new one is not told, and nothing says so at start-up.
- Gem requirements by level: GrantedEffectsPerLevel has a level (+0x10) and a float that rises with it (+0x6C); what the
  float means was not verified against the game, so `gems.json` does not carry it.

### New acts (1.0, Acts 5 and 6)

The new areas' place banners are named by the `rooms` step with no hand work. Their map cues are not: `config/game-news.txt` lists
the new `maphints` keys (`area:` for each new area, `object:` for trail-named objects, `script:`), and each area is swept with
`tools/research/topology/cues.py` for rows of `catalog/map-hints.json` ([map hints, patch day](research/map-hints.md#patch-day)).

### New class mechanics (1.0: Duelist, Shadow, reworked minions)

Stances, Stealth, Darkness, Shades, traps, the Squire and the Hounds are not mapped to a hand list: named buffs, `current_`/`maximum_`
stat pairs and limits reach the plugin by themselves, but a stat or limit with no `Announcements.ClassMechanics` row is only logged
and a stance buff that flips often is silenced by `SteadyBuffs` (Stealth: [class mechanics 8.5](research/class-mechanics.md)). Between steps 2 and 5 of the window, read the new
`class-mechanics.json` and the snapshot report for them with the checklist in
[class mechanics section 8.3](research/class-mechanics.md#83-friday-morning-offline-before-the-servers-open).

### The 1.0 window (2026-12-11)
The realms close on Fri 2026-12-11 at 07:00 UTC and the patch downloads from then; servers open at 19:00 UTC. For twelve
hours the 1.0 files are on disk and the game cannot be played, so everything read from the files is checked and fixed before
anyone plays. What 1.0 changes against the plugin: [1.0 preparation](research/patch-1.0-prep.md).

1. When Steam has finished (`steamapps/appmanifest_2694490.acf`: `buildid` equals `TargetBuildID`, `BytesToDownload` equals
   `BytesDownloaded`), with the game closed: `pwsh tools/Check-Patch.ps1` (section 2 below: copy of the exe, patterns, code
   fields, semantic rules, exe names).
2. `Poe2Access.exe data "<game folder>"` from the development host's `bin/` (the mod stopped): every data step without the
   game; it prints the failed steps and exits 0 when none failed. Fix what `Poe2Access.log` and `game-data-failed.txt` say,
   with `dat-kinds`, until it exits 0.
   Then what the patch changed in the catalogs, and which of the plugin's literals it broke: `py -I -X utf8 tools/research/gamedata/catalogdiff.py D:\code\decompilers\projects\poe2-research\builds\26744644\catalog <the new dist/Poe2Access/app/GameData/catalog> <report folder>` (6 s; read `mod-references.txt` first, then `summary.txt` and the passive-tree, endgame, gems, boss-mechanics and area-names reports; [readme](../tools/research/gamedata/README.md)).
3. Regenerate `exe-names.txt` and `path-names.txt` (AGENTS rule 29) and run the tests.
   If GGG has published the 1.0 tree (`github.com/grindinggear/poe2-skilltree-export`, `data.json`, a "preview" commit
   before launch): `py -I tools/research/tree/compare_tree.py <data.json> <the new passive-tree.json>` judges the
   `passive-tree` step against it (nodes, Ids, kinds, English names, links, class starts) and lists the multiple-choice
   nodes; on 0.5.5 the two agree on all 5,152 nodes.
4. The new keys, as the plugin would write them to `config/game-news.txt` on its first attach: `dotnet run --project
   tests/Poe2Accessibility.Tests -c Release -- game-news <the repository's catalog/game-keys.txt> <the host's new catalog
   folder> <report>` (each new key with its note, each table's count). New areas to `cues.py`, new bosses' skills to the
   boss mechanics and dodge timing, removed names to their rules.
5. What the patch changed, file by file: a snapshot of the new files beside the one made before it
   (`D:\code\decompilers\projects\poe2-research\builds\26744644\`, 0.5.5, made 2026-12-08): build
   `tools/research/gamedata/dumper`, then in a folder `builds\<new build id>\`: `LIST=2 dumper.exe "<game>" .` (sizes.tsv)
   and `EXTS="$(cat ../26744644/dump-exts.txt)" BIN=1 dumper.exe "<game>" files ""` (about 1.8 GB of every non-media
   file), then `py -I tools/research/gamedata/snapdiff.py <old> <new> <report>`: files added, removed and changed by kind,
   tables whose rows or row size changed (a row size change moves columns), and per table the texts added and removed
   (`clientstrings` is the UI's text: the Death Recap's and the league's screens are described there before they can be
   opened). A snapshot is only possible before the patch overwrites the files: make one before every patch.
   Then the UI itself, before any screen can be opened ([tools](../tools/README.md#uinamespy--which-ui-names-a-patch-changed)):
   `py -B -I tools/exe_reader/uinames.py diff <old exe> <new exe> <report>` (section 1: the control names the mod matches that
   the new exe lost, with the likeliest new name; section 2: clusters of new names that are new screens, to design their readers
   from) and `py -B -I tools/exe_reader/uinames.py ui-diff <old>/files <new>/files <report>` (the `.ui` files: elements added,
   removed, renamed per file). Run on the archived 0.5.x builds, consecutive pairs give 0 to 40 added names (0 on the hotfixes),
   the first against the last 39 added and 7 removed (the Archon of Corruption, hideout submission and Endgame hideout names).
   Then the panels themselves: `py -B -I tools/exe_reader/uinames.py skeleton-diff <old exe> <new exe> <report>` (about a
   minute; `skeleton-report.md`): section 1 is each new panel with its controls in code order, the calls they go to and the
   panels that build it (the Death Recap, the Conquerors' stronghold, troops and commanders screens, the hotswap input
   options should be there), section 3 what changed in the inventory, passive tree, stash, vendor, NPC dialogue and Atlas
   panels. Give it the copies `Check-Patch.ps1` keeps (`builds\<id>\PathOfExileSteam.exe`): they sit beside the `files\`
   snapshots, so text ids read as ClientStrings. `skeleton <new exe> <report>` gives every panel of the new exe, to look one up by a control name the
   reader will meet. Its precision and blind spots: [UI skeletons](research/ui-skeletons.md).
5b. Before the servers open, the game itself (the patch installed, the mod running): it starts to the login screen without
   a realm, and the login state's UI is the same UI element struct the mod reads everywhere (`GameLayout.cs`: login dumps
   validated the text, name and child offsets). So, with the virtual pad (`tools/computer_use/README.md`): does the host
   attach and say the login screen; `layout` and `structs` (what exists before login); a `dump` of the login screen and of
   its options, if it offers them (the 1.0 input options: a setting for the hotswap); and whether a key press (the mod's,
   NVDA's) turns the login screen to the keyboard UI. A at Conectarse, even refused (realm down), judges the enabled bit
   on the login button: `Layout: enabled flag (seen flipping) where measured`, or `moved` with the new bit (field audit
   P10). What needs a character (in-game layers, entities, panels) waits for 6.
6. At 19:00 UTC: start, section 3 (`structs` twice, `layout` on each screen listed there), then the screens 1.0 changed.
   First whether a key press (the mod's, the screen reader's) turns the game's UI to the keyboard one (1.0 hotswaps input:
   `docs/research/patch-1.0-prep.md`). Then replay the 0.5.5 baseline: `D:/code/decompilers/projects/poe2-research/builds/26744644/live/`
   holds a UI dump and the mod's speech for 16 screens, recorded 2026-12-08, and its `index.txt` the exact pad commands that
   opened each; replay them, save the same files under the new build's `live/`, and compare (dumps: what each screen's tree
   lost or gained; speech: what now reads differently).

## 2. Before playing: check the new exe
`pwsh tools/Check-Patch.ps1` does this section and the log reading of the next in one list (the copy of the build, the two
exe checks, then what each log says since the mod last attached) and exits 0 when nothing needs a look. By hand:

1. Keep a copy of every build: `D:\code\decompilers\projects\poe2-research\builds\<build id>\PathOfExileSteam.exe` (the build id
   and the depot manifest are in Steam's `logs/content_log.txt`; an older build: `steam://open/console`, then
   `download_depot 2694490 2694492 <manifest>`, [how](research/exe-layouts.md#measured-on-five-builds)).
2. Run `powershell -File tools/Check-GameExe.ps1 <exe>` (2 s, the game not running): the static patterns (each must match
   once and point into writable data), `catalog/code-fields.txt`, the 80 rules of `catalog/semantic-fields.txt` and the names
   of `catalog/exe-names.txt` (`GONE`: a control or a table the patch renamed, with the source file that matches it). It exits 0
   when everything reads where it was measured. `MOVED` is a field the mod follows by itself at the start; `UNREAD`, `WRONG`
   with nothing read, or a pattern not right is what to look at before the game is started. On the five archived builds the
   patterns are right on all and the rules name the area fields that moved between them. `py -I tools/exe_reader/reader.py <exe>`
   reads 21 fields with rules of its own, as a second opinion.

## 3. After the first start: read the log
In `Plugins/Poe2Accessibility/logs/accessibility.log` look for `NOT FOUND`, `moved from`, `lost`, `FAILS` (a live invariant:
a field only the code places reads wrong on most entities), `does not match the catalog`, `Aviso de compatibilidad`, and in
`Poe2Access.log` for `threw`. Then run the dev commands (write the word to
`Plugins/Poe2Accessibility/debug/command.txt`): `structs` (the host sweep; twice, as a part lost in one sweep is said on the second), `layout` (every plugin search started 0x18 off
target: each must come back; run it at login, character creation, in town near a quest NPC, in the options, the inventory,
the passive tree and with the left trigger held), `sounds` (what played), `costs` (what the frame costs).

`game-data-partial.txt` and `Game data: ... partial` in `Poe2Access.log` list what a step left out without failing (a removed name,
a sound that plays a stand-in); read them, they are never spoken. A step `stopped, memory ...` or `... past the ... a step may take`
is a runaway: look at what the patch changed in its tables (docs/compatibility.md, "A step that runs away"), and run
`Poe2Access.exe extract drill "<game folder>"` to see the steps against longer rows.

## 4. Fixing what was lost
| What was lost | Where it lives | How to find the new value | How to confirm |
|---|---|---|---|
| A host struct field (area, entity, component, terrain) | `host/GameOffsets/Objects/**` (`[FieldOffset]`) | the search that judges it prints where it looked; `tools/computer_use/peek.py` reads memory (`hex`, `ptr`, `find`); the exe's code: [exe layouts](research/exe-layouts.md) | `structs` says intact; the feature heard live; `dotnet run --project tests/Poe2Accessibility.Tests` |
| A field the code catalog reads | also `Poe2Accessibility/catalog/code-fields.txt` (value at the current build) | update the value with the constant; a sequence that no longer hits: first `py -B -I tools/exe_reader/reanchor.py D:\code\decompilers\projects\poe2-research\builds\26744644\PathOfExileSteam.exe "<the new exe>"` (the 0.5.5 copy against the patched one, under a minute): it follows each signature's function into the new exe, reads the aligned instruction and prints `found … -> <new value>` and, on the next line, a catalog line with fresh signatures to paste as it is when sites in two functions agree, else `NOT FOUND` with each site's candidate and evidence; on the seven builds kept it never gave a wrong value and left 7 of 103 lines when all were pretended lost, lines with no second site in another function (named there) ([how it was measured](research/exe-layouts.md#re-anchoring-after-a-patch)). What it leaves, or a `found` without a catalog line: `py -B -I tools/exe_reader/signatures.py check` names it, `sites <value>` lists the instructions that use the displacement and `make <rva>` builds a new one from a function that reads the field (two from different functions; `POE2_EXE=<older exe>` checks it on each build kept); the proof of each site: `docs/research/evidence/code-fields-*.json`; afterwards make the whole catalog again from both exes with `tools/exe_reader/durable.py` ([how](research/exe-layouts.md#signatures-that-last)) | `Code fields: … moved: none`; `signatures.py check` says 0 lines the mod would not believe |
| A control found by its name (`Exe names: … gone`) | the constant named in the log's line, in the file it names (most in `Poe2Accessibility/GameLayout.cs`) | a UI dump (`dump`) of the screen shows the control's new name | the screen reads again; regenerate the list: `dotnet run --project tests/Poe2Accessibility.Tests -c Release -- exe-names <exe>` |
| A path of the game's files (`game names failed: … Path Metadata/…`) | the source file the step names | the game's files (`tools/Poe2UiExtract`), or the `entities` dev command beside the thing | the step passes; regenerate the list: `dotnet run --project tests/Poe2Accessibility.Tests -c Release -- path-names` |
| The rulesets' session, a ruleset's row, an Atlas node's fields | `GameLayout.Rulesets`, `GameLayout.AtlasNode` | each is found again by itself (`Layout: rulesets moved …`, `Atlas node … key moved …`); when said lost, the dev command `rulesets` probes the session and `dump` on the Atlas the node | `Rulesets: session …, N of this area: …`; `Atlas scan: …` with completed and accessible nodes |
| A plugin offset (UI element, UI manager, in-game layer, control kind) | `Poe2Accessibility/GameLayout.cs` | `layout` says what it found instead; a UI dump (`dump`) shows the tree | `layout` all ok |
| A dat column (names, flags, keys) | `catalog/dat-columns.json`, made by `tools/Poe2UiExtract dat-columns` | rerun the extractor on the new install; `dat-kinds <table>` lays the table out | log `Dat columns: … where measured` |
| An animation or stat id | `catalog/game-ids.txt`, made by `tools/Poe2UiExtract game-ids`, and the host's `host/GameReader/RemoteEnums/GameStats.cs`, made by `tools/Poe2UiExtract game-stats` | rerun both from the repository's root (`TheCompiledEnumAgreesWithTheCatalog` fails while they disagree) | the dodge warning and Rage read right; the dev command `charsheet` matches the character panel |
| The game state pointer, its stack and list, the in-game and loading states | `host/GameOffsets/StaticOffsetsPatterns.cs`, `GameStateOffsets.cs`; `GameStatesSearch` finds the pointer without the pattern (host log `Game states: found by search …`: the mod works, the pattern needs remaking), `GameStateLayout` and `GameStateRoles` judge the rest on every attach, and the states are counted (`the game has N states`) | `Layout: game state stack / list / in-game state …`; `Check-GameExe.ps1` | the state changes are logged at login |

### A fix without a new mod version
A host struct field or a plugin offset that the code catalog names can be set by hand for one game build in
`Plugins/Poe2Accessibility/config/layout-overrides.txt` (the updater keeps `config/`), then `Poe2Access.exe restart`:

```
build 78440792                               # the game exe's size in bytes: lines count only for that build
AreaInstanceOffsets:PlayerInfo 0x5B8 0x5C0   # Struct:Field (dotted for nested structs), where the mod has it, where this build has it
layout:SkillLevelKey 0x58 0x60              # a GameLayout offset by its code-catalog name
layout:BreachEncounters 0x190 0x198         # the leagues', the fog's and the Atlas node's offsets are settable too (LayoutFields)
```

Each line is placed as the code catalog would place it: it replaces the code's reading of that field, every later field of
the struct moves with it up to the next field placed, a line whose first value is not the mod's is refused (the struct is
left as it is), and a field a live search already placed stays there. The plugin log says `Layout overrides: N for this
build …` and lists the move with the code fields (`moved: override …`). A new build ignores the lines, so put the fix into
the source afterwards.

Change one thing at a time, rebuild (`pwsh tools/build.ps1 -SkipTests`, with the host stopped: `Poe2Access.exe stop`), restart (`Poe2Access.exe restart`), and read the same log lines again. Record
what moved and why it was found or not in [surviving game updates](compatibility.md), and the new build's results beside the
earlier ones in `research/evidence/`.
