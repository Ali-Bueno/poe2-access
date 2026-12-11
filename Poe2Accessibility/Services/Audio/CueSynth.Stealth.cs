namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>
    ///     The Stealth cue of <see cref="CueSynth"/>: an enemy about to make the hidden player out, a blade drawn slowly along
    ///     its sheath. The owner's pick of four (2026-12-11, audition page https://claude.ai/artifact/7VKmmfG6BFTYvYCEvGAydK).
    /// </summary>
    public static partial class CueSynth
    {
        private const float StealthLevel = 0.8f;
        private const float StealthSeconds = 0.36f;

        /// <summary>The blade's ring, under the scrape; it sinks a little as the stroke ends.</summary>
        private static readonly float[] BladeRingHz = { 1430f, 1985f, 2710f, 3560f };

        /// <summary>One stroke of the blade, 0.56 s with the room's tail.</summary>
        public static float[] StealthBlade(int sampleRate)
        {
            var samples = new float[(int)(StealthSeconds * sampleRate)];
            var body = NoiseBand(2600f, StealthSeconds, sampleRate, 31);
            var edge = NoiseBand(4100f, StealthSeconds, sampleRate, 32);
            for (var i = 0; i < samples.Length; i++)
            {
                var t = (float)i / sampleRate;
                var done = t / StealthSeconds;
                var ring = 0f;
                foreach (var hz in BladeRingHz)
                {
                    ring += MathF.Sin(2 * MathF.PI * hz * (1f - (0.03f * done)) * t);
                }

                var teeth = 0.75f + (0.25f * MathF.Sin(2 * MathF.PI * 38f * t));
                var envelope = MathF.Min(1f, t / 0.1f) * MathF.Pow(1f - done, 1.1f);
                samples[i] = ((0.8f * (body[i] + (0.6f * edge[i])) * teeth) + (0.1f * ring)) * envelope;
            }

            return Normalized(Room(samples, sampleRate, 0.25f), StealthLevel);
        }
    }
}
