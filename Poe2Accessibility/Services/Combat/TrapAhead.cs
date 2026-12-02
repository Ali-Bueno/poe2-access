namespace Poe2Accessibility.Services
{
    using System;
    using System.Numerics;

    /// <summary>
    ///     A trap or harmful ground the player is about to walk into, after PoE1Access's trap ticks (the owner's pick 2026-12-02):
    ///     only one close where the stick points, or right beside the player, so a room full of traps does not tick at once. Pure.
    /// </summary>
    public static class TrapAhead
    {
        /// <summary>Ahead within this of its edge (world units, three steps: under a second of walking at 390 units a second).</summary>
        public const float AheadWorld = 300f;

        /// <summary>Beside the player within this whichever way the stick points (half a step).</summary>
        public const float BesideWorld = 50f;

        /// <summary>The stick counts as pushed past this deflection (0 to 1).</summary>
        public const float MinPush = 0.5f;

        /// <summary>Ahead means within this cosine of the stick's way (45 degrees, PoE1Access's 0.7).</summary>
        public const float AheadCosine = 0.7f;

        private const int NearIntervalMs = 300;
        private const int FarIntervalMs = 1600;
        private const float FarGain = 0.35f;

        /// <summary>Whether a place whose edge is <paramref name="gap"/> away along <paramref name="toward"/> is ahead; <paramref name="stick"/> is the stick's world way scaled by its push.</summary>
        public static bool IsAhead(Vector2 toward, float gap, Vector2 stick)
        {
            if (gap <= BesideWorld)
            {
                return gap >= 0f;
            }

            if (gap > AheadWorld || stick.Length() < MinPush || toward.LengthSquared() <= float.Epsilon)
            {
                return false;
            }

            return Vector2.Dot(Vector2.Normalize(toward), Vector2.Normalize(stick)) > AheadCosine;
        }

        /// <summary>From a tick every 0.3 s at the edge to every 1.6 s at the far end of the reach.</summary>
        public static int IntervalMs(float gap) => (int)(NearIntervalMs + ((FarIntervalMs - NearIntervalMs) * Nearness(gap)));

        /// <summary>The tick's share of its gain: full at the edge, a third at the far end.</summary>
        public static float Gain(float gap) => FarGain + ((1f - FarGain) * (1f - Nearness(gap)));

        private static float Nearness(float gap) => Math.Clamp(gap / AheadWorld, 0f, 1f);
    }
}
