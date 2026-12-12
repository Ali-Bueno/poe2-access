namespace Poe2Accessibility.Services
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using GameOffsets.Natives;
    using GameReader;
    using GameReader.RemoteObjects.Components;
    using GameReader.RemoteObjects.States.InGameStateObjects;

    /// <summary>
    ///     The places the minimap marks with an object that has no body (<see cref="MinimapMarks.IsMarkObject"/>): secret places,
    ///     boss rooms and a temple's rooms, and what they make of the radar table's notes on the same places (<see cref="PlaceNotes"/>).
    /// </summary>
    public sealed partial class EntityCatalog
    {
        /// <summary>The places marked in this instance, lit or spent, by entity id: what their icons share and their grid cell. Boss rooms aside.</summary>
        private readonly Dictionary<uint, (string Key, Vector2 Cell)> markCells = new();

        /// <summary>Marks said in the log, with why one is not listed, once each.</summary>
        private readonly HashSet<(uint Id, string What)> loggedMarks = new();

        /// <summary>Notes' places that turned out to be only a copy of the tile (<see cref="PlaceNotes.IsEmpty"/>).</summary>
        private readonly HashSet<uint> emptyNotes = new();

        /// <summary>Notes listed now that may not be the place: another copy of the tile may be.</summary>
        private readonly HashSet<uint> doubtfulNotes = new();

        /// <summary>Notes no longer listed, with the mark that told where the place is (null: nothing is there), for the guide.</summary>
        private readonly Dictionary<uint, uint?> settledNotes = new();

        /// <summary>Lists a mark while the minimap draws it, as far as the game holds it, and keeps it until it is spent.</summary>
        private void ListMark(Entity mark, Dictionary<uint, ScanEntry> found, StdTuple3D<float> player, float worldPerCell)
        {
            var path = mark.Path ?? string.Empty;
            if (!mark.TryGetComponent<MinimapIcon>(out var icon) || icon.IconName is not { Length: > 0 } name ||
                !this.memory.TryRead<byte>(icon.Address + GameLayout.MinimapIconRow.ComponentHiddenOffset, out var hidden))
            {
                return; // not read: what is remembered of it stays
            }

            if (this.PlaceOfUndrawn(mark) is not { } at)
            {
                this.LogMark(mark.Id, $"{path} ({name}) not listed yet: its place not found");
                return;
            }

            var key = MinimapMarks.MarkKey(name);
            if (!MinimapMarks.IsBossRoom(path) && hidden == 0)
            {
                this.markCells[mark.Id] = (key, at / worldPerCell);
            }

            // The name its script gives it, the radar table's with its word of the reward, else the icon's own.
            var label = this.landmarks.MarkName(path);
            label = label.Length > 0 || MinimapMarks.IsBossRoom(path) ? label : this.landmarks.NoteOfMark(this.areaId(), key);
            label = label.Length > 0 ? label : MinimapIconLabel.Of(this.memory, this.elements, icon);
            if (MinimapMarks.MarkShown(path, name, label, hidden) is not { } shown)
            {
                this.remembered.Remove(mark.Id); // found already, hidden until the game shows it, or no name to say
                this.LogMark(mark.Id, $"{path} ({name}) not listed: {(hidden != 0 ? "hidden" : MinimapMarks.IsSpent(name) ? "done" : "no name")}");
                return;
            }

            var room = shown.Kind == MinimapMarks.BossRoomKind;
            var entry = new ScanEntry(mark.Id, ScanCategory.PointsOfInterest, !room ? shown.Label : shown.Defeated ? Announcements.BossRoomDefeated(shown.Label) : Announcements.BossRoom(shown.Label),
                                      at.X, at.Y, player.Z, shown.Kind, Subject: MinimapMarks.WithoutNote(shown.Label)); // the name an objective says, without the table's reward
            this.LogMark(mark.Id, $"{path} ({name}) listed, {Vector2.Distance(new Vector2(player.X, player.Y), at) / worldPerCell:F0} cells away");
            this.sighted.Add(mark.Id);
            found[mark.Id] = entry;
            this.remembered[mark.Id] = entry;
        }

        private void LogMark(uint id, string what)
        {
            // The distance changes with every listing: the words before it tell one case from another.
            if (this.loggedMarks.Add((id, what.Split(',')[0])))
            {
                this.log.Info($"Minimap mark: {what}");
            }
        }

        /// <summary>
        ///     Which places of a note are still to be listed: none once a mark stands at one of them, and not a copy the player has
        ///     been by with no such mark loaded. <paramref name="ids"/> and <paramref name="cells"/> go together.
        /// </summary>
        private IEnumerable<int> NotePlacesLeft(string label, IReadOnlySet<string> marks, IReadOnlyList<uint> ids, IReadOnlyList<Vector2> cells, float worldPerCell)
        {
            var all = Enumerable.Range(0, ids.Count);
            if (marks.Count == 0 || worldPerCell <= 0)
            {
                return all;
            }

            // A mark remembered from before a restart has only its name, which is the note's own.
            var known = this.markCells.Where(mark => marks.Contains(mark.Value.Key)).Select(mark => (Id: mark.Key, mark.Value.Cell))
                .Concat(this.remembered.Values.Where(entry => IsEntity(entry) && entry.Kind == MinimapMarks.LandmarkKind && entry.Name == label)
                    .Select(entry => (entry.Id, Cell: new Vector2(entry.WorldX, entry.WorldY) / worldPerCell))).ToList();
            if (PlaceNotes.IsTold(cells, known.Select(mark => mark.Cell)))
            {
                for (var i = 0; i < ids.Count; i++)
                {
                    this.settledNotes[ids[i]] = known.OrderBy(mark => cells.Min(cell => Vector2.Distance(cell, mark.Cell))).First().Id;
                }

                return Enumerable.Empty<int>();
            }

            if (ids.Count == 1 || !Seats.Followed.TryGetComponent<Render>(out var player))
            {
                return all;
            }

            var here = new Vector2(player.GridPosition.X, player.GridPosition.Y);
            for (var i = 0; i < ids.Count; i++)
            {
                if (!this.emptyNotes.Contains(ids[i]) && PlaceNotes.IsEmpty(cells[i], here, false) && PlaceNotes.IsEmpty(cells[i], here, HoldsMark(marks)))
                {
                    this.emptyNotes.Add(ids[i]);
                    this.settledNotes[ids[i]] = null;
                    this.log.Info($"Place note at cell {cells[i].X:F0},{cells[i].Y:F0} is a copy of its tile: no mark there ({label})");
                }
            }

            var left = all.Where(i => !this.emptyNotes.Contains(ids[i])).ToList();
            foreach (var i in left)
            {
                if (PlaceNotes.IsInDoubt(ids.Count, ids.Count - left.Count))
                {
                    this.doubtfulNotes.Add(ids[i]);
                }
                else
                {
                    this.doubtfulNotes.Remove(ids[i]);
                }
            }

            return left;
        }

        /// <summary>Whether the game holds an object with one of these marks, drawn or not.</summary>
        private static bool HoldsMark(IReadOnlySet<string> marks) =>
            Core.States.InGameStateObject.CurrentAreaInstance.AwakeEntities.Values.Any(entity =>
                entity.IsValid && entity.TryGetComponent<MinimapIcon>(out var icon) && icon.IconName is { Length: > 0 } name && marks.Contains(MinimapMarks.MarkKey(name)));

        /// <summary>
        ///     Whether a note the guide leads to is no longer listed because its place is known: <paramref name="mark"/> is the
        ///     place's own entry, or null when nothing is there (a copy of the tile, or done already).
        /// </summary>
        public bool IsNoteSettled(ScanEntry note, IReadOnlyList<ScanEntry> listed, out ScanEntry? mark)
        {
            mark = null;
            if (note.Kind != QuestMatcher.TileNote || !this.settledNotes.TryGetValue(note.Id, out var told))
            {
                return false;
            }

            mark = told is { } id ? listed.FirstOrDefault(entry => entry.Id == id) : null;
            return true;
        }

        /// <summary>
        ///     One arena, one entry: a boss room the game marks gives way to the tile's, whose name tells the reward and whose
        ///     place is known from afar; a tile's room with no name of its own takes the mark's.
        /// </summary>
        private void MergeArenas(Dictionary<uint, ScanEntry> found, int tileRooms, float worldPerCell)
        {
            var marks = found.Values.Where(entry => entry.Kind == MinimapMarks.BossRoomKind && IsEntity(entry)).ToList();
            foreach (var mark in marks)
            {
                var tile = found.Values.Where(entry => entry.Kind == MinimapMarks.BossRoomKind && !IsEntity(entry) && MinimapMarks.IsSameArena(entry, mark, tileRooms, marks.Count, worldPerCell))
                    .OrderBy(entry => Vector2.Distance(new Vector2(entry.WorldX, entry.WorldY), new Vector2(mark.WorldX, mark.WorldY))).FirstOrDefault();
                if (tile == null)
                {
                    continue;
                }

                found.Remove(mark.Id);
                if (tile.Subject.Length == 0 && mark.Subject.Length > 0)
                {
                    found[tile.Id] = tile with { Name = mark.Name, Subject = mark.Subject };
                }
            }
        }

        private void ClearMarks()
        {
            this.markCells.Clear();
            this.loggedMarks.Clear();
            this.emptyNotes.Clear();
            this.doubtfulNotes.Clear();
            this.settledNotes.Clear();
        }
    }
}
