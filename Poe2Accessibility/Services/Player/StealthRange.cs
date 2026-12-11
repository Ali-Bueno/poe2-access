namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>
    ///     How near an enemy must be to detect the player in Stealth, from GameConstants' Stealth* rows (docs/research/class-mechanics.md
    ///     8.5), and how the cue tells the way left to that range. All in grid cells, a tenth of a metre each. A tall monster sees
    ///     farther than this, by a rule the tables do not give. Pure.
    /// </summary>
    public static class StealthRange
    {
        public const float Monster = 45f;
        public const float Unique = 120f;
        public const float Blinded = 15f;

        /// <summary>The cue begins this far outside the range: about a second's run.</summary>
        public const float Reach = 45f;

        private const float HighAlert = 1.3f;

        /// <summary>No enemy detects from beyond this.</summary>
        public const float Widest = Unique * HighAlert;

        /// <summary>At the range's edge and inside it the cue plays this often (ms), and at the reach this often.</summary>
        private const int NearIntervalMs = 450;
        private const int FarIntervalMs = 1100;

        /// <summary>How loud the cue begins; it is whole at the edge.</summary>
        private const float FarGain = 0.3f;

        /// <summary>The range an enemy detects within.</summary>
        public static float Of(bool unique, bool blinded, bool highAlert) =>
            (blinded ? Blinded : unique ? Unique : Monster) * (highAlert ? HighAlert : 1f);

        /// <summary>The cue this far outside an enemy's range (under 0 inside it); null beyond its reach.</summary>
        public static (int IntervalMs, float Gain)? Cue(float gap)
        {
            if (gap > Reach)
            {
                return null;
            }

            var far = Math.Clamp(gap / Reach, 0f, 1f);
            return ((int)MathF.Round(NearIntervalMs + ((FarIntervalMs - NearIntervalMs) * far)), 1f - ((1f - FarGain) * far));
        }
    }
}
