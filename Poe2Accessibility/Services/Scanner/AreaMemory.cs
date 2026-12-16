namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Numerics;

    /// <summary>
    ///     What the scanner knew of each area instance it left: explored ground, remembered places, the way in. An instance
    ///     is its hash (AreaInstance.AreaHash) and its layout (<see cref="Layout"/>); a regenerated map has another layout and
    ///     starts unexplored (the D2R mod keys by seed, level and room layout). A new instance of a campaign area whose exits
    ///     stand where they stood (<see cref="Frame"/>) is the map the player walked: its exits and checkpoints come along
    ///     (<see cref="Inherit"/>; its boss arena may move). Kept whole on disk, `config/explored/`.
    /// </summary>
    public sealed class AreaMemory
    {
        /// <summary>Instances kept whole in memory: a run's last few areas and its town.</summary>
        private const int KeptInMemory = 8;

        /// <summary>Instance files kept; the oldest go (an instance the game has closed is never entered again).</summary>
        private const int KeptOnDisk = 40;

        private const byte FileVersion = 3;

        /// <summary>Files before the frame was kept: read with no frame.</summary>
        private const byte FramelessVersion = 2;
        private const string Extension = ".bin";
        private const ulong FnvOffset = 14695981039346656037;
        private const ulong FnvPrime = 1099511628211;

        /// <summary>The folder of a tile set's area-transition pieces (`Metadata/Terrain/Woods/AreaTransitions/…`).</summary>
        private const string TransitionFolder = "/AreaTransitions/";

        private readonly string directory;
        private readonly PluginLog log;
        private readonly Dictionary<string, Snapshot> left = new(StringComparer.Ordinal);
        private readonly List<string> order = new();
        private readonly HashSet<string> warned = new(StringComparer.Ordinal);

        public AreaMemory(string directory, PluginLog log)
        {
            this.directory = directory;
            this.log = log;
        }

        /// <summary>The map's fingerprint: its tiles (name and grid spot, in a fixed order) and grid size; doors and barriers leave it alone.</summary>
        public static ulong Layout(IReadOnlyDictionary<string, List<Vector2>> tiles, int bytesPerRow, int gridBytes)
        {
            var hash = Mix(Mix(FnvOffset, (uint)bytesPerRow), (uint)gridBytes);
            foreach (var name in tiles.Keys.OrderBy(name => name, StringComparer.Ordinal))
            {
                hash = Name(hash, name);
                foreach (var spot in tiles[name].OrderBy(spot => spot.X).ThenBy(spot => spot.Y))
                {
                    hash = Mix(Mix(hash, (uint)(int)spot.X), (uint)(int)spot.Y);
                }
            }

            return hash;
        }

        /// <summary>
        ///     The map's frame: its area-transition tiles (name and grid spot) and grid size; 0 when it has none. Clearfell
        ///     kept its exits, checkpoints and grid in four instances while about a tenth of its other tiles changed
        ///     (entity dumps 2026-10-23 to 2026-11-02), so its layout differed every time; a regenerated map moves its exits.
        /// </summary>
        public static ulong Frame(IReadOnlyDictionary<string, List<Vector2>> tiles, int bytesPerRow, int gridBytes)
        {
            var hash = Mix(Mix(FnvOffset, (uint)bytesPerRow), (uint)gridBytes);
            var any = false;
            foreach (var name in tiles.Keys.Where(name => name.Contains(TransitionFolder, StringComparison.OrdinalIgnoreCase)).OrderBy(name => name, StringComparer.Ordinal))
            {
                any = true;
                hash = Name(hash, name);
                foreach (var spot in tiles[name].OrderBy(spot => spot.X).ThenBy(spot => spot.Y))
                {
                    hash = Mix(Mix(hash, (uint)(int)spot.X), (uint)(int)spot.Y);
                }
            }

            return any ? hash : 0;
        }

        /// <summary>What another instance of the same map tells of this one: its exits and checkpoints, fixed by the frame.</summary>
        public static IEnumerable<ScanEntry> Framed(Snapshot from) =>
            from.Remembered.Values.Where(entry => (entry.Category == ScanCategory.Waypoints && entry.Kind != ScanEntry.PortalKind) ||
                                                  (entry.Category == ScanCategory.Exits && entry.Kind == QuestMatcher.ExitKind));

        private static ulong Name(ulong hash, string name)
        {
            foreach (var c in name)
            {
                hash = Mix(hash, c);
            }

            return hash;
        }

        private static ulong Mix(ulong hash, uint value)
        {
            for (var i = 0; i < 4; i++, value >>= 8)
            {
                hash = (hash ^ (value & 0xFF)) * FnvPrime;
            }

            return hash;
        }

        /// <summary>Remembers what was known of <paramref name="instance"/> as the player leaves it, and writes it.</summary>
        public void Keep(string instance, Snapshot snapshot)
        {
            this.left[instance] = snapshot;
            this.order.Remove(instance);
            this.order.Add(instance);
            while (this.order.Count > KeptInMemory)
            {
                this.left.Remove(this.order[0]);
                this.order.RemoveAt(0);
            }

            this.Save(instance, snapshot);
        }

        /// <summary>What was known of <paramref name="instance"/> if its map is still <paramref name="layout"/>; null for a new or regenerated one.</summary>
        public Snapshot? Recall(string instance, ulong layout)
        {
            var known = this.left.TryGetValue(instance, out var kept) ? kept : this.Load(instance);
            if (known == null)
            {
                return null;
            }

            if (known.Layout != layout)
            {
                this.log.Info($"Instance {instance}: the map was regenerated, its old exploration dropped");
                this.left.Remove(instance);
                this.order.Remove(instance);
                this.Delete(instance);
                return null;
            }

            return known;
        }

        /// <summary>
        ///     The newest other instance left with this <see cref="Frame"/>: the same campaign map in a new instance (the
        ///     game makes one when the last expires or the player asks for it). Null for a frameless map.
        /// </summary>
        public (string Instance, Snapshot Snapshot)? Inherit(ulong frame, string except)
        {
            if (frame == 0)
            {
                return null;
            }

            for (var i = this.order.Count - 1; i >= 0; i--)
            {
                if (this.order[i] != except && this.left[this.order[i]].Frame == frame)
                {
                    return (this.order[i], this.left[this.order[i]]);
                }
            }

            try
            {
                if (!Directory.Exists(this.directory))
                {
                    return null;
                }

                foreach (var file in new DirectoryInfo(this.directory).GetFiles("*" + Extension).OrderByDescending(file => file.LastWriteTimeUtc))
                {
                    var instance = Path.GetFileNameWithoutExtension(file.Name);
                    if (instance != except && !this.left.ContainsKey(instance) && this.Load(instance) is { } kept && kept.Frame == frame)
                    {
                        return (instance, kept);
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Unreadable folder: the new instance starts unexplored.
            }

            return null;
        }

        /// <summary>Writes an instance's snapshot (also while playing, so a host restart loses little).</summary>
        public void Save(string instance, Snapshot snapshot)
        {
            try
            {
                Directory.CreateDirectory(this.directory);
                // Leave the last complete snapshot in place until the replacement has closed.
                var path = this.PathOf(instance);
                var pending = path + ".tmp";
                using (var writer = new BinaryWriter(File.Create(pending)))
                {
                    Write(writer, snapshot);
                }

                File.Move(pending, path, overwrite: true);
                this.warned.Remove(instance);
                foreach (var old in new DirectoryInfo(this.directory).GetFiles("*" + Extension).OrderByDescending(file => file.LastWriteTimeUtc).Skip(KeptOnDisk))
                {
                    old.Delete();
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Not written: kept for this session only.
            }
        }

        private static void Write(BinaryWriter writer, Snapshot snapshot)
        {
            writer.Write(FileVersion);
            writer.Write(snapshot.Layout);
            writer.Write(snapshot.Frame);
            writer.Write(snapshot.CameFrom);
            writer.Write(snapshot.Explored.Length);
            writer.Write(snapshot.Explored);
            writer.Write(snapshot.Remembered.Count);
            foreach (var entry in snapshot.Remembered.Values)
            {
                writer.Write(entry.Id);
                writer.Write((int)entry.Category);
                writer.Write(entry.Name);
                writer.Write(entry.WorldX);
                writer.Write(entry.WorldY);
                writer.Write(entry.WorldZ);
                writer.Write(entry.Kind);
                writer.Write(entry.BaseId);
                writer.Write((int)entry.Loot);
                writer.Write(entry.Sound);
                writer.Write(entry.QuestMarked);
                writer.Write(entry.Subject);
            }

            writer.Write(snapshot.Sighted.Count);
            foreach (var id in snapshot.Sighted)
            {
                writer.Write(id);
            }

            writer.Write(snapshot.ClosedBarriers.Count);
            foreach (var (id, at) in snapshot.ClosedBarriers)
            {
                writer.Write(id);
                writer.Write(at.X);
                writer.Write(at.Y);
            }

            // Last, so a file written before them still reads.
            var steps = snapshot.QuestSteps ?? new List<string>();
            writer.Write(steps.Count);
            foreach (var step in steps)
            {
                writer.Write(step);
            }

            var battlefield = snapshot.Battlefield ?? Array.Empty<byte>();
            writer.Write(battlefield.Length);
            writer.Write(battlefield);

            // Added 2026-12-15, read only when present: an entry's later fields, the bosses slain, the altars won.
            writer.Write(snapshot.Remembered.Count);
            foreach (var entry in snapshot.Remembered.Values)
            {
                writer.Write(entry.Id);
                writer.Write(entry.Timed);
                writer.Write(entry.About);
                writer.Write(entry.Cost);
                writer.Write(entry.Strongbox);
                writer.Write(entry.Dimmed);
                writer.Write((int)entry.Rank);
                writer.Write(entry.Hold);
            }

            var bosses = snapshot.DefeatedBosses ?? new List<string>();
            writer.Write(bosses.Count);
            foreach (var boss in bosses)
            {
                writer.Write(boss);
            }

            var altars = snapshot.WonAltars ?? new Dictionary<uint, Vector2>();
            writer.Write(altars.Count);
            foreach (var (id, at) in altars)
            {
                writer.Write(id);
                writer.Write(at.X);
                writer.Write(at.Y);
            }
        }

        // Even the shortest entry takes at least one byte. Check before allocating a map or looping.
        private static int ReadCount(BinaryReader reader)
        {
            var count = reader.ReadInt32();
            if (count < 0 || count > reader.BaseStream.Length - reader.BaseStream.Position)
            {
                throw new InvalidDataException("Invalid exploration data length.");
            }

            return count;
        }

        private static Snapshot? Read(BinaryReader reader)
        {
            var version = reader.ReadByte();
            if (version != FileVersion && version != FramelessVersion)
            {
                return null;
            }

            var layout = reader.ReadUInt64();
            var frame = version == FileVersion ? reader.ReadUInt64() : 0;
            var cameFrom = reader.ReadString();
            var explored = reader.ReadBytes(ReadCount(reader));
            var remembered = new Dictionary<uint, ScanEntry>();
            for (var i = ReadCount(reader); i > 0; i--)
            {
                var entry = new ScanEntry(
                    reader.ReadUInt32(), (ScanCategory)reader.ReadInt32(), reader.ReadString(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(),
                    reader.ReadString(), reader.ReadString(), (LootTier)reader.ReadInt32(), reader.ReadString(), reader.ReadBoolean(), reader.ReadString());
                remembered[entry.Id] = entry;
            }

            var sighted = new HashSet<uint>();
            for (var i = ReadCount(reader); i > 0; i--)
            {
                sighted.Add(reader.ReadUInt32());
            }

            var barriers = new Dictionary<uint, Vector2>();
            for (var i = ReadCount(reader); i > 0; i--)
            {
                barriers[reader.ReadUInt32()] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            }

            var steps = new List<string>();
            if (reader.BaseStream.Position < reader.BaseStream.Length)
            {
                for (var i = ReadCount(reader); i > 0; i--)
                {
                    steps.Add(reader.ReadString());
                }
            }

            var battlefield = reader.BaseStream.Position < reader.BaseStream.Length ? reader.ReadBytes(ReadCount(reader)) : null;
            List<string>? bosses = null;
            Dictionary<uint, Vector2>? altars = null;
            if (reader.BaseStream.Position < reader.BaseStream.Length)
            {
                for (var i = ReadCount(reader); i > 0; i--)
                {
                    var id = reader.ReadUInt32();
                    var (timed, about, cost, strongbox, dimmed) = (reader.ReadBoolean(), reader.ReadString(), reader.ReadInt32(), reader.ReadBoolean(), reader.ReadBoolean());
                    var (rank, hold) = ((GameReader.RemoteEnums.Rarity)reader.ReadInt32(), reader.ReadString());
                    if (remembered.TryGetValue(id, out var entry))
                    {
                        remembered[id] = entry with { Timed = timed, About = about, Cost = cost, Strongbox = strongbox, Dimmed = dimmed, Rank = rank, Hold = hold };
                    }
                }

                bosses = new List<string>();
                for (var i = ReadCount(reader); i > 0; i--)
                {
                    bosses.Add(reader.ReadString());
                }

                altars = new Dictionary<uint, Vector2>();
                for (var i = ReadCount(reader); i > 0; i--)
                {
                    altars[reader.ReadUInt32()] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                }
            }

            return new Snapshot(layout, explored, cameFrom, remembered, sighted, barriers, frame, steps, battlefield, bosses, altars);
        }

        private Snapshot? Load(string instance)
        {
            try
            {
                var path = this.PathOf(instance);
                if (!File.Exists(path))
                {
                    return null;
                }

                using var reader = new BinaryReader(File.OpenRead(path));
                return Read(reader);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException or InvalidDataException)
            {
                // Inherit searches other instances too. One unreadable file must not block the scanner.
                if (this.warned.Add(instance))
                {
                    this.log.Warn($"Skipping exploration file {instance}{Extension}: {ex.Message}");
                }

                return null;
            }
        }

        private void Delete(string instance)
        {
            try
            {
                File.Delete(this.PathOf(instance));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Left on disk: its layout no longer matches, so it is never restored.
            }
        }

        private string PathOf(string instance) => Path.Join(this.directory, string.Concat(instance.Where(char.IsLetterOrDigit)) + Extension);

        /// <summary>One instance as it was left; the area it was entered from tells the way on from the way back.</summary>
        public sealed record Snapshot(
            ulong Layout, byte[] Explored, string CameFrom, Dictionary<uint, ScanEntry> Remembered, HashSet<uint> Sighted, Dictionary<uint, Vector2> ClosedBarriers,
            ulong Frame = 0, List<string>? QuestSteps = null, byte[]? Battlefield = null, List<string>? DefeatedBosses = null,
            Dictionary<uint, Vector2>? WonAltars = null);
    }
}
