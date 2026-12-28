namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using System.Threading.Tasks;
    using GameReader;
    using GameReader.RemoteObjects.Components;
    using GameReader.RemoteObjects.States.InGameStateObjects;
    using GameOffsets.Natives;
    using GameOffsets.Objects.States.InGameState;

    /// <summary>The scanner's descriptions and routes: how far and which way a listed place lies, the lost hint and the spoken labels.</summary>
    public sealed partial class EntityCatalog
    {
        /// <summary>One spoken step: about a quarter second of walking (0.5 s moved ~200 world units, 2026-10-23).</summary>
        private const float StepWorldUnits = 100f;

        /// <summary>How far (grid units) the grid's staircase may stray from a straight leg before it counts as a turn.</summary>
        private const float CornerToleranceGrid = 3f;

        /// <summary>Legs shorter than half a step are sidesteps the game's wall sliding takes care of.</summary>
        private const float MinLegGrid = 5f;

        /// <summary>A way this many degrees past the edge of the direction said last for the same target keeps that direction.</summary>
        private const double KeepDirectionDegrees = 10;

        /// <summary>
        ///     A closed barrier this near (grid cells) the line from a route's end to its target cuts the way: the beam
        ///     of TutorialBlocker3 ran 55 cells across its centre, the target snaps up to 60 cells to walkable ground.
        /// </summary>
        private const float BarrierReachCells = 30f;

        /// <summary>A route ending this near (grid cells) its target reached it, whatever stands beside.</summary>
        private const float MinBarrierGapCells = 8f;

        /// <summary>
        ///     The target described last (id and area instance), its whole route and the first direction said: asked again on
        ///     the way, the same way and direction are kept unless clearly changed (<see cref="RoutePlanner.Keep"/>).
        /// </summary>
        private (uint Id, string Area, List<Vector2>? Route, int? First) described;

        /// <summary>Closer than this a place has no side (ObjectSounds' centre distance).</summary>
        private const float HereWorld = 300f;

        /// <summary>
        ///     Where a lost player's hint comes from, in grid cells: where the way to what the objective names leaves the seen
        ///     ground, or to a boss room not found yet (the way on often lies through it), else the nearest ground that goes on.
        /// </summary>
        public Vector2? LostHintCell()
        {
            var area = Core.States.InGameStateObject.CurrentAreaInstance;
            var toWorld = area.WorldToGridConvertor;
            if (toWorld <= 0 || !Seats.Followed.TryGetComponent<Render>(out var player))
            {
                return null;
            }

            var here = new Vector2(player.WorldPosition.X, player.WorldPosition.Y);
            if (this.LostGoal(here) is not { } goal)
            {
                return this.UnexploredCells() is { Count: > 0 } onward ? onward[0] : null;
            }

            return this.WayCell(new Vector2(goal.WorldX, goal.WorldY) / toWorld, here / toWorld);
        }

        /// <summary>
        ///     Where the way to the objective (or to a boss room not found yet) leaves the seen ground, in grid cells: what a
        ///     hint in words may name. Null with no such goal, or once its ground has been seen: then nothing is lost.
        /// </summary>
        public Vector2? WayOnCell()
        {
            var toWorld = Core.States.InGameStateObject.CurrentAreaInstance.WorldToGridConvertor;
            if (toWorld <= 0 || !Seats.Followed.TryGetComponent<Render>(out var player) || !this.TryLiveGrid(out var grid, out var row))
            {
                return null;
            }

            var here = new Vector2(player.WorldPosition.X, player.WorldPosition.Y);
            return this.LostGoal(here) is { } goal ? this.explored.WayOn(grid, row, here / toWorld, new Vector2(goal.WorldX, goal.WorldY) / toWorld) : null;
        }

        /// <summary>The hint in words for a lost player: "Hint: the way goes on, 40 steps, up 3, then right".</summary>
        public string DescribeWayOn(Vector2 cell)
        {
            var toWorld = Core.States.InGameStateObject.CurrentAreaInstance.WorldToGridConvertor;
            var height = Seats.Followed.TryGetComponent<Render>(out var player) ? player.WorldPosition.Z : 0f;
            var block = (uint)(((int)cell.Y / ExplorationMap.BlockCells) << 15) + (uint)((int)cell.X / ExplorationMap.BlockCells);
            return this.Describe(new ScanEntry(UnexploredIdBase + block, ScanCategory.Unexplored, Announcements.WayOnHint, cell.X * toWorld, cell.Y * toWorld, height));
        }

        /// <summary>What a lost player is led toward: what the objective names, else the nearest boss room not found yet.</summary>
        private ScanEntry? LostGoal(Vector2 here)
        {
            this.Entries();
            float Away(ScanEntry entry) => Vector2.Distance(here, new Vector2(entry.WorldX, entry.WorldY));
            return KeyPedestals.FirstGoal(this.questTargets) ??
                   this.AreaLandmarks().Where(entry => entry.Kind == MinimapMarks.BossRoomKind && !this.sighted.Contains(entry.Id)).OrderBy(Away).FirstOrDefault();
        }

        /// <summary>The place a map hint leads to, seen or not: the nearest boss room, or an exit or named place by its English label.</summary>
        public ScanEntry? HintGoal(string label)
        {
            if (label != MapHintTable.BossGoal)
            {
                var name = this.landmarks.Localize(label);
                return this.Entries().Concat(this.AreaLandmarks()).FirstOrDefault(entry => entry.IsNamedGround && string.Equals(entry.Name, name, StringComparison.OrdinalIgnoreCase));
            }

            return Seats.Followed.TryGetComponent<Render>(out var player)
                ? this.AreaLandmarks().Where(entry => entry.Kind == MinimapMarks.BossRoomKind).OrderBy(entry => Distance(player.WorldPosition, entry)).FirstOrDefault()
                : null;
        }

        /// <summary>The area's tiles of an English label, seen or not.</summary>
        public IReadOnlyList<ScanEntry> HintTiles(string label)
        {
            var name = this.landmarks.Localize(label);
            return this.AreaLandmarks().Where(entry => string.Equals(entry.Name, name, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        /// <summary>An English label as the game says it.</summary>
        public string Localized(string label) => this.landmarks.Localize(label);

        /// <summary>The game has shown this place on the map: the scanner lists it from now on. False when it was known.</summary>
        public bool Reveal(ScanEntry place) => this.sighted.Add(place.Id);

        /// <inheritdoc cref="SideToward(Vector2)"/>
        public string SideToward(ScanEntry place) =>
            Core.States.InGameStateObject.CurrentAreaInstance.WorldToGridConvertor is > 0 and var toWorld
                ? this.SideToward(new Vector2(place.WorldX, place.WorldY) / toWorld)
                : string.Empty;

        /// <summary>
        ///     The side a place lies on by the walk, in words, not the straight line: empty with no player or when the player stands
        ///     there. A map hint's direction: "a la derecha".
        /// </summary>
        public string SideToward(Vector2 goal)
        {
            var toWorld = Core.States.InGameStateObject.CurrentAreaInstance.WorldToGridConvertor;
            if (toWorld <= 0 || !Seats.Followed.TryGetComponent<Render>(out var player))
            {
                return string.Empty;
            }

            var here = new Vector2(player.WorldPosition.X, player.WorldPosition.Y);
            var offset = (this.WayCell(goal, here / toWorld) * toWorld) - here;
            return offset.Length() < HereWorld ? string.Empty : Announcements.HintSides[ScreenProjection.Octant(player.WorldPosition, offset)];
        }

        /// <summary>Where the way to a cell leaves the seen ground, or the cell when no unseen ground leads there.</summary>
        private Vector2 WayCell(Vector2 goal, Vector2 from) =>
            this.TryLiveGrid(out var grid, out var row) ? this.explored.WayOn(grid, row, from, goal) ?? goal : goal;

        /// <summary>
        ///     "Clearfell Encampment, 116 steps, down 3, then left": the length of the walkable route, the leg to walk
        ///     now and where it turns next, so the player knows when to turn instead of walking past the corner (a
        ///     wall between the player and the target is walked around, not into); the straight line, marked "no
        ///     route", when the grid has no way there.
        /// </summary>
        public string Describe(ScanEntry entry) => this.Describe(entry, out _);

        /// <summary>Straight-line world distance from the player to the entry; null without a player position.</summary>
        public float? DistanceTo(ScanEntry entry)
        {
            return Seats.Followed.TryGetComponent<Render>(out var player)
                ? Vector2.Distance(new Vector2(player.WorldPosition.X, player.WorldPosition.Y), new Vector2(entry.WorldX, entry.WorldY))
                : null;
        }

        /// <inheritdoc cref="LandmarkTable.HonourLabel"/>
        public string HonourLabel => this.landmarks.HonourLabel;

        /// <inheritdoc cref="LandmarkTable.WaterLabel"/>
        public string WaterLabel => this.landmarks.WaterLabel;

        /// <inheritdoc cref="LandmarkTable.UnallocatedLabel"/>
        public string UnallocatedLabel => this.landmarks.UnallocatedLabel;

        /// <summary>The red notice of a passive the game will not allocate now, in the client's language.</summary>
        public string RequirementsUnmetLabel => this.landmarks.RequirementsUnmetLabel;

        public string PinLevelLabel => this.landmarks.PinLevelLabel;

        public string PinTownLabel => this.landmarks.PinTownLabel;

        /// <summary>The map legend's word for a world map picture, empty for none (<see cref="LandmarkTable.MapLegendWord"/>).</summary>
        public string MapLegendWord(string picture) => this.landmarks.MapLegendWord(picture);

        /// <summary>
        ///     How far the walk to each entry is, in world units (infinite with no way there), searched off the frame thread:
        ///     a search crosses a Trial floor in a third of a second. Null without a player or a grid.
        /// </summary>
        public Task<float[]>? WalksTo(IReadOnlyList<ScanEntry> entries)
        {
            var gridSize = Core.States.InGameStateObject.CurrentAreaInstance.WorldToGridConvertor;
            if (gridSize <= 0 || !Seats.Followed.TryGetComponent<Render>(out var player) || !this.TryLiveGrid(out var grid, out var row))
            {
                return null;
            }

            var start = new Vector2(player.WorldPosition.X, player.WorldPosition.Y) / gridSize;
            var goals = entries.Select(entry => new Vector2(entry.WorldX, entry.WorldY) / gridSize).ToList();
            return Task.Run(() => goals.Select(goal => RoutePlanner.FindRoute(grid, row, start, goal) is { } route ? RoutePlanner.Length(route) * gridSize : float.PositiveInfinity).ToArray());
        }

        /// <inheritdoc cref="Describe(ScanEntry)"/>
        /// <param name="cut">The phrase says the way stops short or a closed barrier cuts it.</param>
        public string Describe(ScanEntry entry, out bool cut) => this.Describe(entry, out cut, out _);

        /// <param name="longWay">The way is cut only because the search ran out of budget (<see cref="WayCuts"/>).</param>
        public string Describe(ScanEntry entry, out bool cut, out bool longWay)
        {
            cut = false;
            longWay = false;
            var area = Core.States.InGameStateObject.CurrentAreaInstance;
            if (!Seats.Followed.TryGetComponent<Render>(out var player))
            {
                return BossLifts.SpokenName(entry);
            }

            var name = BossLifts.SpokenName(entry);
            var origin = player.WorldPosition;
            var gridSize = area.WorldToGridConvertor;
            var timer = System.Diagnostics.Stopwatch.StartNew();
            var grid = this.WalkableGrid(area);
            var row = area.TerrainMetadata.BytesPerRow;
            var start = new Vector2(origin.X, origin.Y) / gridSize;
            var goal = new Vector2(entry.WorldX, entry.WorldY) / gridSize;
            // One search for both: the whole way, or the ground as close as it goes.
            var route = RoutePlanner.FindRoute(grid, row, start, goal, true, out var whole, out var spent);
            var earlier = this.described.Id == entry.Id && this.described.Area == area.AreaHash ? this.described : default;
            if (route != null && whole)
            {
                route = RoutePlanner.Keep(earlier.Route, route, start, grid, row);
            }

            var partial = false;
            var atDoor = false;
            if (!whole)
            {
                // No way all the way (a gate the quest opens, a bridge out of the grid): the legs lead as close as the
                // ground goes, like the guide beacon; the distance stays the straight line.
                // Cut however near the cut the player stands; a part shorter than a step leaves no leg to walk.
                // A shut door asked for is where the way ends, not what cuts it ("the way stops short" of the treasury, 2026-12-12).
                atDoor = route is { Count: > 0 } && this.doors.EndsAt(route[^1], goal, gridSize);
                partial = route != null && !atDoor;
                route = route is { Count: > 1 } && RoutePlanner.Length(route) * gridSize >= StepWorldUnits ? route : null;
            }

            // A target inside a wall snaps to the nearest walkable cell, which can lie on this side of a closed barrier
            // (the Riverbank exit behind the boss's gate read as a full route): the way stops at the barrier.
            var barrier = route is { Count: > 0 } && entry.Kind != "barrier" && BarrierBetween(this.ClosedBarriers(), route[^1], goal);
            partial |= barrier;
            longWay = WayCuts.Of(partial, barrier, spent) == WayCut.Long;

            this.log.Debug($"Route to {entry.Name}: {(route == null ? "none" : $"{route.Count} cells")} in {timer.ElapsedMilliseconds} ms from cell ({start.X:F0},{start.Y:F0}) to ({goal.X:F0},{goal.Y:F0})");
            if (route == null && this.log.Verbose)
            {
                // Research only: a third search over the grid as loaded (up to ~300 ms on the frame thread).
                var loaded = area.GridWalkableData;
                var fromLoaded = loaded.Length == grid.Length ? RoutePlanner.FindRoute(loaded, row, start, goal) : null;
                this.log.Debug($"No route to {entry.Name}: grid {grid.Length} bytes, {row} per row; start {start} walkable={RoutePlanner.IsWalkable(grid, row, (int)start.X, (int)start.Y)}, goal {goal} walkable={RoutePlanner.IsWalkable(grid, row, (int)goal.X, (int)goal.Y)}; the grid as loaded {(fromLoaded == null ? "has none either" : $"has one of {fromLoaded.Count} cells")}");
            }

            var length = route == null || partial ? Distance(origin, entry) : RoutePlanner.Length(route) * gridSize;
            var steps = (int)Math.Round(length / StepWorldUnits);
            if (steps < 1)
            {
                return Announcements.ScanEntry(name, 0, string.Empty, 0, null, true);
            }

            var (alongX, alongY) = ScreenProjection.Axes(origin);
            int DirectionOf(Vector2 delta) => StickDirection.Octant(alongX, alongY, delta.X, delta.Y, earlier.First, KeepDirectionDegrees);
            var legs = route == null
                ? new List<(int Direction, float Length)>()
                : RoutePlanner.Legs(RoutePlanner.Corners(route, CornerToleranceGrid), DirectionOf, MinLegGrid);
            this.described = (entry.Id, area.AreaHash, whole ? route : null, legs.Count > 0 ? legs[0].Direction : null);
            cut = partial;
            if (legs.Count == 0)
            {
                // Standing at the cut (no leg left to walk): the straight line, still said as cut, not "no route".
                return Announcements.ScanEntry(name, steps, Announcements.StickDirections[DirectionOf(goal - start)], 0, null, route != null || atDoor, partial, barrier, longWay);
            }

            var legSteps = Math.Max(1, (int)Math.Round(legs[0].Length * gridSize / StepWorldUnits));
            var then = legs.Count > 1 ? Announcements.StickDirections[legs[1].Direction] : null;
            // The straight line first when the walk goes round: it is where the place's sound comes from.
            var line = Vector2.Distance(start, goal);
            var straight = StickDirection.Octant(alongX, alongY, goal.X - start.X, goal.Y - start.Y);
            var around = !partial && route != null && StickDirection.GoesAround(legs[0].Direction, straight, RoutePlanner.Length(route), line)
                ? Announcements.StickDirections[straight]
                : null;
            return Announcements.ScanEntry(name, steps, Announcements.StickDirections[legs[0].Direction], legSteps, then, true, partial, barrier, longWay, around);
        }

        /// <summary>The area's named tiles and boss arenas, seen or not (the "scan" dev command).</summary>
        public IReadOnlyList<ScanEntry> AreaLandmarks() =>
            Seats.Followed.TryGetComponent<Render>(out var player)
                ? this.TileLandmarks(Core.States.InGameStateObject.CurrentAreaInstance, player.WorldPosition.Z).ToList()
                : Array.Empty<ScanEntry>();
    }
}
