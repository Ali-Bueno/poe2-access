namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Numerics;
    using GameReader.RemoteEnums;
    using Poe2Accessibility.Models;
    using Poe2Accessibility.Services;
    using static Check;

    public static class AreaMemoryTests
    {
        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(AreaMemoryKeepsTheSameMapOnly), AreaMemoryKeepsTheSameMapOnly),
            (nameof(AreaMemorySkipsUnreadableInstances), AreaMemorySkipsUnreadableInstances),
            (nameof(AreaMemoryMigratesOlderFiles), AreaMemoryMigratesOlderFiles),
            (nameof(AreaMemoryRecoversIntactSections), AreaMemoryRecoversIntactSections),
            (nameof(AreaMemoryCarriesAFixedMapsExits), AreaMemoryCarriesAFixedMapsExits),
        };

        private static void AreaMemoryKeepsTheSameMapOnly()
        {
            var directory = System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests", "explored-" + Guid.NewGuid().ToString("N"));
            var log = new PluginLog(System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests"), false);
            var tiles = new Dictionary<string, List<Vector2>> { ["forest_a"] = new() { new(23, 0), new(0, 0) }, ["exit"] = new() { new(46, 23) } };
            var shuffled = new Dictionary<string, List<Vector2>> { ["exit"] = new() { new(46, 23) }, ["forest_a"] = new() { new(0, 0), new(23, 0) } };
            var regenerated = new Dictionary<string, List<Vector2>> { ["forest_a"] = new() { new(0, 0), new(23, 23) }, ["exit"] = new() { new(46, 0) } };
            var map = AreaMemory.Layout(tiles, 100, 20000);
            Equal(map, AreaMemory.Layout(shuffled, 100, 20000), "the same tiles in another order are the same map");
            Equal(true, map != AreaMemory.Layout(regenerated, 100, 20000), "other tiles are another map");
            Equal(true, map != AreaMemory.Layout(tiles, 120, 20000), "another grid is another map");

            var exit = new ScanEntry(7, ScanCategory.Exits, "Sierraclara", 1f, 2f, 3f, "exit", Sound: "exit", QuestMarked: true, Subject: "way");
            var snapshot = new AreaMemory.Snapshot(map, new byte[] { 1, 2, 3 }, "Campamento", new() { [7] = exit }, new() { 7, 9 }, new() { [11] = new Vector2(4, 5) },
                QuestSteps: new() { "Coloca el núcleo de alma pequeño en el Altar de piedra" });
            var memory = new AreaMemory(directory, log);
            memory.Keep("ABC", snapshot);
            Equal(true, memory.Recall("ABC", map) == snapshot, "back in the same instance: everything returns");

            var restarted = new AreaMemory(directory, log);
            var fromDisk = restarted.Recall("ABC", map);
            Equal(true, fromDisk != null, "after a host restart it returns from disk");
            Equal(exit, fromDisk!.Remembered[7], "with its exits as they were");
            Equal("Campamento", fromDisk.CameFrom, "and the way in");
            Equal(true, fromDisk.Explored.SequenceEqual(snapshot.Explored) && fromDisk.Sighted.SetEquals(snapshot.Sighted), "and the explored ground");
            Equal(new Vector2(4, 5), fromDisk.ClosedBarriers[11], "and the closed barriers");
            Equal("Coloca el núcleo de alma pequeño en el Altar de piedra", string.Join(" | ", fromDisk.QuestSteps!), "and the quest steps of its carried items");

            Equal(true, restarted.Recall("ABC", AreaMemory.Layout(regenerated, 100, 20000)) == null, "a regenerated map under the same hash starts unexplored");
            Equal(true, new AreaMemory(directory, log).Recall("ABC", map) == null, "and its old file is gone");
            Equal(true, memory.Recall("XYZ", map) == null, "an instance never seen is new");
            System.IO.Directory.Delete(directory, true);
        }

        // Independent fixture for the unframed v2 and the three optional tails of v3.
        private static byte[] LegacyArea(byte version, bool steps = false, bool battlefield = false, bool details = false)
        {
            using var bytes = new MemoryStream();
            using var writer = new BinaryWriter(bytes);
            writer.Write(version);
            writer.Write(1UL);
            if (version == 3)
            {
                writer.Write(2UL);
            }

            writer.Write("Town");
            writer.Write(1);
            writer.Write((byte)1);
            writer.Write(1); // places
            writer.Write(7u);
            writer.Write((int)ScanCategory.Exits);
            writer.Write("Road");
            writer.Write(1f);
            writer.Write(2f);
            writer.Write(3f);
            writer.Write("");
            writer.Write("");
            writer.Write((int)LootTier.Valuable);
            writer.Write("");
            writer.Write(false);
            writer.Write("");
            writer.Write(0); // sighted
            writer.Write(0); // barriers
            if (steps)
            {
                writer.Write(1);
                writer.Write("step");
            }

            if (battlefield)
            {
                writer.Write(1);
                writer.Write((byte)9);
            }

            if (details)
            {
                writer.Write(1);
                writer.Write(7u);
                writer.Write(false);
                writer.Write("description");
                writer.Write(0);
                writer.Write(false);
                writer.Write(false);
                writer.Write((int)Rarity.Normal);
                writer.Write("hold");
                writer.Write(0); // bosses
                writer.Write(0); // altars
            }

            return bytes.ToArray();
        }

        private static void AreaMemoryMigratesOlderFiles()
        {
            var directory = Directory.CreateTempSubdirectory("poe2-legacy-");
            try
            {
                var log = new PluginLog(directory.FullName, false);
                var file = Path.Join(directory.FullName, "ABC.bin");
                foreach (var (version, tails) in new[] { (2, 0), (3, 0), (3, 1), (3, 2), (3, 3) })
                {
                    var bytes = LegacyArea((byte)version, tails >= 1, tails >= 2, tails >= 3);
                    File.WriteAllBytes(file, bytes);
                    var memory = new AreaMemory(directory.FullName, log);
                    var old = memory.Recall("ABC", 1)!;
                    Equal(bytes[0] == 2 ? 0UL : 2UL, old.Frame, "the frame starts at v3");
                    Equal("Road", old.Remembered[7].Name, "legacy exit");
                    Equal(tails >= 1, old.QuestSteps!.Contains("step"), "legacy steps");
                    Equal(tails >= 2, old.Battlefield?.Single() == 9, "legacy battlefield");
                    Equal(tails >= 3, old.Remembered[7].About == "description", "legacy object fields");
                    Equal(true, File.ReadAllBytes(file).SequenceEqual(bytes), "reading alone never overwrites an older file");
                    memory.Save("ABC", old);
                    Equal((byte)4, File.ReadAllBytes(file)[0], "the next save upgrades the file");
                    var upgraded = new AreaMemory(directory.FullName, log).Recall("ABC", 1)!;
                    Equal(old.Remembered[7], upgraded.Remembered[7], "the upgraded exit survives restart");
                    Equal(true, old.Explored.SequenceEqual(upgraded.Explored), "the upgraded ground survives restart");
                }
            }
            finally
            {
                directory.Delete(true);
            }
        }

        private static void AreaMemoryRecoversIntactSections()
        {
            var directory = Directory.CreateTempSubdirectory("poe2-sections-");
            try
            {
                var log = new PluginLog(directory.FullName, false);
                var exit = new ScanEntry(7, ScanCategory.Exits, "Road", 1, 2, 3, About: "description");
                var snapshot = new AreaMemory.Snapshot(1, [1], "Town", new() { [7] = exit }, new(), new(), Frame: 2, DefeatedBosses: ["Beira"]);
                new AreaMemory(directory.FullName, log).Save("ABC", snapshot);
                var file = Path.Join(directory.FullName, "ABC.bin");
                var original = File.ReadAllBytes(file);
                AreaMemory.Snapshot? ReadDamaged(int index)
                {
                    var bytes = original.ToArray();
                    bytes[index] ^= 0x40;
                    File.WriteAllBytes(file, bytes);
                    return new AreaMemory(directory.FullName, log).Recall("ABC", 1);
                }

                var description = original.AsSpan().IndexOf("description"u8);
                var partial = ReadDamaged(description)!;
                Equal((byte)1, partial.Explored.Single(), "ground survives a damaged object");
                Equal(exit with { About = "" }, partial.Remembered[7], "the exit survives without untrusted details");
                Equal("Beira", partial.DefeatedBosses!.Single(), "later sections survive too");
                Equal(0, ReadDamaged(original.AsSpan().IndexOf("Road"u8))!.Remembered.Count, "details cannot recreate corrupt places");
                Equal(true, new AreaMemory(directory.FullName, log).Inherit(2, "NEW") == null, "missing places cannot shadow older exits");
                Equal(exit, ReadDamaged(original.AsSpan().IndexOf("Town"u8))!.Remembered[7], "places survive missing ground");
                Equal(true, ReadDamaged(1) == null, "a damaged map identity invalidates the entire file");
                Equal(true, ReadDamaged(0) == null, "unknown versions stay unread");
                File.WriteAllBytes(file, original[..description]);
                var truncated = new AreaMemory(directory.FullName, log).Recall("ABC", 1)!;
                Equal("Road", truncated.Remembered[7].Name, "a truncated tail preserves earlier verified sections");
                using var stream = File.Open(Path.Join(directory.FullName, "accessibility.log"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var warnings = new StreamReader(stream);
                Equal(true, warnings.ReadToEnd().Contains("ABC.bin: v4 Details", StringComparison.Ordinal), "identify the damaged section");
            }
            finally
            {
                directory.Delete(true);
            }
        }

        private static void AreaMemorySkipsUnreadableInstances()
        {
            var directory = Directory.CreateTempSubdirectory("poe2-explored-");
            try
            {
                var log = new PluginLog(directory.FullName, false);
                var memory = new AreaMemory(directory.FullName, log);
                var exit = new ScanEntry(7, ScanCategory.Exits, "Road", 1, 2, 3, About: "description", Hold: "hold");
                var snapshot = new AreaMemory.Snapshot(1, [1], "Town", new() { [7] = exit }, new(), new(), Frame: 2);
                memory.Keep("ABC", snapshot);
                var good = Path.Join(directory.FullName, "ABC.bin");
                File.SetLastWriteTimeUtc(good, DateTime.UtcNow.AddMinutes(-1));
                var bytes = LegacyArea(3, true, true, true);
                var broken = Path.Join(directory.FullName, "BAD.bin");
                // Reproduce ReadString failing on the length of About during inheritance.
                var length = bytes.AsSpan().IndexOf("description"u8) - 1;
                bytes.AsSpan(length, 5).Fill(0xff);
                File.WriteAllBytes(broken, bytes);
                var restarted = new AreaMemory(directory.FullName, log);
                Equal(exit, restarted.Inherit(2, "NEW")!.Value.Snapshot.Remembered[7], "keep looking for valid exits after a bad file");
                Equal(true, restarted.Recall("BAD", 1) == null, "a broken instance starts fresh");
                Equal(true, restarted.Inherit(3, "NEW") == null, "no matching frame starts fresh");
                using var stream = File.Open(Path.Join(directory.FullName, "accessibility.log"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var warnings = new StreamReader(stream);
                Equal(1, warnings.ReadToEnd().Split("BAD.bin").Length - 1, "identify the file once");
                File.WriteAllBytes(broken, bytes[..length]);
                Equal(true, restarted.Recall("BAD", 1) == null, "a truncated record is ignored");
                var exploredLength = bytes.AsSpan().IndexOf("Town"u8) + "Town"u8.Length;
                BitConverter.GetBytes(int.MaxValue).CopyTo(bytes, exploredLength);
                File.WriteAllBytes(broken, bytes);
                Equal(true, restarted.Recall("BAD", 1) == null, "reject an impossible map length before allocating");
                restarted.Keep("BAD", snapshot);
                Equal(exit, new AreaMemory(directory.FullName, log).Recall("BAD", 1)!.Remembered[7], "a new save repairs the instance");
            }
            finally
            {
                directory.Delete(true);
            }
        }

        private static void AreaMemoryCarriesAFixedMapsExits()
        {
            var directory = System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests", "explored-" + Guid.NewGuid().ToString("N"));
            var log = new PluginLog(System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests"), false);
            const string Transition = "Metadata/Terrain/Woods/AreaTransitions/Clearfell_OldForest_Transition_01.tdtx:0-y:0";
            var first = new Dictionary<string, List<Vector2>> { ["Metadata/Terrain/Woods/Stump_A.tdtx:0-y:0"] = new() { new(23, 0) }, [Transition] = new() { new(1311, 552) } };
            var varied = new Dictionary<string, List<Vector2>> { ["Metadata/Terrain/Woods/Stump_B.tdtx:0-y:0"] = new() { new(23, 0) }, [Transition] = new() { new(1311, 552) } };
            var moved = new Dictionary<string, List<Vector2>> { ["Metadata/Terrain/Woods/Stump_A.tdtx:0-y:0"] = new() { new(23, 0) }, [Transition] = new() { new(207, 1173) } };
            var frame = AreaMemory.Frame(first, 100, 20000);
            Equal(true, AreaMemory.Layout(first, 100, 20000) != AreaMemory.Layout(varied, 100, 20000), "Clearfell again: other pieces, another layout");
            Equal(frame, AreaMemory.Frame(varied, 100, 20000), "but its exits where they were: the same frame");
            Equal(true, frame != AreaMemory.Frame(moved, 100, 20000), "a regenerated map moves its exits: another frame");
            Equal(0UL, AreaMemory.Frame(new Dictionary<string, List<Vector2>> { ["Metadata/Terrain/Woods/Stump_A.tdtx:0-y:0"] = new() { new(23, 0) } }, 100, 20000),
                  "a map without transition pieces has no frame");

            var exit = new ScanEntry(7, ScanCategory.Exits, "El bosque singular", 1f, 2f, 3f, "exit");
            var checkpoint = new ScanEntry(8, ScanCategory.Waypoints, "Punto de control", 4f, 5f, 6f, "checkpoint");
            var chest = new ScanEntry(9, ScanCategory.Chests, "Cofre", 7f, 8f, 9f, "chest");
            var death = new ScanEntry(10, ScanCategory.Exits, "Donde moriste", 7f, 8f, 9f);
            var npc = new ScanEntry(11, ScanCategory.Npcs, "Una", 7f, 8f, 9f, "npc");
            var portal = new ScanEntry(12, ScanCategory.Waypoints, "Pueblo de Ogham", 7f, 8f, 9f, ScanEntry.PortalKind);
            Equal(true, portal.CanVanish && chest.CanVanish, "a portal closes as a chest is opened");
            Equal(true, new ScanEntry(13, ScanCategory.PointsOfInterest, "Jaula", 7f, 8f, 9f, MinimapMarks.LandmarkKind, QuestMarked: true).CanVanish, "a quest's object goes once used");
            Equal(false, new ScanEntry(14, ScanCategory.PointsOfInterest, "Pozo", 7f, 8f, 9f, MinimapMarks.LandmarkKind).CanVanish, "a labelled place on the map stays");
            Equal(false, checkpoint.CanVanish || exit.CanVanish || npc.CanVanish, "a checkpoint, an exit and a character stay");
            var left = new AreaMemory.Snapshot(1, new byte[] { 1, 2, 3 }, "Campamento", new() { [7] = exit, [8] = checkpoint, [9] = chest, [10] = death, [11] = npc, [12] = portal },
                                               new() { 7 }, new(), frame);
            new AreaMemory(directory, log).Keep("OLD", left);

            var restarted = new AreaMemory(directory, log);
            Equal(true, restarted.Recall("NEW", AreaMemory.Layout(varied, 100, 20000)) == null, "the new instance itself is unknown");
            var inherited = restarted.Inherit(frame, "NEW");
            Equal("OLD", inherited?.Instance, "but the instance left with the same frame is found on disk");
            Equal("El bosque singular|Punto de control", string.Join("|", AreaMemory.Framed(inherited!.Value.Snapshot).Select(entry => entry.Name)),
                  "and only its exits and checkpoints come along: no chest, death place, character or portal");
            Equal(true, restarted.Inherit(AreaMemory.Frame(moved, 100, 20000), "NEW") == null, "a map whose exits moved inherits nothing");
            Equal(true, restarted.Inherit(frame, "OLD") == null, "nor does the instance itself");
            Equal(true, restarted.Inherit(0, "NEW") == null, "nor a frameless map");
            System.IO.Directory.Delete(directory, true);
        }
    }
}
