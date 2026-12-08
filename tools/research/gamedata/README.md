# Game data research scripts

Scratch tools of the boss research of 2026-11-12 (docs/research/boss-mechanics.md §13), kept so the next boss costs
minutes instead of a new reverse-engineering pass. They are not part of the build and nothing ships from here.

- `dat.py` reads any `.datc64` table with the community column layouts (poe-tool-dev `dat-schema`, `schema.min.json`
  from https://github.com/poe-tool-dev/dat-schema/releases/latest). A layout is a hint: `Dat(name).ok()` says whether
  its row size matches this patch's (54 of the 56 tables used did on 0.5.5f, the other two were empty).
- `skill.py <GrantedEffects id>…` prints a skill's card: its kind, animation, stats with values, and the row of the
  table its `SkillID` points into (GeometryAttack, GeometryTrigger, SpawnObject, MoveDaemon, ExecuteGEAL…).
- `gealmap.py` writes `geal-map.tsv`: every GeometryAttack row that has an ExecuteGEAL, with the objects it acts on and
  the commands it runs on them and on its caster. `geal-map.tsv` here is that table for patch 0.5.5f.

They expect, beside this folder's parent as they were run: `dat/data_balance_<table>.datc64` (the tables under
`data/balance/` of the game's bundles, dumped with a scratch bulk dumper that was not kept) and
`schema_dl/schema.min.json`. Set `S` in `dat.py` to the folder that holds both.

## The census of every boss (2026-11-12)

- `cards.py` (with `scripts.py`, `armidx.py`, `summary.py`) builds, in about 20 s from the local dumps, one card per
  fight (`census/cards/*.txt`: skills, ExecuteGEAL rows, adds, objects with their components and states, own states and
  handlers, lines, linked buffs, the arena room) and `census/mechanics.tsv`: one row per (fight, mechanic) with its class,
  what the player must do, the evidence, the run-time signal and the catalog line. `census/content.txt` lists the
  fights by content group. The classes and their data signatures: docs/research/boss-mechanics.md §14. The shipping
  extractor applies the tightened rules itself (`tools/Poe2UiExtract/BossCensus*.cs`, §15); these scripts stay the research view.
- `dumper/` is the bulk dumper the dumps were made with (`dumper <gameDir> <outDir> <path prefix>…`, extensions in the
  `EXTS` environment variable, `BIN=1` for binary files such as the `.datc64` tables; `LIST=1` writes `all.txt`, every bundled path, and nothing else); `LIST=2` writes `sizes.tsv`, every bundled path with its size). The scripts expect, in the folder
  `S` of `dat.py`: `dat/` (tables), `ot/` (scripts), `armall/` (rooms), `all.txt` (every bundled path) and
  `schema_dl/schema.min.json`. Regenerate the census after a patch that adds bosses.

## The unwarned boss attacks (2026-11-21)

- `audit/gaps.py <dump with dat/ and schema_dl/> <folder of dumped .arm rooms>` reads the census cards and the shipped
  catalog (`hit-times`, `telegraph-skills`, `telegraph-effects`, `hazards`, `boss-mechanics`) and writes `audit/attacks.tsv`
  (every damaging skill of every fight's boss, forms, adds and helpers, with each warning path the plugin has for it, its
  size against the arena, delays and flags), `audit/gaps.tsv` (the rows with a gap, scored) and `audit/classes.tsv` (fights
  and skills per gap class). It replays the plugin's own rules (the dodge kind from `DodgeThreats.cs`'s word lists, the
  long-blast stem rule, own-area lookup by the acting skill's id), so a rule change there needs a rerun here.

## The Trial's "find the exit" rooms (2026-11-12)

- `trial-rooms/armlinks.py` reads a room's `.arm`: its objects in order, each one's variables, and the links between them
  (`<from> <to> "<label>"`); `rules2.py` checks that a door's levers are told by the pillar its indicators draw; `table.py`
  writes `find_the_exit_rooms.tsv`. `wiring_by_room.txt` is every lever, indicator and door of the 28 rooms for 0.5.5f.
  They expect the Trial's terrain files dumped beside them (`dumper <gameDir> <out> metadata/terrain/gallows/leagues/sanctum/`,
  `EXTS=.arm`). What they showed: docs/research/trials-and-campaign.md §1.6.

## League mechanics (2026-11-14)

- `leagues/` (set `POE_DUMP` to a dump with `dat/`, `allot/` = every `metadata/**/*.ot`, `schema_dl/`): `otsum.py <regex>` prints a
  one-card summary of each matching `.ot` (components, states, handlers), `texts.py strings|buffs <regex>` the en / es ClientStrings or
  BuffDefinitions rows. What they showed: docs/research/league-mechanics.md.

