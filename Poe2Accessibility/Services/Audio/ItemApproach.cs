namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>
    ///     How the nearest item on the ground sounds over the last steps: on its side until the player is almost on it, and
    ///     often enough not to be walked past between two repeats (docs/radar.md, "Items up close").
    /// </summary>
    public static class ItemApproach
    {
        /// <summary>Within this the nearest item keeps its own rhythm: under a second of walking (~400 units/s).</summary>
        public const float RangeWorld = 300f;

        /// <summary>An item slides to the centre within this: about five grid cells, a third of what larger things use.</summary>
        public const float CentreWorld = 50f;

        private const float ContactWorld = 100f;
        private const int ContactIntervalMs = 400;
        private const int EdgeIntervalMs = 600;

        /// <summary>Time between two repeats at a distance within <see cref="RangeWorld"/>.</summary>
        public static int IntervalMs(float distance)
        {
            var t = Math.Clamp((distance - ContactWorld) / (RangeWorld - ContactWorld), 0f, 1f);
            return (int)MathF.Round(ContactIntervalMs + (t * (EdgeIntervalMs - ContactIntervalMs)));
        }
    }
}
