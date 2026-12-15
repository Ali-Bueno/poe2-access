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
    ///     (<see cref="Inherit"/>; its boss arena may move). A new instance whose tiles mostly stand where they stood
    ///     (<see cref="TileMatch"/>, also for a map with no transition tiles) gets back the ground explored and the
    ///     lasting places on the tiles that are the same (<see cref="InheritExplored"/>, <see cref="OnSameTiles"/>): the
    ///     owner, back in Clearfell after a while, heard its explored ways as unexplored again (2026-12-15). Kept whole on
    ///     disk, `config/explored/`.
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

        /// <summary>
        ///     The share of a map's tiles that must stand where another instance had them to take that instance's explored
        ///     ground on them: Clearfell kept 61 % in a new instance (2026-12-15); another map, or one generated anew, shares next to none.
        /// </summary>
        public const double MinTileMatch = 0.4;

        /// <summary>Tile slots past which a map is not one (the largest grid the exploration keeps, in 23-cell tiles).</summary>
        private const long MaxTileSlots = 4L * 64_080;

        /// <summary>The folder of a tile set's area-transition pieces (`Metadata/Terrain/Woods/AreaTransitions/…`).</summary>
        private const string TransitionFolder = "/AreaTransitions/";

        private readonly string directory;
        private readonly PluginLog log;
        private readonly Dictionary<string, Snapshot> left = new(StringComparer.Ordinal);
        private readonly List<string> order = new();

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

        /// <summary>
        ///     The map's tiles slot by slot (a slot is <paramref name="tileCells"/> grid cells square): a hash of the pieces
        ///     standing there, 0 for none; empty for a grid that cannot be.
        /// </summary>
        public static uint[] TileMap(IReadOnlyDictionary<string, List<Vector2>> tiles, int bytesPerRow, int gridBytes, int tileCells)
        {
            var (columns, rows) = TileSlots(bytesPerRow, gridBytes, tileCells);
            if (columns <= 0 || rows <= 0 || (long)columns * rows > MaxTileSlots)
            {
                return Array.Empty<uint>();
            }

            var map = new uint[columns * rows];
            foreach (var (name, spots) in tiles)
            {
                var named = Name(FnvOffset, name);
                var piece = (uint)(named ^ (named >> 32)) | 1; // never 0: 0 is an empty slot
                foreach (var spot in spots)
                {
                    var x = (int)(spot.X / tileCells);
                    var y = (int)(spot.Y / tileCells);
                    if (x >= 0 && y >= 0 && x < columns && y < rows)
                    {
                        // Pieces stacked on one slot in any order give one value.
                        map[(y * columns) + x] ^= piece;
                    }
                }
            }

            return map;
        }

        /// <summary>The tile slots across and down a grid of <paramref name="gridBytes"/> (two cells a byte).</summary>
        public static (int Columns, int Rows) TileSlots(int bytesPerRow, int gridBytes, int tileCells) =>
            bytesPerRow <= 0 || tileCells <= 0
                ? (0, 0)
                : (((bytesPerRow * 2) + tileCells - 1) / tileCells, ((gridBytes / bytesPerRow) + tileCells - 1) / tileCells);

        /// <summary>The share of <paramref name="now"/>'s pieces standing as they stood in <paramref name="before"/>; 0 for another grid.</summary>
        public static double TileMatch(uint[]? before, uint[] now)
        {
            if (before == null || before.Length != now.Length || now.Length == 0)
            {
                return 0;
            }

            int filled = 0, same = 0;
            for (var i = 0; i < now.Length; i++)
            {
                if (now[i] != 0)
                {
                    filled++;
                    same += before[i] == now[i] ? 1 : 0;
                }
            }

            return filled == 0 ? 0 : (double)same / filled;
        }

        /// <summary>
        ///     The blocks of <paramref name="explored"/> (as <see cref="ExplorationMap.Save"/> wrote them) that lie wholly on
        ///     tiles standing as they stood; null when the two maps are not of one grid.
        /// </summary>
        public static byte[]? InheritExplored(byte[] explored, uint[]? before, uint[] now, int columns, int tileCells)
        {
            if (before == null || before.Length != now.Length || columns <= 0 || explored.Length < 8)
            {
                return null;
            }

            var bx = BitConverter.ToInt32(explored, 0);
            var by = BitConverter.ToInt32(explored, 4);
            if (bx <= 0 || by <= 0 || explored.Length != 8 + (((long)bx * by) + 7) / 8)
            {
                return null;
            }

            var rows = now.Length / columns;
            var kept = new byte[explored.Length];
            Array.Copy(explored, kept, 8);
            const int Block = ExplorationMap.BlockCells;
            for (var i = 0; i < bx * by; i++)
            {
                if ((explored[8 + (i >> 3)] & (1 << (i & 7))) == 0)
                {
                    continue;
                }

                int x0 = (i % bx) * Block / tileCells, x1 = (((i % bx) * Block) + Block - 1) / tileCells;
                int y0 = (i / bx) * Block / tileCells, y1 = (((i / bx) * Block) + Block - 1) / tileCells;
                var whole = x1 < columns && y1 < rows;
                for (var y = y0; whole && y <= y1; y++)
                {
                    for (var x = x0; whole && x <= x1; x++)
                    {
                        var slot = (y * columns) + x;
                        whole = now[slot] != 0 && before[slot] == now[slot];
                    }
                }

                if (whole)
                {
                    kept[8 + (i >> 3)] |= (byte)(1 << (i & 7));
                }
            }

            return kept;
        }

        /// <summary>
        ///     The lasting places of another instance that stand on a tile standing as it stood: exits, checkpoints and the
        ///     minimap's places; never what a new instance draws anew (chests, items, portals, characters, quest marks).
        /// </summary>
        public static IEnumerable<ScanEntry> OnSameTiles(Snapshot from, uint[] now, int columns, int tileCells, float worldPerCell)
        {
            if (from.Tiles is not { } before || before.Length != now.Length || columns <= 0 || worldPerCell <= 0)
            {
                yield break;
            }

            foreach (var entry in from.Remembered.Values)
            {
                if (entry.CanVanish || entry.Category is not (ScanCategory.Exits or ScanCategory.Waypoints or ScanCategory.PointsOfInterest))
                {
                    continue;
                }

                var x = (int)(entry.WorldX / worldPerCell / tileCells);
                var y = (int)(entry.WorldY / worldPerCell / tileCells);
                var slot = (y * columns) + x;
                if (x >= 0 && y >= 0 && x < columns && slot < now.Length && now[slot] != 0 && before[slot] == now[slot])
                {
                    yield return entry;
                }
            }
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
        public (string Instance, Snapshot Snapshot)? Inherit(ulong frame, string except) => this.Inherit(frame, Array.Empty<uint>(), except);

        /// <summary>
        ///     As <see cref="Inherit(ulong, string)"/>, and also an instance whose tiles mostly stand as in
        ///     <paramref name="tiles"/> (<see cref="MinTileMatch"/>), framed or not.
        /// </summary>
        public (string Instance, Snapshot Snapshot)? Inherit(ulong frame, uint[] tiles, string except)
        {
            if (frame == 0 && tiles.Length == 0)
            {
                return null;
            }

            bool Same(Snapshot kept) => (frame != 0 && kept.Frame == frame) || TileMatch(kept.Tiles, tiles) >= MinTileMatch;
            for (var i = this.order.Count - 1; i >= 0; i--)
            {
                if (this.order[i] != except && Same(this.left[this.order[i]]))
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
                    if (instance != except && !this.left.ContainsKey(instance) && this.Load(instance) is { } kept && Same(kept))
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
                using (var writer = new BinaryWriter(File.Create(this.PathOf(instance))))
                {
                    Write(writer, snapshot);
                }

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

            var tiles = snapshot.Tiles ?? Array.Empty<uint>();
            writer.Write(tiles.Length);
            foreach (var slot in tiles)
            {
                writer.Write(slot);
            }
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
            var explored = reader.ReadBytes(reader.ReadInt32());
            var remembered = new Dictionary<uint, ScanEntry>();
            for (var i = reader.ReadInt32(); i > 0; i--)
            {
                var entry = new ScanEntry(
                    reader.ReadUInt32(), (ScanCategory)reader.ReadInt32(), reader.ReadString(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(),
                    reader.ReadString(), reader.ReadString(), (LootTier)reader.ReadInt32(), reader.ReadString(), reader.ReadBoolean(), reader.ReadString());
                remembered[entry.Id] = entry;
            }

            var sighted = new HashSet<uint>();
            for (var i = reader.ReadInt32(); i > 0; i--)
            {
                sighted.Add(reader.ReadUInt32());
            }

            var barriers = new Dictionary<uint, Vector2>();
            for (var i = reader.ReadInt32(); i > 0; i--)
            {
                barriers[reader.ReadUInt32()] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            }

            var steps = new List<string>();
            if (reader.BaseStream.Position < reader.BaseStream.Length)
            {
                for (var i = reader.ReadInt32(); i > 0; i--)
                {
                    steps.Add(reader.ReadString());
                }
            }

            var battlefield = reader.BaseStream.Position < reader.BaseStream.Length ? reader.ReadBytes(reader.ReadInt32()) : null;
            uint[]? tiles = null;
            if (reader.BaseStream.Position < reader.BaseStream.Length)
            {
                var count = reader.ReadInt32();
                if (count < 0 || count > MaxTileSlots)
                {
                    return null;
                }

                tiles = new uint[count];
                for (var i = 0; i < count; i++)
                {
                    tiles[i] = reader.ReadUInt32();
                }
            }

            return new Snapshot(layout, explored, cameFrom, remembered, sighted, barriers, frame, steps, battlefield, tiles);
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
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or EndOfStreamException)
            {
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
            ulong Frame = 0, List<string>? QuestSteps = null, byte[]? Battlefield = null, uint[]? Tiles = null);
    }
}
