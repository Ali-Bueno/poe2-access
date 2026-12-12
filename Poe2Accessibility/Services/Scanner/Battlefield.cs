namespace Poe2Accessibility.Services
{
    using System;
    using System.Numerics;

    /// <summary>
    ///     The open ground of a Conquerors battlefield, where the armies fight, told from the castle behind it. A force field
    ///     holds the castle's gateway until the enemy army is beaten; from then on everything asked of the player (the
    ///     commanders, the treasury) is inside, and the battlefield's own ground is left for last among the unexplored: the
    ///     exploring guide led back to it, away from the commander (user `oasis1701`, the Corrupted Hamlet and the Crimson
    ///     Cemetery, 2026-12-12; docs/research/conquerors-league.md, "The castle's gateway"). What the player can walk to while
    ///     the force field is up is that ground, whatever else stands in the gateway: a gate the catapult breaks, one the
    ///     player opens. Pure.
    /// </summary>
    internal sealed class Battlefield
    {
        private const string League = "/Conquerors/";
        private const string ForceField = "/CastleForceFieldDoor";

        private (byte[] Grid, int BytesPerRow, Vector2 From)? held;

        /// <summary>The battlefield is known: the force field went down after it was seen up, or the area's kept ground says so.</summary>
        private bool known;

        /// <summary>The force field in a castle's gateway: one to three, with one controller, in the entrance room of every battlefield.</summary>
        public static bool IsGate(string path) =>
            path.Contains(League, StringComparison.OrdinalIgnoreCase) && path.EndsWith(ForceField, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        ///     The force field is up: the grid for routes that holds its cells closed, and the player's cell. Kept, not copied: such
        ///     a grid is never written to.
        /// </summary>
        public void Shut(byte[] grid, int bytesPerRow, Vector2 from)
        {
            if (!this.known)
            {
                this.held = (grid, bytesPerRow, from);
            }
        }

        /// <summary>
        ///     The force field is down: the ground to walk for the battlefield, once (one that rises again, as its script can, has
        ///     the player inside). Null when it was not seen up before.
        /// </summary>
        public (byte[] Grid, int BytesPerRow, Vector2 From)? Opened()
        {
            var ground = this.held;
            this.held = null;
            this.known |= ground != null;
            return ground;
        }

        /// <summary>The area's battlefield came back with what was kept of it.</summary>
        public void Restored()
        {
            this.held = null;
            this.known = true;
        }

        /// <summary>Another area.</summary>
        public void Clear()
        {
            this.held = null;
            this.known = false;
        }

        /// <summary>
        ///     Whether the exploring guide leaves <paramref name="goal"/>, on the battlefield's ground
        ///     (<paramref name="onBattlefield"/>), at once for <paramref name="next"/>, the best unexplored place (null: none known
        ///     yet): for anything of the castle's, its gate to open included. Not when <paramref name="settled"/>: the player asked
        ///     for that ground by name, or the guide left the battlefield for it. Nor from a gate still shut, whose entry stands
        ///     before it and which has a rule of its own (<see cref="GateWait"/>).
        /// </summary>
        public static bool GuideLeaves(bool exploring, bool settled, ScanEntry goal, bool onBattlefield, ScanEntry? next) =>
            exploring && !settled && onBattlefield && goal.Kind != ExplorationMap.BarrierGroundKind &&
            next != null && next.Id != goal.Id && next.Kind != ExplorationMap.BattlefieldKind;
    }
}
