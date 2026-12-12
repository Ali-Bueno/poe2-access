namespace Poe2Accessibility.Services
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;

    /// <summary>
    ///     What the game's own marks make of a radar-table note on the same place. A note is a tile's and knows nothing of the
    ///     place: its tile may stand several times (the Dryadic Ritual's three times in the Hunting Grounds, and the guide led to
    ///     an empty one), and it stays once the place is done (user `oasis1701`, 2026-12-12; docs/research/minimap.md, "Marks
    ///     without a body"). The mark knows both, so it is listed instead. Grid cells. Pure.
    /// </summary>
    public static class PlaceNotes
    {
        /// <summary>A remembered mark whose place is done: never listed, kept so that the notes on the place stay out.</summary>
        public const string DoneKind = "doneplace";

        /// <summary>A mark of the note's own name this near it is what the note names.</summary>
        private const float SamePlaceCells = 150f;

        public static bool IsDone(ScanEntry entry) => entry.Kind == DoneKind;

        /// <summary>
        ///     The mark, to do or done, that tells what a note does: one of the note's name near it, or one standing on the
        ///     note's own tile whatever its name ("Una's Hut" where the table says "Una's Lute"). Null when none is known.
        /// </summary>
        /// <param name="ground">The pieces of the note's tile (<see cref="TilePlaces.Ground"/>); none to go by the name alone.</param>
        /// <param name="remembered">What is remembered of the area, marks or not.</param>
        public static ScanEntry? MarkOf(string label, Vector2 cell, IReadOnlyCollection<Vector2> ground, IEnumerable<ScanEntry> remembered, float worldPerCell) =>
            remembered.Where(entry => entry.Kind is MinimapMarks.LandmarkKind or DoneKind)
                .Select(entry => (Entry: entry, Cell: new Vector2(entry.WorldX, entry.WorldY) / worldPerCell))
                .Where(mark => (mark.Entry.Name == label && Vector2.Distance(mark.Cell, cell) <= SamePlaceCells) || TilePlaces.Holds(ground, mark.Cell))
                .OrderBy(mark => mark.Entry.Name == label ? 0 : 1).ThenBy(mark => Vector2.Distance(mark.Cell, cell))
                .Select(mark => mark.Entry)
                .FirstOrDefault();
    }
}
