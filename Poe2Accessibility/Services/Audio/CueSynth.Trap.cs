namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>The trap tick of <see cref="CueSynth"/>.</summary>
    public static partial class CueSynth
    {
        /// <summary>
        ///     Two quick hard metallic ticks, like a blade catching: PoE1Access's trap cue (its Audio.cs, WorldCue.Trap), which the
        ///     owner chose for this mod's traps and harmful ground ahead (2026-12-02).
        /// </summary>
        private static readonly (float Hz, float Seconds, float Level)[] TrapTicks = { (2400f, 0.018f, 0.32f), (1800f, 0.022f, 0.3f) };
        private const float TrapTickGapSeconds = 0.05f;
        private const float TrapTickAttackSeconds = 0.003f;
        private const float TrapTickPeak = 0.8f;

        public static float[] TrapTick(int sampleRate)
        {
            var gap = (int)(TrapTickGapSeconds * sampleRate);
            var lengths = Array.ConvertAll(TrapTicks, tick => (int)(tick.Seconds * sampleRate));
            var samples = new float[lengths[0] + gap + lengths[1]];
            var start = 0;
            for (var k = 0; k < TrapTicks.Length; k++)
            {
                var (hz, _, level) = TrapTicks[k];
                var n = lengths[k];
                for (var i = 0; i < n; i++)
                {
                    var t = (float)i / sampleRate;
                    var x = (float)i / n;
                    var envelope = MathF.Min(1f, t / TrapTickAttackSeconds) * (1f - (x * x));
                    samples[start + i] = MathF.Sin(2f * MathF.PI * hz * t) * envelope * level;
                }

                start += n + gap;
            }

            return Normalized(samples, TrapTickPeak);
        }
    }
}
