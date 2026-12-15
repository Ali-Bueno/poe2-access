# Performance and memory

What the host process costs, how to measure it, and what was cut (2026-12-15).

## Field numbers

`Poe2Access.log` writes one `Frames:` line a minute with CPU (% of one core) and the working set: the first place to
look. Owner's session of 2026-12-14 (Act 1, 2 h): 12-35% of one core, 1.5-2.8 ms a frame, working set 660-830 MB in
town and up to 1.6 GB for some minutes after entering big areas (Villafrey G1_12, Ogham Manor G1_15), back on leaving.

A tester's laptop (i7 14th gen, 32 GB) froze hard during heavy fights (2026-12-15). Not the mod: a user-mode process
using under 2 GB cannot hang Windows; PoE2 has many such reports of its own (loading screens, CPU at 100%; players
report relief from the game's multithreading option off or fewer cores), and 13th/14th gen HX laptops have unresolved
instability reports.

## How to measure

- Live heap by type: `dotnet tool install -g dotnet-gcdump`, then `dotnet-gcdump collect -p <host pid>` and
  `dotnet-gcdump report <file>` (it collects first, so it shows live objects only).
- Who holds an array: `dotnet-dump collect -p <pid> --type Heap`, then `dotnet-dump analyze` with
  `dumpheap -min 5000000` and `gcroot <address>` (no collection first: rootless arrays are garbage awaiting one).
- Offline, no game: a scratch console app compiling the tests project's sources runs a loader or an area computation
  on the real grids in the play copy's `debug/terrain-*.walkable` and reads `GC.GetTotalAllocatedBytes` /
  `GC.GetTotalMemory(true)` around it.

## What was cut (2026-12-15)

| Where | Before | After |
|---|---|---|
| Bundle buffers after the game data is regenerated (`BundleBuffers.Drop`) | 450 MB kept all session after each patch | freed |
| Catalogs: only the mod's language, English and the game's language parsed (`LanguageFilter`, `Localization.Reloadable`); cosmetic icons read on first use | 289 MB | ~170 MB |
| Game sounds read on first play (`GameSounds`) | 76 MB decoded at start | only what plays |
| Game exe read through a mapped view (`MappedFile`); one pooled buffer for the memory scans (`PatternFinder`) | 86 MB array + 4 MB chunks per start | none |
| Ground pieces as labelled row runs (`WalkableRegions`) | 34 MB per rebuild, 68 ms | 0.2 MB, 8 ms |
| Grid samples reuse the one dropped (`GridSamples`) | 4 MB copy twice a second while the grid changes | reused |
| Walk steps in 16 bits, saturating (`ExplorationMap.GridWalks`) | 43 MB kept per big area | 26 MB |

Result, live in the hideout after a regeneration: live heap 146 MB (was ~356 MB, 806 MB after a patch); working set
~630 MB (was 1.34 GB after a patch, 700-830 MB otherwise), the rest being the runtime, compiled code, native libraries
and the collector's room between collections.

## Left as is

- `MapTopology.Build` allocates ~89 MB once per big area (14 bytes a cell, freed when done): its labels carry many kinds
  of ids, narrowing them is a risk for the shape announcements.
- `float[]` samples (not `short[]`): only the sounds that play are held now.
- Server/conserve-memory GC settings: a compacting collection would pause the audio mixer thread.
