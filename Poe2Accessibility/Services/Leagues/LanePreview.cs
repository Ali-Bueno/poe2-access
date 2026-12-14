namespace Poe2Accessibility.Services
{
    using System.Collections.Generic;

    /// <summary>
    ///     What the battle window's left panel tells, with a troop held over a position, of the lane's other position: the panel
    ///     shows the lane as it would stand with the troop put down (docs/research/conquerors-league.md "The battlefield's
    ///     positions"). Its cards other than the troop held are what would stand on the other position: the troop there now,
    ///     or, when the troop held was lifted from there, the one standing on the position held over, which "Reemplazar" would
    ///     send there (live 2026-12-14: over front lane 1 "Junto a Tirador ezomita, 34", the troop on back lane 1).
    /// </summary>
    public static class LanePreview
    {
        /// <summary>
        ///     What stands on the position held over (Here) and on the lane's other one (There): a troop's label, empty for
        ///     nothing, null when the panel does not tell.
        /// </summary>
        /// <param name="mates">The left panel's cards other than the troop held.</param>
        /// <param name="otherIsOrigin">Whether the troop held was lifted from the lane's other position.</param>
        public static (string? Here, string? There) Read(IReadOnlyList<string> mates, bool otherIsOrigin)
        {
            if (mates.Count > 1)
            {
                return (null, null); // more than one position's worth: not a lane of two
            }

            var mate = mates.Count == 1 ? mates[0] : string.Empty;

            // Lifted from the other position, an empty panel does not mean an empty position: the Cleaver lifted from back lane
            // 2 and held over front lane 2, the Infantry there, showed no other card (live 2026-12-14), and "libre" was said.
            return otherIsOrigin ? (mate.Length > 0 ? mate : null, null) : (null, mate);
        }
    }
}
