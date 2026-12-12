namespace Poe2Accessibility.Services
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;

    /// <summary>
    ///     The minimap's marks with no body (<see cref="MinimapMarks.IsMarkObject"/>) as the client has them and as the player may
    ///     know them. The client can hold a mark from the arrival, the length of the map away: three were said "on the map" 954 to
    ///     1,599 cells off in Ogham Farmlands (user `oasis1701`, 2026-12-12). One the minimap does not draw yet is listed nowhere
    ///     and not kept with the instance; it only keeps the radar table's note on its place out, corrects the boss room already
    ///     listed from the area's tiles and is there for the quest's goals. One listed once stays listed. Pure.
    /// </summary>
    public sealed class PlaceMarks
    {
        private readonly Dictionary<uint, ScanEntry> heldBack = new();

        /// <summary>Whether the client has this mark and the minimap has not drawn it yet.</summary>
        public bool IsHeldBack(uint id) => this.heldBack.ContainsKey(id);

        /// <summary>Takes a mark as it reads now: listed and remembered when it is <paramref name="drawn"/>, only known when not.</summary>
        public void Set(ScanEntry mark, bool drawn, IDictionary<uint, ScanEntry> found, IDictionary<uint, ScanEntry> remembered)
        {
            if (!drawn)
            {
                this.heldBack[mark.Id] = mark;
                return;
            }

            this.heldBack.Remove(mark.Id);
            found[mark.Id] = mark;
            remembered[mark.Id] = mark;
        }

        /// <summary>The place is done, or the game hides its mark.</summary>
        public void Forget(uint id) => this.heldBack.Remove(id);

        public void Clear() => this.heldBack.Clear();

        /// <summary>
        ///     A radar-table note gives way to this mark. A place the player was <paramref name="told"/> of by the note goes on
        ///     under its mark, drawn or not, or it would leave the list and the guide would call it completed. True when that listed it now.
        /// </summary>
        public bool Tell(uint id, bool told, IDictionary<uint, ScanEntry> found, IDictionary<uint, ScanEntry> remembered)
        {
            if (!told || !this.heldBack.TryGetValue(id, out var mark))
            {
                return false;
            }

            this.Set(mark, true, found, remembered);
            return true;
        }

        /// <summary>What is <paramref name="remembered"/> of the area and the marks not drawn yet: what a note is checked against.</summary>
        public IEnumerable<ScanEntry> Known(IEnumerable<ScanEntry> remembered) => remembered.Concat(this.heldBack.Values);

        /// <summary>The marks not drawn yet that the quest's goals may still point at: every place but a boss's, as with the area's tiles.</summary>
        public IEnumerable<ScanEntry> ForTheQuest() => this.heldBack.Values.Where(mark => mark.Kind != MinimapMarks.BossRoomKind);

        /// <summary>The boss rooms the game marks, listed or not: whom each names and whether its boss is slain (<see cref="MinimapMarks.RoomDefeated"/>).</summary>
        public List<(string Label, bool Spent)> Arenas(IReadOnlyDictionary<uint, ScanEntry> found) =>
            this.BossRooms(found).Select(mark => (mark.Subject, mark.Name == Announcements.BossRoomDefeated(mark.Subject))).ToList();

        /// <summary>
        ///     One arena, one entry: a boss room the game marks gives way to the tile's, which is listed from farther and moves to the
        ///     mark's place, drawn or not (<see cref="MinimapMarks.AtTheMark"/>). A mark not drawn lists no arena of its own.
        /// </summary>
        public void MergeArenas(Dictionary<uint, ScanEntry> found, int tileRooms, float worldPerCell)
        {
            var marks = this.BossRooms(found).ToList();
            foreach (var mark in marks)
            {
                var tile = found.Values.Where(entry => entry.Kind == MinimapMarks.BossRoomKind && !entry.IsEntity && MinimapMarks.IsSameArena(entry, mark, tileRooms, marks.Count, worldPerCell))
                    .OrderBy(entry => Vector2.Distance(new Vector2(entry.WorldX, entry.WorldY), new Vector2(mark.WorldX, mark.WorldY))).FirstOrDefault();
                if (tile == null)
                {
                    continue;
                }

                found.Remove(mark.Id);
                found[tile.Id] = MinimapMarks.AtTheMark(tile, mark);
            }
        }

        private IEnumerable<ScanEntry> BossRooms(IReadOnlyDictionary<uint, ScanEntry> found) =>
            this.Known(found.Values).Where(entry => entry.Kind == MinimapMarks.BossRoomKind && entry.IsEntity);
    }
}
