namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using System.Threading.Tasks;
    using GameReader;
    using GameReader.RemoteObjects.Components;
    using GameReader.RemoteObjects.States.InGameStateObjects;

    /// <summary>
    ///     The cues GGG placed on the maps (docs/research/map-hints.md): walking past one it is said once, with the side it goes
    ///     when the mod knows where it leads, what a sighted player reads off the ground. That side is the mod's own working out
    ///     by the walk (<see cref="EntityCatalog.SideToward"/>): the game's files hold no direction.
    /// </summary>
    public sealed partial class MapHintNarrator
    {
        /// <summary>A second of running is 37 cells, well inside <see cref="PassingCells"/>.</summary>
        private const int PollMs = 1000;

        /// <summary>The area's name goes first, as for discoveries (DiscoveryNarrator).</summary>
        private const int ArrivalMs = 2500;

        /// <summary>What the player sees walking by: the ground the mod counts as seen.</summary>
        private const float PassingCells = ExplorationMap.LookCells;

        /// <summary>A campaign ritual's altar, known for the whole map (Freythorn's four stood on its rooms' altars, 2026-11-23).</summary>
        internal const string AltarPath = "Leagues/Ritual/RitualRuneObject";

        /// <summary>The altar's state: 2 the fight, 3 finished, 4 its reward taken (the altar's .ot).</summary>
        internal const string AltarState = "current_state";

        /// <summary>A tile with this many closing models this near is a dead end: the three rooms that end a road hold five to nine.</summary>
        private const float BlockedCells = 160f;
        private const int BlockedCount = 3;

        private readonly EntityCatalog catalog;
        private readonly IAccessibilityOutputService output;
        private readonly MapHintTable table;
        private readonly HintTrails trails;
        private readonly Func<string> areaId;
        private readonly PluginLog log;
        private readonly MapHintMemory memory = new();
        private IReadOnlyList<MapHintRow> rows = Array.Empty<MapHintRow>();

        /// <summary>Tiles and doodads of the rows, known at arrival.</summary>
        private ConcurrentBag<(MapHintRow Row, Vector2 Cell)> spots = new();

        /// <summary>The world way a spot's drawn pointer goes (<see cref="MapHintRow.Pointing"/>), by its cell.</summary>
        private ConcurrentDictionary<Vector2, float> ways = new();

        /// <summary>What closes a goal's tile that is no way on (<see cref="MapHintRow.Blocked"/>).</summary>
        private ConcurrentBag<Vector2> blockers = new();

        /// <summary>The ritual altars, which the client lists for the whole map at arrival.</summary>
        private ConcurrentBag<Vector2> altars = new();
        private RitualProgress rituals = new();

        /// <summary>Where the boss's altar stands, once the client lists it; its rune is no ritual to send the player to.</summary>
        private Vector2? bossAltar;

        /// <summary>Objects of a row with a state whose cue was shown in this area (each effigy once).</summary>
        private readonly HashSet<uint> shownAfter = new();

        /// <summary>The altar each map's last swarm left from, by instance: back on that map its way is shown again.</summary>
        private readonly Dictionary<string, Vector2> swarmsSent = new();
        private Task? scan;
        private string instance = string.Empty;
        private string area = string.Empty;
        private long arrivedAt;
        private long lastPoll;
        private bool scanned;
        private bool trailsAdded;

        public MapHintNarrator(EntityCatalog catalog, IAccessibilityOutputService output, MapHintTable table, HintTrails trails, Func<string> areaId, PluginLog log)
        {
            this.trails = trails;
            this.catalog = catalog;
            this.output = output;
            this.table = table;
            this.areaId = areaId;
            this.log = log;
        }

        /// <summary>Say which way a cue goes, not only that it is there.</summary>
        public bool SaySide { get; set; } = true;

        /// <summary>Per frame while playing out of towns.</summary>
        public void Tick(bool playing)
        {
            var now = Environment.TickCount64;
            if (!playing || now - this.lastPoll < PollMs || !Seats.Followed.TryGetComponent<Render>(out var player))
            {
                return;
            }

            this.lastPoll = now;
            var map = Core.States.InGameStateObject.CurrentAreaInstance;
            if (map.AreaHash != this.instance || this.areaId() != this.area)
            {
                (this.instance, this.area, this.rows) = (map.AreaHash, this.areaId(), this.table.For(this.areaId()));
                (this.spots, this.blockers, this.altars, this.rituals, this.ways) = (new(), new(), new(), new(), new());
                (this.scanned, this.trailsAdded, this.scan, this.arrivedAt, this.bossAltar) = (false, false, null, now, null);
                this.trails.Reset(this.instance);
                this.pointersUsed.Clear();
                this.shownAfter.Clear();
                this.pointersUnused.Clear();
                (this.guideResumed, this.guideTrailOn) = (false, false);
            }

            if (now - this.arrivedAt < ArrivalMs)
            {
                return;
            }

            if (!this.scanned)
            {
                this.scanned = true;
                this.FindSpots(map);
            }

            if (!this.trailsAdded && this.scan is not { IsCompleted: false })
            {
                this.trailsAdded = true;
                foreach (var row in this.rows.Where(row => row.Line && row.After.Length == 0))
                {
                    var along = this.spots.Where(spot => spot.Row == row).Select(spot => spot.Cell).ToList();
                    if (along.Count > 0)
                    {
                        this.trails.Add(row, along, () => this.Goal(row));
                    }
                }
            }

            var here = new Vector2(player.GridPosition.X, player.GridPosition.Y);
            var lines = new List<string>();
            foreach (var (row, cell) in this.spots.Concat(this.AwakeSpots(map)))
            {
                if (!row.Line && Vector2.Distance(here, cell) <= PassingCells && this.memory.Note($"{this.instance}|{row.Hint}", here))
                {
                    lines.Add(this.Line(row, cell));
                }
            }

            var entries = this.catalog.Entries();
            foreach (var sign in entries.Where(entry => entry.Kind == MinimapMarks.SignKind))
            {
                var cell = new Vector2(sign.WorldX, sign.WorldY) / map.WorldToGridConvertor;
                if (Vector2.Distance(here, cell) <= PassingCells && this.memory.Note($"{this.instance}|sign|{sign.Id}", cell))
                {
                    lines.Add(this.SignLine(sign, entries));
                }
            }

            this.WatchRituals(map, here);
            this.WatchWayfinders(map);
            if (lines.Count > 0)
            {
                this.output.Say(SpeechKind.Places, string.Join(". ", lines), urgent: true); // through a fight, as discoveries
            }
        }

        /// <summary>
        ///     Each cue of the area by its spot nearest the player beyond a look (the one in sight is here, not a way), with its short
        ///     name (<see cref="Announcements.CueName"/>): the ends of ways the forks and unexplored ground name. Seen spots count: a
        ///     cue stays a reference once passed (the owner, 2026-12-06). Empty with no cues or no player.
        /// </summary>
        public IReadOnlyList<(Vector2 Cell, string Name)> NearestCues()
        {
            if (this.rows.Count == 0 || this.scan is { IsCompleted: false } || !Seats.Followed.TryGetComponent<Render>(out var player))
            {
                return Array.Empty<(Vector2, string)>();
            }

            var here = new Vector2(player.GridPosition.X, player.GridPosition.Y);
            return this.spots
                .Where(spot => spot.Row.Hint.Length > 0 && Vector2.Distance(here, spot.Cell) > ExplorationMap.LookCells)
                .GroupBy(spot => spot.Row.Hint)
                .Select(group => group.MinBy(spot => Vector2.DistanceSquared(here, spot.Cell)))
                .Select(spot => (spot.Cell, Announcements.CueName(spot.Row.Hint, spot.Row.Line)))
                .ToList();
        }

        /// <summary>What the dev command "maphints" logs: each cue found here and the side it would say from where the player stands.</summary>
        public IEnumerable<string> Diagnose()
        {
            yield return $"Map hints in {this.area}: {this.rows.Count} rows, {this.spots.Count} spots, {this.altars.Count} altars, {this.blockers.Count} blockers";
            foreach (var line in this.trails.Diagnose())
            {
                yield return line;
            }

            foreach (var group in this.spots.GroupBy(spot => spot.Row).Where(group => !group.Key.Line))
            {
                var first = group.First().Cell;
                yield return FormattableString.Invariant($"Hint {group.Key.Hint}: {group.Count()} spots, first at {first.X:0},{first.Y:0}: \"{Announcements.MapHint(group.Key.Hint, this.Side(group.Key), string.Empty)}\"");
            }
        }

        /// <summary>Tiles from the area's layout, then, off the frame, doodads: the client lists them for the whole map at arrival.</summary>
        private void FindSpots(AreaInstance map)
        {
            var (spots, blockers, altars, rows, ways) = (this.spots, this.blockers, this.altars, this.rows, this.ways);
            foreach (var row in rows.Where(row => row.Tiles.Count > 0))
            {
                foreach (var cell in map.TgtTilesLocations.Where(tile => row.Tiles.Any(part => tile.Key.Contains(part, StringComparison.OrdinalIgnoreCase))).SelectMany(tile => tile.Value))
                {
                    spots.Add((row, cell));
                }
            }

            if (rows.All(row => row.Match.Length == 0 && row.Blocked.Length == 0 && row.After.Length == 0))
            {
                return;
            }

            var (area, log) = (this.area, this.log);
            this.scan = Task.Run(() =>
            {
                try
                {
                    map.ScanSleepingEntities(_ => true, (_, entity) =>
                    {
                        var seen = entity.TryGetComponent<Animated>(out var animated) ? $"{entity.Path} {animated.ModelPath}" : entity.Path;
                        if (!entity.TryGetComponent<Render>(out var place))
                        {
                            return;
                        }

                        var cell = new Vector2(place.GridPosition.X, place.GridPosition.Y);
                        if (MapHintTable.Matching(rows, seen) is { } row)
                        {
                            spots.Add((row, cell));
                            if (MapHintTable.DrawnWay(row, seen, place.Rotation) is { } way)
                            {
                                ways[cell] = way;
                            }
                        }

                        if (rows.Any(row => row.Blocked.Length > 0 && seen.Contains(row.Blocked, StringComparison.OrdinalIgnoreCase)))
                        {
                            blockers.Add(cell);
                        }

                        if (seen.Contains(AltarPath, StringComparison.Ordinal))
                        {
                            altars.Add(cell);
                        }
                    });
                    log.Info($"Map hints in {area}: {spots.Count} spots, {altars.Count} altars, {blockers.Count} blockers");
                }
                catch (Exception ex)
                {
                    log.Warn($"Map hints: scan failed in {area}: {ex.Message}"); // the cues of this area stay silent, the rest of the mod runs on
                }
            });
        }

        /// <summary>Objects are entities the client loads near the player.</summary>
        private IEnumerable<(MapHintRow Row, Vector2 Cell)> AwakeSpots(AreaInstance map)
        {
            if (this.rows.All(row => row.Match.Length == 0))
            {
                yield break;
            }

            foreach (var entity in map.AwakeEntities.Values)
            {
                if (!entity.IsValid || !entity.TryGetComponent<Render>(out var place))
                {
                    continue;
                }

                var path = entity.Path ?? string.Empty;
                var cell = new Vector2(place.GridPosition.X, place.GridPosition.Y);
                if (MapHintTable.Matching(this.rows, path) is { } row)
                {
                    if (row.Pointing.Count > 0 && !this.ways.ContainsKey(cell) && entity.TryGetComponent<Animated>(out var animated) &&
                        MapHintTable.DrawnWay(row, $"{path} {animated.ModelPath}", place.Rotation) is { } way)
                    {
                        this.ways[cell] = way;
                    }

                    yield return (row, cell);
                }
            }
        }

        private string Line(MapHintRow row, Vector2 cell)
        {
            var line = this.WithWay(Announcements.MapHint(row.Hint, this.Side(row), this.Drawn(row, cell)), this.SaySide ? this.Goal(row) : null);
            return row.Reveals && this.catalog.HintGoal(row.Goal) is { } goal && this.catalog.Reveal(goal)
                ? $"{line}. {Announcements.Discovered(goal)}"
                : line;
        }

        private string SignLine(ScanEntry sign, IReadOnlyList<ScanEntry> entries)
        {
            var row = this.rows.FirstOrDefault(row => row.Sign.Length > 0 && Announcements.Sign(this.catalog.Localized(row.Sign)) == sign.Name);
            var named = row == null ? entries.Concat(this.catalog.AreaLandmarks()).FirstOrDefault(entry => entry.IsNamedGround && Announcements.Sign(entry.Name) == sign.Name) : null;
            var goal = row != null ? this.Goal(row) : named;
            var side = this.SaySide && goal != null ? this.catalog.SideToward(goal) : string.Empty;
            return this.WithWay(Announcements.WithSide(sign.Name, side), this.SaySide ? goal : null);
        }

        /// <summary>A cue's line with the walk to where it leads, unless that is in view already.</summary>
        private string WithWay(string line, ScanEntry? goal)
        {
            var toWorld = Core.States.InGameStateObject.CurrentAreaInstance.WorldToGridConvertor;
            return goal == null || toWorld <= 0 || this.catalog.IsSeen(new Vector2(goal.WorldX, goal.WorldY) / toWorld) ? line : $"{line}. {this.catalog.Describe(goal)}";
        }

        /// <summary>
        ///     The side a spot's drawn pointer goes on screen ("apuntan arriba a la izquierda"), empty when its model has none. Logged
        ///     with the bearing to the cue's goal, to learn whether the spears point at the boss (map-hints.md).
        /// </summary>
        private string Drawn(MapHintRow row, Vector2 cell)
        {
            if (!this.ways.TryGetValue(cell, out var way) || !Seats.Followed.TryGetComponent<Render>(out var player))
            {
                return string.Empty;
            }

            var octant = ScreenProjection.Octant(player.WorldPosition, new Vector2(MathF.Cos(way), MathF.Sin(way)) * 1000f);
            var goal = this.Goal(row);
            var toWorld = Core.States.InGameStateObject.CurrentAreaInstance.WorldToGridConvertor;
            var bearing = goal != null && toWorld > 0
                ? MathF.Atan2((goal.WorldY / toWorld) - cell.Y, (goal.WorldX / toWorld) - cell.X) * 180f / MathF.PI
                : float.NaN;
            this.log.Info(FormattableString.Invariant($"Map hint {row.Hint} at {cell.X:0},{cell.Y:0}: drawn way {way * 180f / MathF.PI:0} deg, bearing to {goal?.Name ?? "no goal"} {bearing:0} deg"));
            return Announcements.HintSides[octant];
        }

        /// <summary>The side a cue goes, empty when it is not to be said or nothing says where it leads.</summary>
        private string Side(MapHintRow row) => this.SaySide && this.Goal(row) is { } goal ? this.catalog.SideToward(goal) : string.Empty;

        /// <summary>The place a cue leads to; null when the map does not tell.</summary>
        private ScanEntry? Goal(MapHintRow row)
        {
            if (row.Goal.Length == 0)
            {
                return null;
            }

            return row.Goal == MapHintTable.RitualGoal ? this.NextAltar() ?? this.catalog.HintGoal(MapHintTable.BossGoal)
                : row.Goal == MapHintTable.QuestGoal ? this.catalog.QuestExit()
                : this.catalog.HintGoal(row.Goal) ?? (row.GoalTile.Length > 0 ? this.OpenTile(row) : null);
        }

        /// <summary>The one tile of the goal's that nothing closes; null when none or several are open.</summary>
        private ScanEntry? OpenTile(MapHintRow row)
        {
            var toWorld = Core.States.InGameStateObject.CurrentAreaInstance.WorldToGridConvertor;
            var open = this.catalog.HintTiles(row.GoalTile)
                .Where(tile => this.blockers.Count(blocker => Vector2.Distance(blocker, new Vector2(tile.WorldX, tile.WorldY) / toWorld) <= BlockedCells) < BlockedCount).ToList();
            return open.Count == 1 ? open[0] with { Name = this.catalog.Localized(row.Goal) } : null;
        }

        /// <summary>The nearest altar not finished, the boss's left out; null without one.</summary>
        private ScanEntry? NextAltar()
        {
            var toWorld = Core.States.InGameStateObject.CurrentAreaInstance.WorldToGridConvertor;
            if (toWorld <= 0 || !Seats.Followed.TryGetComponent<Render>(out var player))
            {
                return null;
            }

            var boss = this.catalog.HintGoal(MapHintTable.BossGoal);
            var arena = this.bossAltar ?? (boss == null ? null : new Vector2(boss.WorldX, boss.WorldY) / toWorld);
            var here = new Vector2(player.GridPosition.X, player.GridPosition.Y);
            return this.rituals.Next(this.altars, here, arena) is { } cell
                ? new ScanEntry(0, ScanCategory.Encounters, Announcements.RitualAltarName, cell.X * toWorld, cell.Y * toWorld, player.WorldPosition.Z)
                : null;
        }

        /// <summary>
        ///     An altar's rune, from the awake entities: the sleeping list held Freythorn's four at arrival on 2026-11-23 but none on
        ///     2026-12-06, when the awake list had them all, and every swarm went to the boss.
        /// </summary>
        /// <summary>The ritual altar that summons the boss: its file names one (CanopyBossRitualAltar, the altar's .ot).</summary>
        private static bool IsBossAltar(Entity entity) =>
            entity.TryGetComponent<MinimapIcon>(out var icon) && MinimapMarks.IsRitualAltar(icon.IconName ?? string.Empty) &&
            (entity.Path ?? string.Empty)[((entity.Path ?? string.Empty).LastIndexOf('/') + 1)..].Contains("Boss", StringComparison.Ordinal);

        private void NoteAltar(Vector2 cell)
        {
            if (!this.altars.Any(known => Vector2.DistanceSquared(known, cell) < 1f))
            {
                this.altars.Add(cell);
            }
        }

        /// <summary>
        ///     A ritual just finished sends its swarm on: a trail from here to the next one. An object whose row names a state
        ///     shows its cue once that state is set: a burned effigy's flames lean toward the boss.
        /// </summary>
        private void WatchRituals(AreaInstance map, Vector2 here)
        {
            var rows = this.rows.Where(row => row.After.Length > 0).ToList();
            if (rows.Count == 0)
            {
                return;
            }

            foreach (var entity in map.AwakeEntities.Values)
            {
                if (entity.IsValid && entity.Path?.Contains(AltarPath, StringComparison.Ordinal) == true && entity.TryGetComponent<Render>(out var rune))
                {
                    var cell = new Vector2(rune.GridPosition.X, rune.GridPosition.Y);
                    this.NoteAltar(cell);
                    if (entity.TryGetComponent<StateMachine>(out var runeMachine) && runeMachine.States.FirstOrDefault(named => named.Name == AltarState) is { } runeState)
                    {
                        this.rituals.Rune(runeState.Value, cell);
                    }
                }

                if (entity.IsValid && IsBossAltar(entity) && entity.TryGetComponent<Render>(out var arena))
                {
                    this.bossAltar = new Vector2(arena.GridPosition.X, arena.GridPosition.Y);
                }

                if (!entity.IsValid || rows.FirstOrDefault(row => entity.Path?.Contains(row.After, StringComparison.Ordinal) == true) is not { } row ||
                    !entity.TryGetComponent<Render>(out var place) || !entity.TryGetComponent<StateMachine>(out var machine) ||
                    machine.States.FirstOrDefault(state => state.Name == (row.State.Length > 0 ? row.State : AltarState)) is not { } state)
                {
                    continue;
                }

                var altarCell = new Vector2(place.GridPosition.X, place.GridPosition.Y);
                var shown = row.State.Length > 0
                    ? state.Value != 0 && this.shownAfter.Add(entity.Id)
                    : this.rituals.Finished(entity.Id, state.Value, altarCell);
                var again = !shown && row.State.Length == 0 && state.Value >= RitualProgress.FinishedState && !this.shownAfter.Contains(entity.Id) &&
                            this.swarmsSent.TryGetValue(this.instance, out var sent) && Vector2.DistanceSquared(sent, altarCell) < 1f;
                if ((shown || again) && this.Goal(row) is { } goal)
                {
                    this.log.Info($"{(row.State.Length > 0 ? $"{row.After} {row.State}" : again ? "Back on the map of a finished ritual" : "Ritual finished")}: the {row.Hint} goes to {goal.Name}");
                    this.trails.Add(row, Array.Empty<Vector2>(), () => goal);
                    this.shownAfter.Add(entity.Id);
                    if (row.State.Length == 0)
                    {
                        this.swarmsSent[this.instance] = altarCell;
                    }
                }
            }
        }
    }
}