## The Trial of Chaos rooms (2026-11-14)

- `ultimatum/rooms.py <dump folder>` lists each G3_10 encounter room's objective objects, the exit lever and the escort path, in cells
  from the arrival point (rooms dumped with `EXTS=.arm dumper <gameDir> <out> metadata/terrain/gallows/act3/3_10/rooms/`). What it
  showed: docs/research/trial-of-chaos.md §3.

## Snapshots and what a patch changed (2026-12-08)

A patch overwrites the files, so what it changed can only be seen against a copy made before it. A snapshot is a build's
folder under `D:\code\decompilers\projects\poe2-research\builds\<build id>\` (beside the copy of its exe): `sizes.tsv`
(`LIST=2`) and `files/` (`BIN=1` with the extensions of `dump-exts.txt`: every kind but textures, meshes, materials and audio,
about 2.1 GB and 196,000 files for 26744644, made in a few minutes). `snapdiff.py <old> <new> <report>` (58 s) writes what
changed: files by kind, tables whose rows or row size changed, and per table the rows added, removed or reworded, by Id
([patch day](../../../docs/patch-day.md)). The first snapshot is 26744644 (0.5.5, the last build before 1.0).

## What a patch changed in the catalogs (2026-12-08)

`catalogdiff.py <old catalog folder> <new catalog folder> <report folder>` compares two folders of what `Poe2Access.exe data`
writes (the 0.5.5 catalogs are kept at `D:\code\decompilers\projects\poe2-research\builds\26744644\catalog\`; the new ones
are in `dist/Poe2Access/app/GameData/catalog`). Run it as `py -I -X utf8 catalogdiff.py ...` (about 6 s on the 48 MB).
It writes `summary.txt` (per catalog: records added, removed, changed; files added or gone), one `<name>.txt` per changed
catalog and `mod-references.txt`.

- **mod-references.txt, read first.** Every string literal (3 to 200 characters, not comments, not interpolated) of
  `Poe2Accessibility/**/*.cs` and `host/**/*.cs` that the old catalogs hold (as a JSON key or value, a `|`/tab/`=`/`;`
  field of a text line) and the new ones do not: first those gone from every catalog (with `file:line`, by literal and by
  source file), then those gone from some catalogs but still in others (an area Id removed from `area-names` but kept in
  `quest-goals`). A literal can be a coincidence with a catalog word, so read each; a removed Id or name is what breaks a
  rule. A literal that is only a prefix (`"Metadata/Chests/"`) is not found in either and is not judged.
- **Each catalog's report** starts with a specific view where the generic one is unreadable, then the generic diff:
  `passive-tree` (nodes added and removed by kind with English names, renamed nodes, kind changes, links changed, class
  starts and classes, every ascendancy with its nodes and how many have no English name, so the blank Duelist and Shadow
  ones show as filled), `endgame` (the Atlas tree by graph, objectives, contents, maps, area texts), `gems` (gems added
  and removed by kind with English names, renamed, skills), `monster-names`, `spectres` (monsters by folder), `boss-mechanics`
  (bosses and mechanics added and removed), `hit-times`/`attack-reach`/`dodge-timings`/`telegraph-skills` (monsters
  added and removed), `area-names` (areas by prefix `G5_`, `G6_`...), `item-bases`, `item-names`, `ui-catalog` (screens
  and control counts).
- **The generic diff**: a dict of more than 12 keys is a table of records (added, removed, changed with the fields old ->
  new, shortened); a list of dicts is keyed by `id`, `name`, `arm`, `stats`, `key` or `screen`+`id`(+`parentId`) when
  unique, else compared as a multiset; plain lists are sets; language objects diff `en` in full and count the other
  languages (`other-languages` notes); text catalogs are keyed by the first tab, `|`, `=` or space field when unique,
  else a set of lines. Every section is cut at 300 lines.
- Tested on 0.5.5 against itself (nothing, 5 s), against a copy with hand edits (a keystone removed, a notable renamed and
  one added with a link, a gem added and removed, areas `G5_1`, `G5_2` added, `G1_1` renamed, `G4_*` removed, an Atlas node
  added and removed, a boss added, a hit time changed, buff, area and monster names a code literal uses removed), and
  against the repository's own `Poe2Accessibility/catalog` (a few hundred lines in total).
- Poorly diffed: `class-mechanics` `stats` and `limits` (live values sampled at generation, always "changed"), `rooms`
  and `places` (geometry lists, shown as whole entries), `quest-goals` `quests` (a quest is a list of lines, shown whole),
  `mod-texts` (changed records show only the English text; the other languages' changes are only counted), and
  `ui-catalog.generatedAt` (always changed).
