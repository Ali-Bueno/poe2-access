namespace Poe2Accessibility.Services
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;

    /// <summary>How a way out of a fork stands, as a sighted player reads it off the screen and the minimap.</summary>
    public enum ForkWay
    {
        /// <summary>Not walked yet and not seen to end: the way on, as far as a look tells.</summary>
        GoesOn,

        /// <summary>A dead end a look shows whole, with nothing in it the player is after.</summary>
        DeadEnd,

        /// <summary>Its ground already seen.</summary>
        Explored,
    }

    /// <summary>
    ///     Which fork or room of the map's shape (<see cref="MapTopology"/>) is news as the player walks into it: the first
    ///     time, and again once the player went away and came back ("ya estuviste aquí": the owner, 2026-11-16, lost in Ogham
    ///     Manor, could not tell a loop walked twice); never the way the player came by. Each place keeps the name it was
    ///     given on the first visit. Away is measured from the last spot the player stood in the place, not its centre: an
    ///     open desert is one room hundreds of cells across, and a step out to a path's edge far from its centre said "Sala
    ///     1, ya estuviste aquí" while the player was only going on (the owner, 2026-11-16). Pure; docs/radar.md "Forks".
    /// </summary>
    public sealed class ForkTracker
    {
        /// <summary>A way within this angle (60°) of where the player came from is the way back.</summary>
        private const float BackCosine = 0.5f;

        private readonly float awayCells;
        private readonly Dictionary<int, (string Name, Vector2 Last, bool Away)> told = new();
        private readonly Dictionary<string, int> names = new();
        private int? inside;
        private ((int Node, string Name, bool Again) Place, Vector2 CameFrom)? owed;

        /// <param name="awayCells">Coming back to a place is news once the player went this far from where they last stood in it.</param>
        public ForkTracker(float awayCells = 2 * ExplorationMap.LookCells) => this.awayCells = awayCells;

        /// <summary>The place the player is in, as last entered; null outside any.</summary>
        public int? Inside => this.inside;

        /// <summary>How many places were told in this area.</summary>
        public int ToldCount => this.told.Count;

        /// <summary>A new area, or a new map shape: every place is news again and names start over.</summary>
        public void Reset()
        {
            this.told.Clear();
            this.names.Clear();
            this.inside = null;
            this.owed = null;
        }

        /// <summary>The place just entered keeps its line owed (a fight holds it back), with where the player came from.</summary>
        public void Owe((int Node, string Name, bool Again) entered, Vector2 cameFrom) => this.owed = (entered, cameFrom);

        /// <summary>The place whose line was held back, if the player is still in it; asked once, the line is owed no more.</summary>
        public ((int Node, string Name, bool Again) Place, Vector2 CameFrom)? TakeOwed()
        {
            var due = this.owed is { } waiting && waiting.Place.Node == this.inside ? this.owed : null;
            this.owed = null;
            return due;
        }

        /// <summary>
        ///     The place just walked into, when it is news: its name and whether it was visited before; null otherwise.
        ///     <paramref name="name"/> gives a new place its name's stem ("Cruce", "Zona con chimenea"); a stem given twice is
        ///     numbered from its second place, and a plain kind is always numbered ("Cruce 3"). A place inside a named room takes
        ///     <paramref name="room"/>'s name as it is: every fork of the chapel is the chapel.
        /// </summary>
        public (int Node, string Name, bool Again)? Enter(int? node, Vector2 player, System.Func<(string Stem, bool Numbered)> name, string? room = null)
        {
            foreach (var (id, place) in this.told.ToList())
            {
                if (id == node)
                {
                    this.told[id] = place with { Last = player };
                }
                else if (!place.Away && Vector2.Distance(player, place.Last) > this.awayCells)
                {
                    this.told[id] = place with { Away = true };
                }
            }

            if (node == this.inside)
            {
                return null;
            }

            this.inside = node;
            if (node is not { } entered)
            {
                return null;
            }

            if (this.told.TryGetValue(entered, out var known))
            {
                if (!known.Away)
                {
                    return null;
                }

                this.told[entered] = known with { Away = false };
                return (entered, known.Name, true);
            }

            var named = room;
            if (named == null)
            {
                var (stem, numbered) = name();
                var count = this.names[stem] = this.names.GetValueOrDefault(stem) + 1;
                named = numbered || count > 1 ? $"{stem} {count}" : stem;
            }

            this.told[entered] = (named, player, false);
            return (entered, named, false);
        }

        /// <summary>Kinds of map piece that are a room by themselves: a place holding one is named after it whatever else stands there.</summary>
        private static readonly string[] RoomPieces = { "ballroom", "church", "temple", "library", "courtyard", "arena", "forge", "market", "graveyard" };

        /// <summary>Pieces that may name a place, in the order that breaks a tie.</summary>
        private static readonly string[] Telling =
        {
            "stairs_down", "stairs_up", "stairs", "ramp", "bridge", "hole", "chasm", "waterfall", "gate", "door", "walkway", "platform",
            "fireplace", "organ", "statue", "well", "window", "pillar", "cell", "oven", "tomb", "ruins", "tower", "hut", "boat", "dock", "garden", "lake",
        };

        /// <summary>
        ///     The piece to name a place after: a room-piece if one stands there, else the rarest in the area of those that do
        ///     (the Manor has 37 stair pieces and 4 organ ones: "Cruce con escaleras 3" told less than "Cruce con órgano"; the
        ///     owner's run, 2026-11-16), ties by <see cref="Telling"/>; null when none stands there.
        /// </summary>
        public static string? MostTelling(IEnumerable<string> here, IReadOnlyDictionary<string, int> inArea)
        {
            var kinds = here.ToHashSet();
            return RoomPieces.FirstOrDefault(kinds.Contains) ??
                   Telling.Where(kinds.Contains).OrderBy(kind => inArea.GetValueOrDefault(kind)).ThenBy(kind => System.Array.IndexOf(Telling, kind)).FirstOrDefault();
        }

        /// <summary>A state's sides, those leading to a known place each told apart after the plain ones.</summary>
        private static IEnumerable<(ForkWay State, IReadOnlyList<string> Sides)> WithLeads(ForkWay state, IReadOnlyList<string> sides, ILookup<string, string>? leads, bool brief)
        {
            var leading = leads == null || state == ForkWay.DeadEnd ? new List<string>() : sides.Where(leads.Contains).ToList();
            var plain = sides.Except(leading).ToList();
            if (plain.Count > 0 && (!brief || state == ForkWay.GoesOn))
            {
                yield return (state, plain);
            }

            foreach (var side in leading)
            {
                yield return (state, new[] { Announcements.SideToward(side, leads![side].Distinct()) });
            }
        }

        /// <summary>The index of the way the player came by (the one nearest <paramref name="cameFrom"/>), or null when none is near it.</summary>
        public static int? WayBack(IReadOnlyList<Vector2> directions, Vector2 cameFrom)
        {
            if (cameFrom.LengthSquared() < 1e-6f)
            {
                return null;
            }

            var back = Vector2.Normalize(cameFrom);
            var best = directions.Select((direction, index) => (Index: index, Dot: Vector2.Dot(Vector2.Normalize(direction), back)))
                .OrderByDescending(way => way.Dot).FirstOrDefault();
            return directions.Count > 0 && best.Dot >= BackCosine ? best.Index : null;
        }

        /// <summary>
        ///     What to tell of a place's ways (side words, state): grouped by state, the way on first. With no way new, brief
        ///     gives one explored state with no sides ("ya explorado").
        /// </summary>
        /// <param name="leads">The known places each side leads to, as they are said; a dead end leads to none.</param>
        /// <param name="brief">Only the ways that go on, and an explored one that leads to a known place.</param>
        public static IReadOnlyList<(ForkWay State, IReadOnlyList<string> Sides)> Tell(IEnumerable<(string Side, ForkWay State)> ways, ILookup<string, string>? leads = null, bool brief = false)
        {
            // Two ways on one side: the one that goes on is what the side means ("sigue arriba… explorado arriba" told nothing).
            var all = ways.ToList();
            var onward = all.Where(way => way.State == ForkWay.GoesOn).Select(way => way.Side).ToHashSet();
            var groups = all.Where(way => way.State == ForkWay.GoesOn || !onward.Contains(way.Side))
                .GroupBy(way => way.State).OrderBy(group => group.Key)
                .Select(group => (group.Key, (IReadOnlyList<string>)group.Select(way => way.Side).Distinct().ToList())).ToList();
            if (groups.All(group => group.Key != ForkWay.GoesOn))
            {
                // Nothing new still says so: a silent fork told the player nothing, not even that it was walked (the owner,
                // 2026-12-09: "es mejor que no se calle, al menos ya sé que he explorado"). Brief in a word, full side by side.
                return brief
                    ? new List<(ForkWay, IReadOnlyList<string>)> { (ForkWay.Explored, System.Array.Empty<string>()) }
                    : groups.SelectMany(group => WithLeads(group.Key, group.Item2, leads, false)).ToList();
            }

            return groups.SelectMany(group => WithLeads(group.Key, group.Item2, leads, brief)).ToList();
        }
    }
}
