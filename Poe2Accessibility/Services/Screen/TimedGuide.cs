namespace Poe2Accessibility.Services
{
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     Keeps the guide on what a clock runs against, one after another: the sound of a Death Crystal goes through walls, the
    ///     route does not (user 2026-11-07). The player still walks; it only chooses the target. Pure.
    /// </summary>
    public sealed class TimedGuide
    {
        /// <summary>Looks in a row with nothing left before the guide lets go: a page of the tracker can hide the objective for a moment.</summary>
        private const int LooksToRelease = 3;

        private uint? aimed;
        private int emptyLooks;

        /// <summary>
        ///     The entries to sound: while the guide leads to one of what a clock runs against (a Death Crystal), the others of
        ///     them are silent, since several ringing at once hid which one to disable (the owner, 2026-11-29: "solo el que el
        ///     mod apunta la ruta"). While the guide is still choosing one, none of them sounds: entering a room they all rang
        ///     at once before the guide settled on its route (the owner, the same night). With the guide on anything else they
        ///     all sound as before.
        /// </summary>
        /// <param name="guided">What the guide leads to, null for nothing.</param>
        /// <param name="choosing">The guide is choosing the crystal to lead to (none aimed at yet, or the routes still searched).</param>
        public static IReadOnlyList<ScanEntry> OnlySounding(IReadOnlyList<ScanEntry> entries, uint? guided, bool choosing = false) =>
            choosing ? entries.Where(entry => !entry.Timed).ToList()
            : guided is { } id && entries.Any(entry => entry.Timed && entry.Id == id) ? entries.Where(entry => !entry.Timed || entry.Id == id).ToList()
            : entries;

        /// <summary>The crystal the guide went to, kept while it stands even after the player's release; null before any.</summary>
        public uint? Aimed => this.aimed;

        /// <summary>Another area or instance: entity ids start over there, so the one aimed at names nothing of it.</summary>
        public void Reset() => (this.aimed, this.emptyLooks) = (null, 0);

        /// <summary>The entry chosen in place of the one <see cref="Look"/> gave, nearest in a straight line.</summary>
        public void Aim(uint id) => this.aimed = id;

        /// <summary>
        ///     The entry to guide to now, if any, and whether to let go of the guide. Null leaves it as it is: while the one chosen
        ///     stands, even after arriving or the player's release, and while the player guides to something else. With the room
        ///     done nothing is left, and the guide left on the last crystal lets go (user 2026-11-07).
        /// </summary>
        /// <param name="nearestFirst">What the clock runs against, nearest first.</param>
        /// <param name="guided">What the guide is on, null for nothing.</param>
        public (uint? Next, bool Release) Look(IReadOnlyList<uint> nearestFirst, uint? guided)
        {
            if (nearestFirst.Count == 0)
            {
                if (this.aimed == null || ++this.emptyLooks < LooksToRelease)
                {
                    return (null, false);
                }

                var ours = guided == this.aimed;
                (this.aimed, this.emptyLooks) = (null, 0);
                return (null, ours);
            }

            this.emptyLooks = 0;
            if (this.aimed is { } standing && nearestFirst.Contains(standing))
            {
                return (null, false);
            }

            var free = guided == null || guided == this.aimed;
            this.aimed = free ? nearestFirst[0] : null;
            return (this.aimed, false);
        }
    }
}
