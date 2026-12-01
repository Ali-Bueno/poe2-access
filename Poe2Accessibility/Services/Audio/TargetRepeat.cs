namespace Poe2Accessibility.Services
{
    /// <summary>
    ///     The thing A uses, found again soon after it stopped being the target, is the same approach and not named again: rolls
    ///     in and out of its reach said "Hombre herido, A" every 4 s (stage A, 2026-12-01).
    /// </summary>
    public sealed class TargetRepeat
    {
        /// <summary>A target away from A this long is news again.</summary>
        public const int QuietMs = 10000;

        private uint? last;
        private long lastAt = long.MinValue / 2;

        /// <summary>Whether <paramref name="id"/>, the target now, may be named; call before <see cref="Seen"/>.</summary>
        public bool Says(uint id, long now) => id != this.last || now - this.lastAt >= QuietMs;

        /// <summary>The target this frame: a gap is counted from its last frame.</summary>
        public void Seen(uint id, long now) => (this.last, this.lastAt) = (id, now);

        public void Reset() => (this.last, this.lastAt) = (null, long.MinValue / 2);
    }
}
