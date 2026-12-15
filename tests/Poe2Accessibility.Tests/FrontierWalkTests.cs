namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>The frontier's walks shared: one walk from the player for every goal and exit says what a walk per goal said (docs/research/performance.md).</summary>
    public static class FrontierWalkTests
    {
        private const int Width = 480, Height = 320;

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(EachGoalLeadsWhereItsOwnWayOnLeavesTheSeen), EachGoalLeadsWhereItsOwnWayOnLeavesTheSeen),
            (nameof(AWayAskedAgainFromNewGroundIsWalkedAgain), AWayAskedAgainFromNewGroundIsWalkedAgain),
        };

        private static void EachGoalLeadsWhereItsOwnWayOnLeavesTheSeen()
        {
            for (var seed = 1; seed <= 6; seed++)
            {
                var (grid, player, goals) = Halls(seed);
                var map = Visited(player);
                var places = map.Frontier(grid, Width / 2, player, 8, goals);
                for (var goal = 0; goal < goals.Length; goal++)
                {
                    var way = Visited(player).WayOn(grid, Width / 2, player, goals[goal]);
                    var alone = Visited(player);
                    alone.Frontier(grid, Width / 2, player, 8, new[] { goals[goal] });
                    var leading = alone.LeadingCells().ToList();
                    Equal(way == null, leading.Count == 0, $"seed {seed} goal {goal}: a way on, and only then ground leading there");
                    if (way is { } cell)
                    {
                        Equal(true, leading.Any(centre => MathF.Abs(centre.X - cell.X) <= 1.5f * ExplorationMap.BlockCells && MathF.Abs(centre.Y - cell.Y) <= 1.5f * ExplorationMap.BlockCells),
                            $"seed {seed} goal {goal}: the leading ground is where WayOn leaves the seen");
                        Equal(true, places.Any(place => place.LeadsTo.Contains(goal)), $"seed {seed} goal {goal}: named with the others too");
                    }
                    else
                    {
                        Equal(false, places.Any(place => place.LeadsTo.Contains(goal)), $"seed {seed} goal {goal}: no way, never named");
                    }
                }
            }
        }

        private static void AWayAskedAgainFromNewGroundIsWalkedAgain()
        {
            var (grid, player, goals) = Halls(3);
            var map = Visited(player);
            var first = goals.Select(goal => map.WayOn(grid, Width / 2, player, goal)).ToList();
            Equal(true, first.SequenceEqual(goals.Select(goal => map.WayOn(grid, Width / 2, player, goal))), "asked again from the same spot: the same ways");
            var copy = (byte[])grid.Clone();
            Equal(true, first.SequenceEqual(goals.Select(goal => map.WayOn(copy, Width / 2, player, goal))), "on a new grid of the same ground: the same ways");

            var further = player + new Vector2(ExplorationMap.SeenRadiusCells, 0);
            map.Visit(further, Width, Height);
            var fresh = Visited(player);
            fresh.Visit(further, Width, Height);
            Equal(true, goals.Select(goal => fresh.WayOn(grid, Width / 2, player, goal)).SequenceEqual(goals.Select(goal => map.WayOn(grid, Width / 2, player, goal))),
                "new ground seen: the ways of a map that never asked before");
        }

        private static ExplorationMap Visited(Vector2 player)
        {
            var map = new ExplorationMap();
            map.Visit(player, Width, Height);
            return map;
        }

        /// <summary>Halls joined by corridors at random, the player in the first, goals in halls far from it.</summary>
        private static (byte[] Grid, Vector2 Player, Vector2[] Goals) Halls(int seed)
        {
            var random = new Random(seed);
            var halls = new List<(int Left, int Top, int Right, int Bottom)>();
            for (var hall = 0; hall < 9; hall++)
            {
                var (left, top) = (2 * random.Next(2, (Width - 80) / 2), random.Next(4, Height - 60));
                halls.Add((left, top, left + (2 * random.Next(10, 35)), top + random.Next(20, 56)));
            }

            var rooms = new List<(int, int, int, int)>(halls);
            for (var hall = 1; hall < halls.Count; hall++)
            {
                // An L of corridors from the hall before, some of them missing: ground apart.
                if (random.Next(5) == 0)
                {
                    continue;
                }

                var (a, b) = (Centre(halls[hall - 1]), Centre(halls[hall]));
                rooms.Add((Math.Min(a.X, b.X), a.Y, Math.Max(a.X, b.X) + 4, a.Y + 4));
                rooms.Add((b.X, Math.Min(a.Y, b.Y), b.X + 4, Math.Max(a.Y, b.Y) + 4));
            }

            var grid = MapRadarTests.Carved(Width, Height, rooms.ToArray());
            var player = new Vector2(Centre(halls[0]).X, Centre(halls[0]).Y);
            var goals = halls.Skip(1).Select(hall => new Vector2(Centre(hall).X, Centre(hall).Y)).Where(goal => Vector2.Distance(goal, player) > ExplorationMap.SeenRadiusCells).ToArray();
            return (grid, player, goals);

            static (int X, int Y) Centre((int Left, int Top, int Right, int Bottom) hall) => ((hall.Left + hall.Right) / 4 * 2, (hall.Top + hall.Bottom) / 2);
        }
    }
}
