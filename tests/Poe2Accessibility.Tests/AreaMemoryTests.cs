namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Numerics;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>A new instance of a map walked before: the ground explored and the lasting places on the tiles that did not change.</summary>
    public static class AreaMemoryTests
    {
        private const int Tile = 23;

        // A 10 x 10 tile map: 230 x 230 cells, two cells a byte.
        private const int Row = 115;
        private const int GridBytes = Row * 230;

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(TheSameMapWithAFewTilesChangedMatchesAndAnotherDoesNot), TheSameMapWithAFewTilesChangedMatchesAndAnotherDoesNot),
            (nameof(GroundExploredOnAChangedTileIsUnexploredAgain), GroundExploredOnAChangedTileIsUnexploredAgain),
            (nameof(OnlyLastingPlacesOnUnchangedTilesComeAlong), OnlyLastingPlacesOnUnchangedTilesComeAlong),
            (nameof(AMapWithNoTransitionTilesIsFoundOnDiskByItsTiles), AMapWithNoTransitionTilesIsFoundOnDiskByItsTiles),
        };

        /// <summary>Every slot a tile named by its column and row; <paramref name="changed"/> slots get another piece.</summary>
        private static Dictionary<string, List<Vector2>> Tiles(string set, params (int X, int Y)[] changed)
        {
            var tiles = new Dictionary<string, List<Vector2>>();
            for (var y = 0; y < 10; y++)
            {
                for (var x = 0; x < 10; x++)
                {
                    var name = changed.Contains((x, y)) ? $"{set}/other_{x}_{y}.tdt" : $"{set}/piece_{(x + y) % 4}.tdt";
                    if (!tiles.TryGetValue(name, out var spots))
                    {
                        tiles[name] = spots = new List<Vector2>();
                    }

                    spots.Add(new Vector2(x * Tile, y * Tile));
                }
            }

            return tiles;
        }

        private static uint[] Map(Dictionary<string, List<Vector2>> tiles) => AreaMemory.TileMap(tiles, Row, GridBytes, Tile);

        private static void TheSameMapWithAFewTilesChangedMatchesAndAnotherDoesNot()
        {
            var first = Map(Tiles("Woods"));
            Equal(100, first.Length, "ten by ten slots");
            Equal(0.9, AreaMemory.TileMatch(first, Map(Tiles("Woods", (1, 1), (2, 2), (3, 3), (4, 4), (5, 5), (6, 6), (7, 7), (8, 8), (9, 9), (0, 0)))), "nine in ten stand");
            Equal(0.0, AreaMemory.TileMatch(first, Map(Tiles("Swamp"))), "another map");
            Equal(0.0, AreaMemory.TileMatch(null, first), "an instance kept before the tiles were");
        }

        private static void GroundExploredOnAChangedTileIsUnexploredAgain()
        {
            var map = new ExplorationMap();
            map.Visit(new Vector2(30, 30), Row * 2, GridBytes / Row); // the ground around (30, 30): tiles 0 and 1 across and down
            var before = map.SeenBlocks;
            var kept = AreaMemory.InheritExplored(map.Save(), Map(Tiles("Woods")), Map(Tiles("Woods", (0, 0))), 10, Tile);
            var after = new ExplorationMap();
            Equal(true, after.Load(kept!), "the bytes read back");
            Equal(true, after.IsSeen(new Vector2(40, 40)), "a block on an unchanged tile");
            Equal(false, after.IsSeen(new Vector2(10, 10)), "a block on the changed tile");
            Equal(false, after.IsSeen(new Vector2(20, 10)), "a block across the changed tile's edge");
            Equal(true, after.SeenBlocks < before && after.SeenBlocks > before / 2, $"most kept ({after.SeenBlocks} of {before})");
            Equal(null, AreaMemory.InheritExplored(map.Save(), null, Map(Tiles("Woods")), 10, Tile), "nothing known of the old tiles");
        }

        private static void OnlyLastingPlacesOnUnchangedTilesComeAlong()
        {
            const float WorldPerCell = 10.87f;
            float At(int tile) => ((tile * Tile) + 10) * WorldPerCell;
            var remembered = new Dictionary<uint, ScanEntry>
            {
                [1] = new(1, ScanCategory.Exits, "El valle rojo", At(2), At(2), 0, "exit"),
                [2] = new(2, ScanCategory.Waypoints, "Punto de control", At(3), At(3), 0, "checkpoint"),
                [3] = new(3, ScanCategory.PointsOfInterest, "Sala del jefe", At(5), At(5), 0),
                [4] = new(4, ScanCategory.PointsOfInterest, "Cripta", At(6), At(6), 0),
                [5] = new(5, ScanCategory.Chests, "Cofre", At(2), At(2), 0),
                [6] = new(6, ScanCategory.Npcs, "Renly", At(2), At(2), 0),
                [7] = new(7, ScanCategory.Waypoints, "Portal", At(2), At(2), 0, ScanEntry.PortalKind),
            };
            var snapshot = new AreaMemory.Snapshot(0, Array.Empty<byte>(), string.Empty, remembered, new HashSet<uint>(), new Dictionary<uint, Vector2>(),
                Tiles: Map(Tiles("Woods")));
            var now = Map(Tiles("Woods", (5, 5))); // the arena stands elsewhere this time
            var names = AreaMemory.OnSameTiles(snapshot, now, 10, Tile, WorldPerCell).Select(entry => entry.Name).ToList();
            Equal("El valle rojo, Punto de control, Cripta", string.Join(", ", names), "exits, checkpoints and the places on unchanged tiles");
        }

        private static void AMapWithNoTransitionTilesIsFoundOnDiskByItsTiles()
        {
            var folder = Path.Join(Path.GetTempPath(), "poe2access-tests", Guid.NewGuid().ToString("N"));
            try
            {
                var log = new PluginLog(folder, false);
                var tiles = Map(Tiles("Manor"));
                new AreaMemory(folder, log).Keep("1111", new AreaMemory.Snapshot(7, Array.Empty<byte>(), "Pueblo", new(), new(), new(), Tiles: tiles));
                new AreaMemory(folder, log).Keep("3333", new AreaMemory.Snapshot(8, Array.Empty<byte>(), "Pueblo", new(), new(), new(), Tiles: Map(Tiles("Swamp"))));
                var memory = new AreaMemory(folder, log); // the host started again
                var found = memory.Inherit(0, Map(Tiles("Manor", (4, 4))), "2222");
                Equal("1111", found?.Instance, "the instance whose tiles stand as now, from its file");
                Equal(tiles.Length, found?.Snapshot.Tiles?.Length, "its tiles read back");
                Equal(null, memory.Inherit(0, Map(Tiles("Crypt")), "2222"), "no instance of another map");
                Equal(null, memory.Inherit(0, Array.Empty<uint>(), "2222"), "nothing to match by");
            }
            finally
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, recursive: true);
                }
            }
        }
    }
}
