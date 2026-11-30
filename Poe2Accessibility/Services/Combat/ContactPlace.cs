namespace Poe2Accessibility.Services
{
    using System;
    using System.Numerics;

    /// <summary>
    ///     Where a monster's blow lands, from its clip's contact event (a place in the monster's frame) and its facing: the
    ///     game's own transform, world = centre + R(rotation) · local, the model's forward being local −y
    ///     (docs/research/dodge-timing.md, "Facing and frames"). Pure.
    /// </summary>
    public static class ContactPlace
    {
        /// <summary>Farther than this from its monster (world units) a contact place is a misread: the files' farthest pattern reaches 1910.</summary>
        public const float MaxLocalWorld = 2000f;

        /// <summary>A contact event's place as read, or null when it is no place.</summary>
        public static Vector2? Local(float x, float y) =>
            float.IsFinite(x) && float.IsFinite(y) && new Vector2(x, y).Length() <= MaxLocalWorld ? new Vector2(x, y) : null;

        /// <summary>
        ///     The offset from the player to where the blow lands, given the monster's offset from the player; the monster's
        ///     own offset when the place or the facing is unknown. Mirrored models (Positioned +0x1E4 bit 0x10) are not told
        ///     apart: their contact's sideways part comes out on the other side.
        /// </summary>
        public static Vector2 Offset(Vector2 monsterOffset, float rotation, Vector2? local)
        {
            if (local is not { } place || !float.IsFinite(rotation))
            {
                return monsterOffset;
            }

            var (sin, cos) = MathF.SinCos(rotation);
            return monsterOffset + new Vector2((place.X * cos) - (place.Y * sin), (place.X * sin) + (place.Y * cos));
        }
    }
}
