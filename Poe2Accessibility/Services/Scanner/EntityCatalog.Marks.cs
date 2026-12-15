namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;
    using GameOffsets.Natives;
    using GameOffsets.Objects.States.InGameState;
    using GameReader.RemoteObjects.Components;
    using GameReader.RemoteObjects.States.InGameStateObjects;

    /// <summary>
    ///     The places the minimap marks with an object that has no body (<see cref="MinimapMarks.IsMarkObject"/>): secret places,
    ///     boss rooms and a temple's rooms, and what they make of the radar table's notes on the same places (<see cref="PlaceNotes"/>).
    /// </summary>
    public sealed partial class EntityCatalog
    {
        /// <summary>Marks said in the log, with why one is not listed, once each.</summary>
        private readonly HashSet<(uint Id, string What)> loggedMarks = new();

        /// <summary>The marks the client has, and which of them the minimap has not drawn yet.</summary>
        private readonly PlaceMarks marks = new();

        /// <summary>Each listed place note's tile key, label and English label, by its id (<see cref="TileLandmarks"/>).</summary>
        private readonly Dictionary<uint, (string Key, string Label, string English)> noteRows = new();

        /// <summary>The pieces of each note's tile, worked out once (<see cref="TilePlaces.Ground"/>).</summary>
        private readonly Dictionary<uint, IReadOnlyList<Vector2>> noteGround = new();

        /// <summary>Notes left out because their place is known, with the mark that told it (null: the place is done), for the guide.</summary>
        private readonly Dictionary<uint, uint?> settledNotes = new();

        /// <summary>The area's ritual altars whose fight is won, by the rune the client keeps for the whole map, in grid cells.</summary>
        private readonly Dictionary<uint, Vector2> wonAltars = new();

        /// <summary>
        ///     Lists a mark once the minimap draws it (within its icon's reach, as a character or an exit), it is on screen or its
        ///     ground is explored, and keeps it until it is spent; until then it is only known (<see cref="PlaceMarks"/>).
        /// </summary>
        private void ListMark(Entity mark, Dictionary<uint, ScanEntry> found, StdTuple3D<float> player, float worldPerCell, bool town)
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

            // The name its script gives it, the radar table's with its word of the reward, else the icon's own.
            var label = this.landmarks.MarkName(path);
            label = label.Length > 0 || MinimapMarks.IsBossRoom(path) ? label : this.landmarks.NoteOfMark(this.areaId(), MinimapMarks.MarkKey(name));
            label = label.Length > 0 ? label : MinimapIconLabel.Of(this.memory, this.elements, icon);
            if (MinimapMarks.MarkShown(path, name, label, hidden) is not { } shown)
            {
                var done = hidden == 0 && label.Length > 0 && MinimapMarks.IsSpent(name);
                this.remembered.Remove(mark.Id); // done, hidden until the game shows it, or no name to say
                this.marks.Forget(mark.Id);
                this.escortWorks.Forget(mark.Id);
                if (done)
                {
                    this.remembered[mark.Id] = new ScanEntry(mark.Id, ScanCategory.PointsOfInterest, label, at.X, at.Y, player.Z, PlaceNotes.DoneKind);
                }

                this.LogMark(mark.Id, $"{path} ({name}) not listed: {(hidden != 0 ? "hidden" : done ? "done" : "no name")}");
                return;
            }

            if (EscortWorks.IsWork(path))
            {
                this.escortWorks.NoteWork(mark.Id);
            }

            var room = shown.Kind == MinimapMarks.BossRoomKind;
            var entry = new ScanEntry(mark.Id, ScanCategory.PointsOfInterest, !room ? shown.Label : shown.Defeated ? Announcements.BossRoomDefeated(shown.Label) : Announcements.BossRoom(shown.Label),
                                      at.X, at.Y, player.Z, shown.Kind, Subject: MinimapMarks.WithoutNote(shown.Label)); // the name an objective says, without the table's reward
            var cells = Vector2.Distance(new Vector2(player.X, player.Y), at) / worldPerCell;
            var reach = MinimapIconLabel.PointerCells(this.memory, icon);
            var place = new StdTuple3D<float> { X = at.X, Y = at.Y, Z = player.Z };
            var drawn = this.Sighted(entry, place, worldPerCell, MinimapPointer.MarkDrawn(town, cells, reach));
            this.LogMark(mark.Id, $"{path} ({name}) {(drawn ? "listed" : "known and not drawn yet")}, {cells:F0} cells away, its icon reaches {reach}");
            this.marks.Set(entry, drawn, found, this.remembered);
        }

        private void LogMark(uint id, string what)
        {
            // The distance changes with every listing: the words before it tell one case from another.
            if (this.loggedMarks.Add((id, what.Split(',')[0])))
            {
                this.log.Info($"Minimap mark: {what}");
            }
        }

        /// <summary>Keeps which ritual altars are won: their rune reads so from anywhere on the map, and after a restart.</summary>
        private void NoteAltar(Entity entity, Render render)
        {
            if ((entity.Path ?? string.Empty).Contains(MapHintNarrator.AltarPath, StringComparison.Ordinal) &&
                StatesOf(entity).FirstOrDefault(state => state.Name == MapHintNarrator.AltarState) is { } won && won.Value >= RitualProgress.FinishedState)
            {
                this.wonAltars[entity.Id] = new Vector2(render.GridPosition.X, render.GridPosition.Y);
            }
        }

        /// <summary>
        ///     Whether a radar-table note is left out of the list: the game's mark of its place is known, to do or done; its altar
        ///     is won; or the game marks the place itself and has not said yet where, so a guess would be the table's alone. What
        ///     else uses the notes (the quest's goals, hints, dead ends) still has them all.
        /// </summary>
        private bool GivesWay(ScanEntry note, Dictionary<uint, ScanEntry> found, AreaInstance area)
        {
            if (!this.noteRows.TryGetValue(note.Id, out var row))
            {
                return false; // a way on, or an arena the table does not name
            }

            // An arena goes by its name alone: a secret beside a boss is not the boss's room.
            var worldPerCell = area.WorldToGridConvertor;
            var cell = new Vector2(note.WorldX, note.WorldY) / worldPerCell;
            var arena = note.Kind == MinimapMarks.BossRoomKind;
            var ground = arena ? Array.Empty<Vector2>() : this.GroundOf(note.Id, row.Key, cell, area);
            if (PlaceNotes.MarkOf(row.Label, cell, ground, this.marks.Known(this.remembered.Values), worldPerCell) is { } mark)
            {
                if (this.marks.Tell(mark.Id, this.sighted.Contains(note.Id), found, this.remembered))
                {
                    this.sighted.Add(mark.Id);
                }
                else if (this.marks.IsHeldBack(mark.Id))
                {
                    return true; // neither is said until the minimap draws the mark; not settled, or the guide would call it completed
                }

                if (mark.Name != row.Label && found.TryGetValue(mark.Id, out var listed))
                {
                    if (listed.Name != mark.Name)
                    {
                        return false; // it says another note of this tile already: this one keeps its own entry, or its name is never heard
                    }

                    found[mark.Id] = listed with { Name = Announcements.PlaceOfTwoNames(mark.Name, row.Label) };
                }

                this.settledNotes[note.Id] = PlaceNotes.IsDone(mark) ? null : mark.Id;
                return true;
            }

            if (!arena && this.wonAltars.Values.Any(altar => TilePlaces.Holds(ground, altar)))
            {
                this.settledNotes[note.Id] = null;
                return true;
            }

            return !arena && this.landmarks.IsMarkedByTheGame(this.areaId(), row.English);
        }

        private IReadOnlyList<Vector2> GroundOf(uint id, string key, Vector2 cell, AreaInstance area)
        {
            if (!this.noteGround.TryGetValue(id, out var ground))
            {
                this.noteGround[id] = ground = TilePlaces.Ground(area.TgtTilesLocations, key, cell, ArenaReachTiles * TileStructure.TileToGridConversion);
            }

            return ground;
        }

        /// <summary>
        ///     Whether what the guide leads to left the list because its place is known: <paramref name="mark"/> is the place's own
        ///     entry when a note gave way to it, null when the place is done.
        /// </summary>
        public bool IsPlaceKnown(ScanEntry goal, IReadOnlyList<ScanEntry> listed, out ScanEntry? mark)
        {
            mark = null;
            if (this.remembered.TryGetValue(goal.Id, out var known) && PlaceNotes.IsDone(known))
            {
                return true;
            }

            if (!this.settledNotes.TryGetValue(goal.Id, out var told))
            {
                return false;
            }

            mark = told is { } id ? listed.FirstOrDefault(entry => entry.Id == id) : null;
            return true;
        }

        private void ClearMarks()
        {
            this.loggedMarks.Clear();
            this.marks.Clear();
            this.noteRows.Clear();
            this.noteGround.Clear();
            this.settledNotes.Clear();
            this.wonAltars.Clear();
        }
    }
}
