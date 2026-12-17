namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>
    ///     Where the exploring guide goes on to: the branch the player is in is finished before another part of the map
    ///     (Valley of the Titans, user `oasis1701`, 2026-12-17: "Next: Unexplored ground, 104 steps" with large ground 18 steps ahead).
    /// </summary>
    public static class NextGroundTests
    {
        private const float Beside = 2 * ExplorationMap.SeenRadiusCells;

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(GroundAheadStaysTheNextThoughItsEdgeWasSeenDuringTheSearch), GroundAheadStaysTheNextThoughItsEdgeWasSeenDuringTheSearch),
            (nameof(ASmallPlaceMuchNearerIsFinishedBeforeLeaving), ASmallPlaceMuchNearerIsFinishedBeforeLeaving),
            (nameof(AShutDoorOnSeenGroundIsGoneOnTo), AShutDoorOnSeenGroundIsGoneOnTo),
            (nameof(SmallGroundBesideThePlayerIsListedThoughLargerGroundFillsTheList), SmallGroundBesideThePlayerIsListedThoughLargerGroundFillsTheList),
        };

        private static void GroundAheadStaysTheNextThoughItsEdgeWasSeenDuringTheSearch()
        {
            const int width = 2000, height = 400;
            // A long corridor between two large halls; the player walked it from the west and goes on east.
            var grid = MapRadarTests.Carved(width, height, (4, 4, 300, 396), (300, 180, 1300, 220), (1300, 4, 1900, 396));
            var map = new ExplorationMap();
            for (var x = 400; x <= 990; x += 10)
            {
                map.Visit(new Vector2(x, 200), width, height);
            }

            var places = map.Frontier(grid, width / 2, new Vector2(990, 200), 8);
            var ahead = places.Single(place => place.Cell.X > 990);
            var behind = places.Single(place => place.Cell.X < 990);
            map.Visit(new Vector2(1010, 200), width, height); // the player walks on while the search runs
            Equal(true, map.IsSeen(ahead.Cell) && !map.IsSeen(behind.Cell), "the edge ahead was seen meanwhile, the one far behind was not");
            Equal(UnseenSize.Large, ahead.Size, "nearly all of the ground ahead is still unseen");

            var next = Next(new[] { Entry(1, ahead.Cell, ahead.Steps), Entry(2, behind.Cell, behind.Steps) }, new Vector2(1000, 200));
            Equal(1u, next, "on along the corridor, not back across the map");
        }

        private static void ASmallPlaceMuchNearerIsFinishedBeforeLeaving()
        {
            var small = Entry(1, new Vector2(300, 0), 300, ExplorationMap.SmallKind);
            Equal(1u, Next(new[] { small, Entry(2, new Vector2(900, 0), 900) }), "a small room near, the rest far: the room first");
            Equal(1u, Next(new[] { small, Entry(2, new Vector2(400, 0), 400) }), "a little nearer: still the room");
            Equal(2u, Next(new[] { small, Entry(2, new Vector2(250, 0), 250) }), "the ground that goes on nearer: that first");
            var nook = Entry(3, new Vector2(170, 0), 170, ExplorationMap.PocketKind);
            Equal(2u, Next(new[] { nook, Entry(2, new Vector2(900, 0), 900) }), "a nook is never gone to");
            var gate = Entry(4, new Vector2(170, 0), 170, ExplorationMap.BarrierGroundKind);
            Equal(2u, Next(new[] { gate, Entry(2, new Vector2(900, 0), 900) }), "a gate waits for the open ground, as before");
        }

        private static void AShutDoorOnSeenGroundIsGoneOnTo()
        {
            var door = Entry(1, new Vector2(400, 0), null, ClosedDoors.Kind);
            Equal(1u, Next(new[] { door, Entry(2, new Vector2(500, 0), 500, ExplorationMap.SmallKind) }), "a door stands on seen ground and is still to try");
            Equal(2u, Next(new[] { door, Entry(2, new Vector2(180, 0), 180, ExplorationMap.SmallKind) }), "a small place much nearer than the door first");
            Equal(true, BarrierGround.SaysNext(false, ClosedDoors.Kind), "the guide stops at a door, so a door is named however near");
        }

        /// <summary>
        ///     The Titan Grotto, 2026-12-17: eight stretches of larger ground across the map filled the list, and the small ground
        ///     of the boss room beside the player was left out of it, so the guide said "Next: Unexplored ground, 297 steps".
        /// </summary>
        private static void SmallGroundBesideThePlayerIsListedThoughLargerGroundFillsTheList()
        {
            const int width = 1400, height = 400;
            // A hall; west a short corridor to a small room; east a corridor, already walked, to a large hall.
            var grid = MapRadarTests.Carved(width, height, (300, 150, 400, 250), (150, 196, 300, 204), (20, 140, 150, 260), (400, 196, 900, 204), (900, 4, 1390, 396));
            var map = new ExplorationMap();
            var player = new Vector2(350, 200);
            foreach (var x in new[] { 610, 530, 450, 350 })
            {
                map.Visit(new Vector2(x, 200), width, height);
            }

            var places = map.Frontier(grid, width / 2, player, 1);
            Equal(true, places.Any(place => place.Cell.X > 600 && place.Size == UnseenSize.Large), "the large ground east, first by rank");
            Equal(true, places.Any(place => place.Cell.X < 300 && place.Size == UnseenSize.Small), "the small room beside the player, though one place was asked for");
        }

        private static (ScanEntry Entry, int? Walk) Entry(uint id, Vector2 cell, int? walk, string kind = "") =>
            (new ScanEntry(id, ScanCategory.Unexplored, "Unexplored ground", cell.X, cell.Y, 0, kind), walk);

        /// <summary>The id gone on to from <paramref name="last"/>; a place with no walk known (a door) counts by the straight line.</summary>
        private static uint? Next((ScanEntry Entry, int? Walk)[] places, Vector2 last = default)
        {
            float FromLast(ScanEntry entry) => Vector2.Distance(new Vector2(entry.WorldX, entry.WorldY), last);
            return NextGround.Choose(
                places.Select(place => place.Entry),
                new TriedBarriers(),
                FromLast,
                Beside,
                entry => places.First(place => place.Entry.Id == entry.Id).Walk ?? FromLast(entry))?.Id;
        }
    }
}
