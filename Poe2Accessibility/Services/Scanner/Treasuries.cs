namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;

    /// <summary>
    ///     The treasury of a Conquerors battlefield, which the enemy commander's key opens. The game marks it on the minimap with
    ///     an object of its own (`…/Conquerors/TreasuryRoomMinimapIcon`, extended by one per battlefield): hidden until it is
    ///     revealed, spent once the key is used. That object has no Render component, so the listing, which takes places from
    ///     Render, skipped it and the treasury was named nowhere (user `oasis1701`, the Corrupted Hamlet, 2026-12-12;
    ///     docs/research/conquerors-league.md, "Treasuries"). Pure.
    /// </summary>
    public static class Treasuries
    {
        private const string League = "/Conquerors/";

        /// <summary>
        ///     How far (grid cells) a treasury's door may be from its mark, which stands inside the room: 63 in the Corrupted
        ///     Hamlet, the one measured.
        /// </summary>
        private const float DoorCells = 120f;

        private static readonly string[] MarkFiles = { "/TreasuryMinimapIcon", "/TreasuryRoomMinimapIcon" };

        /// <summary>The object that puts a treasury on the minimap.</summary>
        public static bool IsMark(string path) =>
            path.Contains(League, StringComparison.OrdinalIgnoreCase) && MarkFiles.Any(file => path.EndsWith(file, StringComparison.OrdinalIgnoreCase));

        /// <summary>A treasury's locked door ("TreasureDoor", "TreasureDoorIndex1", "EndgameTreasureDoor").</summary>
        public static bool IsDoor(string path) =>
            path.Contains(League, StringComparison.OrdinalIgnoreCase) &&
            path.AsSpan(path.LastIndexOf('/') + 1).Contains("TreasureDoor", StringComparison.OrdinalIgnoreCase);

        /// <summary>Whether the minimap draws the mark and its room is still to open; a hidden byte that cannot be read tells nothing.</summary>
        public static bool IsShown(string icon, byte? hidden) => icon.Length > 0 && hidden == 0 && !MinimapMarks.IsSpent(icon);

        /// <summary>A shut door as the scanner lists it. Of the barriers only a treasury's is remembered, so a remembered one is that.</summary>
        public static bool IsDoorEntry(ScanEntry entry) => entry.Category == ScanCategory.Objects && entry.Kind == "barrier";

        /// <summary>
        ///     The shut door of the room a mark stands in (world units), where the way to it ends. Null when none is near: it was
        ///     opened, or the player has not been close enough for the game to load it.
        /// </summary>
        /// <param name="doors">The doors loaded now and the entries remembered, whatever they are.</param>
        public static ScanEntry? DoorOf(Vector2 mark, IEnumerable<ScanEntry> doors, float worldPerCell) =>
            doors.Where(IsDoorEntry)
                .Select(door => (Door: door, Away: Vector2.Distance(mark, new Vector2(door.WorldX, door.WorldY))))
                .Where(near => near.Away <= DoorCells * worldPerCell)
                .OrderBy(near => near.Away)
                .Select(near => near.Door)
                .FirstOrDefault();
    }
}
