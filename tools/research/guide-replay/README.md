# Guide replay

GuideReplay replays the exploring guide on walkable grids dumped from real maps and compares rules for where it goes
next. It runs the mod's own `ExplorationMap`, `RoutePlanner` and `NextGround` through the tests project, with a player who
follows the route at 32 cells a second, walks on past each goal while the next is worked out, and stops for a three-second
fight every 6 to 15 seconds. Searches take 100 or 250 ms and rest twice as long, as in `EntityCatalog.Unexplored`.

## Rules compared

- `before` is the guide until 2026-12-17. A place whose edge was seen while the search ran was dropped, and the frontier
  kept only its eight best-ranked places.
- `now` is the mod's `NextGround.Choose` on the mod's `Frontier`.
- `stay` keeps to the stretch of unseen ground the last goal led into while any of it is listed.
- `biglast` goes to the smallest ground first whenever the guide must go elsewhere, leaving the largest for last.

## Running it

The replay is heavy. It runs on every core but four, and on oasis1701's PC it held about 83% of a fast CPU for 3 to 5
minutes. Run it while no game is being played or tested on the PC, since a game sharing the CPU with it stutters and its
timings come out wrong.

Dump maps in the game with the dev command `terrain`, which writes `routed-<stamp>.walkable` and `terrain-<stamp>.txt` to
the plugin's `debug` folder. Then pass that folder and the stamps of the maps to replay, one dump a map.

```
dotnet build tools/research/guide-replay -c Release
dotnet tools/research/guide-replay/bin/Release/net10.0/GuideReplay.dll <debug folder> 20261211-235845 20261212-115923 20261211-200534 20261212-033518 20261126-012307 20261212-172444
```

Each map is explored from four random cells of its largest walkable ground, once for each search time, so six maps give
48 explorations a rule. The six stamps above (oasis1701's dumps of 2026-11-26 to 2026-12-12) took 5 minutes and gave
these results, quoted in [radar](../../../docs/radar.md), "Exploring guide".

```
before   walked 103614 steps, 38787 over seen ground; "Next" said 756, of them over half as far again as the nearest 325; silent 5696; small ground left 263, ground under half as far left 481; branch switches 122 (3027 steps)
now      walked 69206 steps, 16052 over seen ground; "Next" said 309, of them over half as far again as the nearest 2; silent 7736; small ground left 3, ground under half as far left 12; branch switches 9 (40 steps)
stay     walked 68849 steps, 15825 over seen ground; "Next" said 311, of them over half as far again as the nearest 3; silent 7715; small ground left 2, ground under half as far left 9; branch switches 0 (0 steps)
biglast  walked 68749 steps, 15324 over seen ground; "Next" said 308, of them over half as far again as the nearest 14; silent 7749; small ground left 1, ground under half as far left 21; branch switches 7 (7 steps)
```

Walking over seen ground is counted once 0.6 s pass with no new block seen. "Small ground left" counts hand-overs to a
place over 25 steps away while small ground lies at under a third of that walk. A branch switch is a hand-over to other
ground while larger ground of the stretch the last goal led into is still listed.
