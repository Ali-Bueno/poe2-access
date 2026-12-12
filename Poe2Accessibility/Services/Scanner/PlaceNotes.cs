namespace Poe2Accessibility.Services
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;

    /// <summary>
    ///     What the game's own mark makes of a radar-table note that names the same place. A note is a tile's, and a tile may
    ///     stand several times: the Hunting Grounds' grassy hollow three times, the Dryadic Ritual in one of them, and the guide
    ///     led to another (user `oasis1701`, 2026-12-12; docs/research/minimap.md, "Marks without a body"). The mark is known
    ///     only near, the tiles from the arrival, so the notes say where to look until the mark says where it is. Grid cells. Pure.
    /// </summary>
    public static class PlaceNotes
    {
        /// <summary>
        ///     What is remembered of an area without being listed, kept with its places so that a restart or a way back does not
        ///     bring the copies back: a mark whose place is done, and a note's place that was only a copy of its tile.
        /// </summary>
        public const string DoneKind = "doneplace";
        public const string EmptyKind = "emptycopy";

        /// <summary>A mark this near one of the places a note's tile stands at is what the note names.</summary>
        private const float SamePlaceCells = 150f;

        /// <summary>
        ///     The game keeps what is this near the player loaded (it had the ritual's mark 50 cells off, a treasury's 177): a
        ///     place looked at from here whose mark it does not hold has none.
        /// </summary>
        private const float LoadedCells = 60f;

        /// <summary>Whether a remembered entry is only knowledge, never listed (<see cref="DoneKind"/>, <see cref="EmptyKind"/>).</summary>
        public static bool IsKnowledge(ScanEntry entry) => entry.Kind is DoneKind or EmptyKind;

        /// <summary>The marks remembered of the place a note names, lit or done: a mark takes the note's own label.</summary>
        public static List<(uint Id, Vector2 Cell)> MarksOf(IEnumerable<ScanEntry> remembered, string label, float worldPerCell) =>
            remembered.Where(entry => entry.Kind is MinimapMarks.LandmarkKind or DoneKind && entry.Name == label)
                .Select(entry => (entry.Id, new Vector2(entry.WorldX, entry.WorldY) / worldPerCell)).ToList();

        /// <summary>
        ///     Whether a mark stands at one of a note's places: it is listed instead of all of them, the copies elsewhere too. A
        ///     mark of the same icon far from every one is another place's.
        /// </summary>
        public static bool IsTold(IReadOnlyCollection<Vector2> places, IEnumerable<Vector2> marks) =>
            marks.Any(mark => places.Any(place => Vector2.Distance(place, mark) <= SamePlaceCells));

        /// <summary>Whether a place of a note whose tile stands several times is only a copy: the player is by it and the game holds no such mark.</summary>
        public static bool IsEmpty(Vector2 place, Vector2 player, bool markLoaded) => !markLoaded && Vector2.Distance(place, player) <= LoadedCells;

        /// <summary>Whether more than one of a note's places may still be the one.</summary>
        public static bool IsInDoubt(int places, int empty) => places - empty > 1;
    }
}
