namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     The passives taken with a weapon set's points, and a node they alone join to the tree. Each entry of the tree's allocated
    ///     list is {u16 graph id, u8 weapon set, u8}: the third byte is 0 for a node of the skill points and 1 or 2 for the weapon set
    ///     whose points took it (MEASURED 2026-12-15: of 29 entries exactly the two Rage on Hit nodes taken with the Book of
    ///     Specialisation's points read 1, with the tree's first weapon set at 0 of 2). A node whose only taken neighbours are of
    ///     one set needs that set's point: the game shows "Requirements not met" on it with a skill point to spend, and names no
    ///     reason; a sighted player sees the set's ring colour and its counter at 0. Pure.
    /// </summary>
    public static class WeaponSetPassives
    {
        /// <summary>Speak each selection once per hold, including a return to the same option.</summary>
        public static string ChoiceChange(ref string previous, string label)
        {
            var current = string.Join(' ', label.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
            return current == previous ? string.Empty : previous = current;
        }

        /// <summary>The weapon set of each node taken with a set's points, by graph id, from the allocated list's raw entries.</summary>
        public static Dictionary<int, int> SetsOf(IEnumerable<uint> entries) =>
            entries.Select(entry => (Id: (int)(entry & 0xFFFF), Set: (int)((entry >> 16) & 0xFF)))
                .Where(entry => entry.Set > 0)
                .GroupBy(entry => entry.Id)
                .ToDictionary(group => group.Key, group => group.First().Set);

        /// <summary>
        ///     The weapon set whose passives alone join this node to the tree: every taken neighbour is of that one set; null when
        ///     none is taken or any of them is of the skill points or of another set.
        /// </summary>
        public static int? OnlyThrough(IEnumerable<int> neighbours, IReadOnlySet<int> allocated, IReadOnlyDictionary<int, int> sets)
        {
            var taken = neighbours.Where(allocated.Contains).ToList();
            if (taken.Count == 0 || !taken.All(sets.ContainsKey))
            {
                return null;
            }

            var set = sets[taken[0]];
            return taken.All(id => sets[id] == set) ? set : null;
        }

        /// <summary>The set that keeps the node from being taken: it joins only through that set's passives and the set has no points left.</summary>
        public static int? Blocking(int? set, IReadOnlyList<int> pointsLeft) =>
            set is { } through && through >= 1 && through <= pointsLeft.Count && pointsLeft[through - 1] == 0 ? through : null;
    }
}
