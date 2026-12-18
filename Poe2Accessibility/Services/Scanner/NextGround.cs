namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     The unexplored place the exploring guide goes on to once the player has reached the last (docs/radar.md "Exploring
    ///     guide"): the branch the player is in is finished before another part of the map. Pure.
    /// </summary>
    public static class NextGround
    {
        /// <summary>
        ///     Of <paramref name="places"/> (the frontier and the doors still shut), the nearest to the last within
        ///     <paramref name="beside"/>, else the nearest by <paramref name="walk"/>; of the best rank left, with small ground
        ///     nearer than the nearest of it, nooks and gates found shut left out. The places come from a search begun after
        ///     the last was reached, so none was seen then; an edge the player saw since, walking on while it ran, still has its
        ///     ground behind it. Leaving those out sent the guide to the far side of the map (Valley of the Titans, 2026-12-17).
        /// </summary>
        public static ScanEntry? Choose(IEnumerable<ScanEntry> places, TriedBarriers tried, Func<ScanEntry, float> fromLast, float beside, Func<ScanEntry, float> walk)
        {
            var open = places.Where(entry => entry.Kind != ExplorationMap.PocketKind).ToList();
            var left = BarrierGround.StillToTry(BarrierGround.Best(open, true), tried);
            if (left.Count > 0 && ExplorationMap.Rank(left[0].Kind) < ExplorationMap.Rank(ExplorationMap.SmallKind))
            {
                // A room or a short branch beside the way is finished now, not walked back to at the end: an exit can stand in one (user, 2026-12-17).
                var nearest = left.Min(walk);
                left.AddRange(open.Where(entry => entry.Kind == ExplorationMap.SmallKind && walk(entry) <= nearest));
            }

            return left.Where(entry => fromLast(entry) <= beside).OrderBy(fromLast).FirstOrDefault() ?? left.OrderBy(walk).FirstOrDefault();
        }
    }
}
