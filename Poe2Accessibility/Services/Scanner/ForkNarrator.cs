namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using GameReader;
    using GameReader.RemoteObjects.Components;

    /// <summary>
    ///     Says a fork of the map's shape as the player walks into it, once an area: which ways go on, which are dead ends a look
    ///     shows whole, which are explored; never the way the player came by, and nothing when no way is new (the owner,
    ///     2026-11-16; <see cref="ForkTracker"/>, docs/radar.md "Forks"). Also the named rooms walked into, in the same line
    ///     as a fork in them ("Capilla: sigue…", <see cref="RoomTracker"/>, docs/research/rooms.md).
    /// </summary>
    public sealed partial class ForkNarrator
    {
        private const int PollMs = 250;

        /// <summary>Where the player came from is taken this far back along the walk (cells), past the fork's own ground.</summary>
        private const float TrailCells = 20f;

        /// <summary>A fork is walked into within its radius and this much more (cells).</summary>
        private const float EnterSlackCells = 2f;

        /// <summary>A map piece this much past a place's radius (cells, about a step) still stands in it.</summary>
        private const float FeatureSlackCells = 10f;

        /// <summary>
        ///     A place with more ways than the eight directions, toward at least six of them, is open ground (a desert around
        ///     rocks: "Dejas 41 caminos pendientes", 2026-11-26): named, but its ways are neither told nor kept pending.
        /// </summary>
        private const int OpenGroundWays = 8;

        private const int OpenGroundSides = 6;

        private readonly EntityCatalog catalog;
        private readonly IAccessibilityOutputService output;
        private readonly ForkTracker tracker = new();
        private readonly RoomTracker roomTracker = new();
        private MapTopology? shape;
        private Vector2 trailPoint;
        private Vector2 cameFrom;
        private long lastPoll = long.MinValue / 2;

        public ForkNarrator(EntityCatalog catalog, IAccessibilityOutputService output)
        {
            this.catalog = catalog;
            this.output = output;
        }

        /// <summary>The map pieces the tiles name, in grid cells (<see cref="PlaceNarrator.Pieces"/>).</summary>
        public Func<IReadOnlyList<(Vector2 Grid, string Kind)>>? Pieces { get; set; }

        /// <summary>The named room at a grid cell (<see cref="PlaceNarrator.RoomAt"/>).</summary>
        public Func<Vector2, NamedRoom?>? RoomAt { get; set; }

        /// <summary>
        ///     While the player goes round in circles, the nearest unexplored ground with its way, said after "ya estuviste aquí"
        ///     (the owner, 2026-11-18); null otherwise.
        /// </summary>
        public Func<string?>? WhenCircling { get; set; }

        /// <summary>Whether a place's line tells only the ways still to explore (<see cref="PlaceDetail.Brief"/>).</summary>
        public Func<bool>? Brief { get; set; }

        /// <summary>The log: a place walked into and left unsaid notes why, once per entry, for reports of a silent map.</summary>
        public Action<string>? Log { get; set; }

        /// <summary>A new area: every fork and room is news again.</summary>
        public void Reset()
        {
            this.tracker.Reset();
            this.roomTracker.Reset();
            this.ResetPending();
            this.shape = null;
            this.trailPoint = default;
            this.cameFrom = default;
        }

        /// <summary>
        ///     Per frame: says the forks (<paramref name="forks"/>) and the named rooms (<paramref name="rooms"/>) walked into.
        ///     While <paramref name="quiet"/> (place news is skipped: a fight) a fork's line is owed until it ends, if the player
        ///     is still in it, and the ways left behind meanwhile are told then (docs/radar.md "Forks").
        /// </summary>
        public void Tick(bool playing, bool forks, bool rooms, bool quiet)
        {
            var now = Environment.TickCount64;
            if (now - this.lastPoll < PollMs)
            {
                return;
            }

            this.lastPoll = now;
            if (!playing || !Seats.Followed.TryGetComponent<Render>(out var player))
            {
                return;
            }

            var here = new Vector2(player.GridPosition.X, player.GridPosition.Y);
            if (Vector2.Distance(here, this.trailPoint) > TrailCells)
            {
                this.cameFrom = this.trailPoint - here;
                this.trailPoint = here;
            }

            var topology = forks ? this.catalog.Topology() : null;
            if (topology != null && !ReferenceEquals(topology, this.shape))
            {
                this.tracker.Reset(); // node ids belong to one build
                this.ResetPending();
                this.shape = topology;
            }

            var toWorld = Core.States.InGameStateObject.CurrentAreaInstance.WorldToGridConvertor;
            if (toWorld <= 0)
            {
                return;
            }

            var named = rooms ? this.RoomAt?.Invoke(here) : null;
            var roomName = named is { } inRoom ? Announcements.RoomName(inRoom.Label) : null;
            if (quiet)
            {
                if (topology != null)
                {
                    this.EnterUnsaid(topology, here, player, toWorld, roomName);
                    this.TickPending(topology, here, player, toWorld, now, quiet: true);
                }

                return;
            }

            var roomNews = this.roomTracker.Enter(roomName != null ? named : null, here);
            var empty = Array.Empty<(ForkWay State, IReadOnlyList<string> Sides)>();
            var said = topology != null && this.Fork(topology, here, player, toWorld, roomName) is { } fork
                ? RoomTracker.Line(roomName, roomNews, (fork.Name, fork.Again), fork.Ways)
                : RoomTracker.Line(roomName, roomNews, null, empty);
            if (said is { } line)
            {
                var spoken = Announcements.Fork(line.Name, line.Again, line.Ways);
                var onward = line.Again ? this.WhenCircling?.Invoke() : null;
                this.output.Say(SpeechKind.Places, onward is null ? spoken : Announcements.Sentences(new[] { spoken, onward }));
            }

            if (topology != null)
            {
                this.TickPending(topology, here, player, toWorld, now, quiet: false);
            }
        }

        /// <summary>The fork or room of the map's shape just walked into, or the one whose line a fight held back, with the ways to tell; null with no news.</summary>
        private (string Name, bool Again, IReadOnlyList<(ForkWay State, IReadOnlyList<string> Sides)> Ways)? Fork(MapTopology topology, Vector2 here, Render player, float toWorld, string? roomName)
        {
            var entered = this.Enter(topology, here, roomName);
            var owed = this.tracker.TakeOwed();
            return entered is { } place ? this.Told(topology, place, this.CameFrom(topology, place.Node, here), player, toWorld, roomName)
                : owed is { } waiting ? this.Told(topology, waiting.Place, waiting.CameFrom, player, toWorld, roomName)
                : null;
        }

        /// <summary>A place walked into while its line cannot be said: its ways on are kept pending, and the line is owed if it has one.</summary>
        private void EnterUnsaid(MapTopology topology, Vector2 here, Render player, float toWorld, string? roomName)
        {
            if (this.Enter(topology, here, roomName) is { } place)
            {
                var cameFrom = this.CameFrom(topology, place.Node, here);
                if (this.Told(topology, place, cameFrom, player, toWorld, roomName) != null)
                {
                    this.tracker.Owe(place, cameFrom);
                }
            }
        }

        /// <summary>The fork or room of the map's shape the player stands in, when walking into it is news.</summary>
        private (int Node, string Name, bool Again)? Enter(MapTopology topology, Vector2 here, string? roomName)
        {
            var near = topology.NodeNear(here, EnterSlackCells);
            var node = near is { } id && topology.Nodes[id].Kind != TopologyNodeKind.End ? near : null;
            var room = node is { } placed && topology.Nodes[placed].Kind == TopologyNodeKind.Room;

            // A bend or a corridor through a junction is no place; a room is one whatever its ways.
            var place = room || (node is { } at && topology.Ways(at).Count(way => !way.Nook) >= 3) ? node : null;
            return this.tracker.Enter(place, here, () => Announcements.ForkName(room, this.Feature(topology.Nodes[place!.Value])), roomName);
        }

        /// <summary>Where the player came from, seen from a place's centre (cells).</summary>
        private Vector2 CameFrom(MapTopology topology, int node, Vector2 here) => this.cameFrom + (here - topology.Nodes[node].Centre);

        /// <summary>A place's line as its ways stand now, the way come by left out; its ways on are noted as pending. Null with nothing to tell.</summary>
        private (string Name, bool Again, IReadOnlyList<(ForkWay State, IReadOnlyList<string> Sides)> Ways)? Told(
            MapTopology topology, (int Node, string Name, bool Again) entered, Vector2 cameFrom, Render player, float toWorld, string? roomName)
        {
            var ways = topology.Ways(entered.Node).Where(way => !way.Nook).ToList();
            var back = ForkTracker.WayBack(ways.Select(way => way.Direction).ToList(), cameFrom);
            var told = new List<(string Side, ForkWay State)>();
            var leads = new List<(string Side, string Place)>();
            var onward = new List<Way>();
            var goals = this.catalog.KnownGoals().Select(goal => (goal.Name, Way: topology.WayToward(entered.Node, goal.Cell))).ToList();
            for (var i = 0; i < ways.Count; i++)
            {
                if (i == back)
                {
                    continue;
                }

                var way = ways[i];
                var state = this.StateOf(topology, entered.Node, way);
                var side = Announcements.HintSides[ScreenProjection.Octant(player.WorldPosition, way.Direction * toWorld)];
                told.Add((side, state));
                leads.AddRange(goals.Where(goal => goal.Way == way).Select(goal => (side, goal.Name)));
                if (state == ForkWay.GoesOn)
                {
                    onward.Add(way);
                }
            }

            var open = ways.Count > OpenGroundWays &&
                       ways.Select(way => ScreenProjection.Octant(player.WorldPosition, way.Direction * toWorld)).Distinct().Count() >= OpenGroundSides;
            // A place with no ways to tell is said only with a name of its own (a named room, a piece standing in it): a bare
            // "Zona 1" told nothing a look would (stage B, 2026-12-01).
            var named = roomName != null || this.Feature(topology.Nodes[entered.Node]) != null;
            if (open)
            {
                if (!named)
                {
                    this.Log?.Invoke($"Fork unsaid: {entered.Name} is open ground ({ways.Count} ways)");
                }

                return named ? (entered.Name, entered.Again, Array.Empty<(ForkWay, IReadOnlyList<string>)>()) : null;
            }

            if (ways.Count >= 3)
            {
                this.pending.Note(entered.Node, entered.Name, topology.Nodes[entered.Node].Centre, topology.Nodes[entered.Node].Radius, onward);
            }

            IReadOnlyList<(ForkWay State, IReadOnlyList<string> Sides)> line = ways.Count >= 3 ? ForkTracker.Tell(told, leads.ToLookup(lead => lead.Side, lead => lead.Place), this.Brief?.Invoke() == true) : Array.Empty<(ForkWay, IReadOnlyList<string>)>();
            return line.Count > 0 || named ? (entered.Name, entered.Again, line) : null;
        }

        /// <summary>The most telling map piece standing in a place, to name it by; null for none.</summary>
        private string? Feature(TopologyNode place)
        {
            var reach = place.Radius + FeatureSlackCells;
            var pieces = this.Pieces?.Invoke() ?? Array.Empty<(Vector2 Grid, string Kind)>();
            var here = pieces.Where(piece => Vector2.Distance(piece.Grid, place.Centre) <= reach).Select(piece => piece.Kind);
            return ForkTracker.MostTelling(here, pieces.GroupBy(piece => piece.Kind).ToDictionary(group => group.Key, group => group.Count()));
        }
    }
}
