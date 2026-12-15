namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    /// <summary>
    ///     Whether the area is a town or a hideout, from its WorldAreas row: the row's town flag, or an Id naming a hideout (not
    ///     a hideout's map). Read from the row the loading state holds (<see cref="GameStateService"/>): the host's WorldData
    ///     chain reached no row in 0.5.5f (its second hop, +0x98, reads 0), so in town the area's corner was said and the lost
    ///     hint and map hints were not held back (field audit A4, live 2026-11-08).
    /// </summary>
    public static class AreaKind
    {
        /// <summary>A hideout of one's own (not a hideout's map): there L3 is the game's hideout-editor toggle.</summary>
        public static bool IsHideout(string id) =>
            id.Contains("hideout", StringComparison.OrdinalIgnoreCase) && !id.Contains("map", StringComparison.OrdinalIgnoreCase);

        public static bool IsTownOrHideout(string id, bool townFlag) => townFlag || IsHideout(id);

        /// <summary>
        ///     Whether a room's label (<see cref="RoomNaming"/>) only names the area it lies in: a hideout's own room in the
        ///     hideout. Said there it was "Escondite" on every entry, beside the area's own name (2026-12-13); a mission's
        ///     hideout room keeps its name. A town's room names the town itself or, outside it, the town next door, whose exit is
        ///     said already: "Pueblo" was said on every arrival in Clearfell from its encampment (2026-12-15).
        /// </summary>
        public static bool RoomNamesTheArea(string label, string areaId) => (label == HideoutRoom && IsHideout(areaId)) || label == TownRoom;

        /// <summary>The label of a town's own room (<see cref="RoomNaming"/>).</summary>
        public const string TownRoom = "town";

        /// <summary>The WorldAreas Ids of a game-keys catalog (lines "table, tab, key"); null when the file has none or cannot be read.</summary>
        public static IReadOnlySet<string>? LoadIds(string gameKeysFile)
        {
            const string Prefix = GameNewsNotes.AreaTable + "\t";
            try
            {
                var ids = File.ReadLines(gameKeysFile).Where(line => line.StartsWith(Prefix, StringComparison.Ordinal))
                    .Select(line => line[Prefix.Length..]).ToHashSet(StringComparer.Ordinal);
                return ids.Count > 0 ? ids : null;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        /// <summary>The room key <see cref="RoomNaming"/> gives a hideout's rooms.</summary>
        public const string HideoutRoom = "hideout";
    }
}
