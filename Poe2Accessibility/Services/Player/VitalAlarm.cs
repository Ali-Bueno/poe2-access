namespace Poe2Accessibility.Services
{
    using System.Linq;

    /// <summary>
    ///     Low-life warnings for a player who cannot see the globe: each threshold speaks once on the way down and
    ///     re-arms only after the value climbs back past it by a margin, so regeneration hovering at the line does
    ///     not repeat it. Pure: the caller passes the percentage.
    /// </summary>
    public sealed class VitalAlarm
    {
        /// <summary>
        ///     No threshold asks for more than this to re-arm: a mark near the top (75 with a margin of 30) would wait for
        ///     a value past full, and one waiting for 100 would stay spent through a fight of steady casting.
        /// </summary>
        public const int RearmCeiling = 95;

        private readonly int[] thresholds;
        private readonly int rearmMargin;
        private readonly bool[] fired;

        public VitalAlarm(int rearmMargin, params int[] thresholds)
        {
            this.thresholds = thresholds.OrderByDescending(threshold => threshold).ToArray();
            this.rearmMargin = rearmMargin;
            this.fired = new bool[this.thresholds.Length];
        }

        /// <summary>The lowest threshold this value newly fell below, or null (one warning even for a big hit).</summary>
        /// <param name="silent">
        ///     The value itself did not fall (a new maximum from gear just equipped): a threshold crossed is marked but not
        ///     said. "Escudo agotado" was said as an armour with energy shield was put on (the owner, 2026-12-01).
        /// </param>
        public int? Update(int percent, bool silent = false)
        {
            int? crossed = null;
            for (var i = 0; i < this.thresholds.Length; i++)
            {
                if (percent >= System.Math.Min(this.thresholds[i] + this.rearmMargin, RearmCeiling))
                {
                    this.fired[i] = false;
                }
                else if (percent < this.thresholds[i] && !this.fired[i])
                {
                    this.fired[i] = true;
                    crossed = this.thresholds[i];
                }
            }

            return silent ? null : crossed;
        }
    }
}
