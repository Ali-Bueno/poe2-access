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
                    if (instance != except && !this.left.ContainsKey(instance) && this.Load(instance, frame) is { } kept)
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
                    ExplorationFile.Write(writer, snapshot);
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

        private Snapshot? Load(string instance, ulong? requiredFrame = null)
        {
            try
            {
                var path = this.PathOf(instance);
                if (!File.Exists(path))
                {
                    return null;
                }

                using var reader = new BinaryReader(File.OpenRead(path));
                return ExplorationFile.Read(reader, Warn, requiredFrame);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Warn(ex.Message);
                return null;
            }

            void Warn(string message)
            {
                if (this.warned.Add(instance))
                {
                    this.log.Warn($"Exploration file {instance}{Extension}: {message}");
                }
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
