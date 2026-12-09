namespace Poe2Accessibility.Services
{
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Numerics;
    using GameReader;
    using GameReader.RemoteObjects.Components;

    public sealed partial class ForkNarrator
    {
        /// <summary>Research ("forks" dev command): the map's places by kind and ways, and the place underfoot with each way's state.</summary>
        public IReadOnlyList<string> Diagnose()
        {
            var lines = new List<string>();
            var topology = this.catalog.Topology();
            if (topology == null)
            {
                lines.Add("Forks: no map shape");
                return lines;
            }

            var counts = topology.Nodes.Select(node => (node.Kind, Ways: topology.Ways(node.Id).Count(way => !way.Nook))).ToList();
            lines.Add(string.Create(CultureInfo.InvariantCulture,
                $"Forks: {topology.Nodes.Count} places ({counts.Count(c => c.Kind == TopologyNodeKind.Junction)} junctions, {counts.Count(c => c.Kind == TopologyNodeKind.Room)} rooms, {counts.Count(c => c.Kind == TopologyNodeKind.End)} ends); " +
                $"places with 3+ ways: {counts.Count(c => c.Kind != TopologyNodeKind.End && c.Ways >= 3)}; inside {this.tracker.Inside?.ToString(CultureInfo.InvariantCulture) ?? "none"}, told {this.tracker.ToldCount}"));
            if (!Seats.Followed.TryGetComponent<Render>(out var player))
            {
                return lines;
            }

            var here = new Vector2(player.GridPosition.X, player.GridPosition.Y);
            var toWorld = Core.States.InGameStateObject.CurrentAreaInstance.WorldToGridConvertor;
            lines.Add(string.Create(CultureInfo.InvariantCulture, $"Forks: player at {here.X:0},{here.Y:0}, came from {this.cameFrom.X:0},{this.cameFrom.Y:0}, near {topology.NodeNear(here, EnterSlackCells)?.ToString(CultureInfo.InvariantCulture) ?? "none"}"));
            foreach (var node in topology.Nodes.Where(node => node.Kind != TopologyNodeKind.End).OrderBy(node => Vector2.Distance(here, node.Centre) - node.Radius).Take(6))
            {
                var ways = topology.Ways(node.Id);
                var told = string.Join("; ", ways.Select(way =>
                {
                    var side = toWorld > 0 ? Announcements.HintSides[ScreenProjection.Octant(player.WorldPosition, way.Direction * toWorld)] : "?";
                    return way.Nook ? $"{side} nook" : $"{side} {this.StateOf(topology, node.Id, way)}";
                }));
                lines.Add(string.Create(CultureInfo.InvariantCulture,
                    $"Forks: place {node.Id} {node.Kind} at {node.Centre.X:0},{node.Centre.Y:0} r {node.Radius:0}, gap {Vector2.Distance(here, node.Centre) - node.Radius:0}, piece {node.Piece}: {told}"));
            }

            return lines;
        }
    }
}
