namespace Poe2Accessibility.Services
{
    /// <summary>
    ///     What the tooltip of the thing A picks up shows beside its name, said after the name: the tooltip can show before the
    ///     target settles and is named, and its lines then came first and were cut by the name (stage C, 2026-12-01: Exhumar).
    /// </summary>
    public sealed class TargetDetails
    {
        /// <summary>Lines that wait longer than this for their name are of a target already gone.</summary>
        public const int FreshMs = 1500;

        private (string Text, long At)? pending;

        /// <summary>The lines to say now when the target's name was said already; otherwise they wait for it (null).</summary>
        public string? Offer(string details, bool nameSaid, long now)
        {
            if (nameSaid)
            {
                this.pending = null;
                return details;
            }

            this.pending = (details, now);
            return null;
        }

        /// <summary>The lines waiting for the name being said now, if still fresh; they are said once.</summary>
        public string? TakeFor(long now)
        {
            var waiting = this.pending;
            this.pending = null;
            return waiting is { } lines && now - lines.At < FreshMs ? lines.Text : null;
        }

        public void Reset() => this.pending = null;
    }
}
