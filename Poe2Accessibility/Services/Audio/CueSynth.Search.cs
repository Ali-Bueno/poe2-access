namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>The search-match cue of <see cref="CueSynth"/>.</summary>
    public static partial class CueSynth
    {
        /// <summary>
        ///     The cursor on an item a panel's search lights (SearchMatchCue): a soft glassy tone, two partials 1.2 % apart
        ///     beating slowly over its octave, sinking from 988 to 960 Hz, its onset a raised cosine over 18 ms so it never
        ///     clicks, in a small stone room and low-passed at 4 kHz; short enough to sound on items passed at 110 ms. The
        ///     owner's pick ("glass breath", B of four, 2026-12-13) for scrolling fast through a merchant's stock.
        /// </summary>
        private const float SearchMatchFromHz = 988f;
        private const float SearchMatchToHz = 960f;
        private const float SearchMatchOnsetSeconds = 0.018f;
        private const float SearchMatchDecaySeconds = 0.12f;
        private const float SearchMatchSeconds = 0.3f;
        private const float SearchMatchReleaseSeconds = 0.04f;
        private const float SearchMatchRoom = 0.25f;
        private const float SearchMatchCutoffHz = 4000f;
        private const float SearchMatchLevel = 0.22f;
        private static readonly float[] SearchMatchRatios = { 1f, 1.012f, 2f };
        private static readonly float[] SearchMatchAmplitudes = { 1f, 0.7f, 0.12f };

        /// <summary>The search-match cue (<see cref="SearchMatchFromHz"/>).</summary>
        public static float[] SearchMatch(int sampleRate)
        {
            var samples = new float[(int)(SearchMatchSeconds * sampleRate)];
            var phases = new double[SearchMatchRatios.Length];
            for (var i = 0; i < samples.Length; i++)
            {
                var t = (float)i / sampleRate;
                var hz = SearchMatchFromHz + ((SearchMatchToHz - SearchMatchFromHz) * t / SearchMatchSeconds);
                var value = 0f;
                for (var p = 0; p < SearchMatchRatios.Length; p++)
                {
                    phases[p] += hz * SearchMatchRatios[p] / sampleRate;
                    value += SearchMatchAmplitudes[p] * MathF.Sin((float)(2 * Math.PI * phases[p])) * MathF.Exp(-t * (1 + p) / SearchMatchDecaySeconds);
                }

                var onset = t < SearchMatchOnsetSeconds ? 0.5f - (0.5f * MathF.Cos(MathF.PI * t / SearchMatchOnsetSeconds)) : 1f;
                samples[i] = value * onset * MathF.Min(1f, (SearchMatchSeconds - t) / SearchMatchReleaseSeconds);
            }

            return Normalized(Damped(Room(samples, sampleRate, SearchMatchRoom), SearchMatchCutoffHz, sampleRate), SearchMatchLevel);
        }
    }
}
