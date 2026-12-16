namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Numerics;
    using System.Security.Cryptography;
    using System.Text;
    using Snapshot = AreaMemory.Snapshot;

    /// <summary>Version 4 protects the map identity and section lengths together, then each payload independently.</summary>
    internal static class ExplorationFile
    {
        private const byte Version = 4;
        private const byte WithFrame = 3;
        private const byte WithoutFrame = 2;

        // Wire order. A change to the section list or its encoding requires a new version.
        private enum Part { Ground, Places, Sighted, Barriers, Steps, Battlefield, Details, Bosses, Altars }
        private static readonly Part[] Parts = Enum.GetValues<Part>();

        public static void Write(BinaryWriter file, Snapshot snapshot)
        {
            using var header = new MemoryStream();
            using var fields = new BinaryWriter(header);
            fields.Write(Version);
            fields.Write(snapshot.Layout);
            fields.Write(snapshot.Frame);
            using var body = new MemoryStream();
            using var writer = new BinaryWriter(body);
            foreach (var part in Parts)
            {
                var start = (int)body.Position;
                WritePart(writer, part, snapshot);
                var length = (int)body.Position - start;
                fields.Write(length);
                writer.Write(SHA256.HashData(body.GetBuffer().AsSpan(start, length)));
            }

            file.Write(header.GetBuffer(), 0, (int)header.Length);
            file.Write(SHA256.HashData(header.GetBuffer().AsSpan(0, (int)header.Length)));
            file.Write(body.GetBuffer(), 0, (int)body.Length);
        }

        public static Snapshot? Read(BinaryReader file, Action<string> warn, ulong? requiredFrame)
        {
            var version = file.ReadByte();
            if (version is not (Version or WithFrame or WithoutFrame))
            {
                warn($"v{version} unsupported format");
                return null;
            }

            var section = "header";
            try
            {
                var lengths = version == Version ? new int[Parts.Length] : null;
                var layout = file.ReadUInt64();
                var frame = version == WithoutFrame ? 0 : file.ReadUInt64();
                if (lengths != null)
                {
                    for (var i = 0; i < lengths.Length; ++i)
                    {
                        lengths[i] = file.ReadInt32();
                    }

                    var size = (int)file.BaseStream.Position;
                    file.BaseStream.Position = 0;
                    Verify(file, file.ReadBytes(size));
                }

                if (requiredFrame.HasValue && frame != requiredFrame.Value)
                {
                    return null;
                }

                var result = new Snapshot(layout, [], "", new(), new(), new(), frame, new());
                var recovered = false;
                var placesRead = false;
                foreach (var part in Parts)
                {
                    section = part.ToString();
                    if (lengths == null)
                    {
                        // Legacy optional tails have no boundaries. Never resume after a bad field.
                        if ((int)part >= (int)Part.Steps && file.BaseStream.Position == file.BaseStream.Length)
                        {
                            break;
                        }

                        result = ReadPart(file, part, result);
                        recovered = true;
                        placesRead |= part == Part.Places;
                        continue;
                    }

                    var length = lengths[(int)part];
                    if (length < 0 || length > file.BaseStream.Length - file.BaseStream.Position - SHA256.HashSizeInBytes)
                    {
                        warn($"v{version} {part}: truncated section, ignoring the remaining data");
                        break;
                    }

                    var bytes = file.ReadBytes(length);
                    try
                    {
                        Verify(file, bytes);
                        using var reader = new BinaryReader(new MemoryStream(bytes, writable: false), new UTF8Encoding(false, true));
                        var updated = ReadPart(reader, part, result);
                        if (reader.BaseStream.Position != length)
                        {
                            throw new InvalidDataException("Unexpected trailing bytes.");
                        }

                        result = updated;
                        recovered = true;
                        placesRead |= part == Part.Places;
                    }
                    catch (Exception ex) when (Malformed(ex))
                    {
                        warn($"v{version} {part}: {ex.Message}");
                    }
                }

                // Inheritance needs places. Keep searching older instances if this one's list was lost.
                return recovered && (!requiredFrame.HasValue || placesRead) ? result : null;
            }
            catch (Exception ex) when (Malformed(ex))
            {
                warn($"v{version} {section}: {ex.Message}");
                return null;
            }
        }

        private static bool Malformed(Exception ex) =>
            ex is IOException or FormatException or InvalidDataException or DecoderFallbackException;

        private static void Verify(BinaryReader file, byte[] bytes)
        {
            if (!SHA256.HashData(bytes).AsSpan().SequenceEqual(file.ReadBytes(SHA256.HashSizeInBytes)))
            {
                throw new InvalidDataException("Checksum mismatch.");
            }
        }

        private static void WritePart(BinaryWriter writer, Part part, Snapshot snapshot)
        {
            switch (part)
            {
                case Part.Ground:
                    writer.Write(snapshot.CameFrom);
                    writer.Write(snapshot.Explored.Length);
                    writer.Write(snapshot.Explored);
                    break;
                case Part.Places:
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

                    break;
                case Part.Sighted:
                    writer.Write(snapshot.Sighted.Count);
                    foreach (var id in snapshot.Sighted)
                    {
                        writer.Write(id);
                    }

                    break;
                case Part.Barriers:
                case Part.Altars:
                    var positions = part == Part.Barriers ? snapshot.ClosedBarriers : snapshot.WonAltars ?? new();
                    writer.Write(positions.Count);
                    foreach (var (id, at) in positions)
                    {
                        writer.Write(id);
                        writer.Write(at.X);
                        writer.Write(at.Y);
                    }

                    break;
                case Part.Steps:
                case Part.Bosses:
                    var names = (part == Part.Steps ? snapshot.QuestSteps : snapshot.DefeatedBosses) ?? new();
                    writer.Write(names.Count);
                    foreach (var name in names)
                    {
                        writer.Write(name);
                    }

                    break;
                case Part.Battlefield:
                    var battlefield = snapshot.Battlefield ?? Array.Empty<byte>();
                    writer.Write(battlefield.Length);
                    writer.Write(battlefield);
                    break;
                case Part.Details:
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

                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(part));
            }
        }

        private static int Count(BinaryReader reader)
        {
            var count = reader.ReadInt32();
            if (count < 0 || count > reader.BaseStream.Length - reader.BaseStream.Position)
            {
                throw new InvalidDataException("Invalid exploration data length.");
            }

            return count;
        }

        private static Snapshot ReadPart(BinaryReader reader, Part part, Snapshot snapshot)
        {
            switch (part)
            {
                case Part.Ground:
                    return snapshot with { CameFrom = reader.ReadString(), Explored = reader.ReadBytes(Count(reader)) };
                case Part.Places:
                    var places = new Dictionary<uint, ScanEntry>();
                    for (var i = Count(reader); i > 0; i--)
                    {
                        var entry = new ScanEntry(
                            reader.ReadUInt32(), (ScanCategory)reader.ReadInt32(), reader.ReadString(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(),
                            reader.ReadString(), reader.ReadString(), (LootTier)reader.ReadInt32(), reader.ReadString(), reader.ReadBoolean(), reader.ReadString());
                        places[entry.Id] = entry;
                    }

                    return snapshot with { Remembered = places };
                case Part.Sighted:
                    var sighted = new HashSet<uint>();
                    for (var i = Count(reader); i > 0; i--)
                    {
                        sighted.Add(reader.ReadUInt32());
                    }

                    return snapshot with { Sighted = sighted };
                case Part.Barriers:
                case Part.Altars:
                    var positions = new Dictionary<uint, Vector2>();
                    for (var i = Count(reader); i > 0; i--)
                    {
                        positions[reader.ReadUInt32()] = new Vector2(reader.ReadSingle(), reader.ReadSingle());
                    }

                    return part == Part.Barriers ? snapshot with { ClosedBarriers = positions } : snapshot with { WonAltars = positions };
                case Part.Steps:
                case Part.Bosses:
                    var names = new List<string>();
                    for (var i = Count(reader); i > 0; i--)
                    {
                        names.Add(reader.ReadString());
                    }

                    return part == Part.Steps ? snapshot with { QuestSteps = names } : snapshot with { DefeatedBosses = names };
                case Part.Battlefield:
                    return snapshot with { Battlefield = reader.ReadBytes(Count(reader)) };
                case Part.Details:
                    var details = new Dictionary<uint, ScanEntry>(snapshot.Remembered);
                    for (var i = Count(reader); i > 0; i--)
                    {
                        var id = reader.ReadUInt32();
                        var (timed, about, cost, strongbox, dimmed) = (reader.ReadBoolean(), reader.ReadString(), reader.ReadInt32(), reader.ReadBoolean(), reader.ReadBoolean());
                        var (rank, hold) = ((GameReader.RemoteEnums.Rarity)reader.ReadInt32(), reader.ReadString());
                        if (details.TryGetValue(id, out var entry))
                        {
                            details[id] = entry with { Timed = timed, About = about, Cost = cost, Strongbox = strongbox, Dimmed = dimmed, Rank = rank, Hold = hold };
                        }
                    }

                    return snapshot with { Remembered = details };
                default:
                    throw new ArgumentOutOfRangeException(nameof(part));
            }
        }
    }
}
