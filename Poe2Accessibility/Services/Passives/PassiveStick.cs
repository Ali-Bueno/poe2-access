namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Numerics;

    /// <summary>
    ///     Where the game's left stick moves the passive tree's cursor, as its own code does (stick step at RVA 0x9B9BA0,
    ///     build 26476662; docs/research/passive-tree.md): a linked node within 20 degrees of the push first, in edge order,
    ///     else the node of lowest (5 − 4 cos) × distance within 45 degrees, both among the nodes drawn inside the window.
    ///     Offsets are the tree's own units, y down; directions are octants counter-clockwise from right, as
    ///     <see cref="Announcements.StickDirections"/>. The constants are the build's where the code was read; the exe on
    ///     disk can retune them (<see cref="StickRuleCode"/>, <see cref="Apply"/>). Pure.
    /// </summary>
    public static class PassiveStick
    {
        /// <summary>A linked node counts when the push is within acos 0.94 = 19.95 degrees of it (0x9B9E0F, kept when not below).</summary>
        private const float MeasuredLinkedCosine = 0.94f;

        /// <summary>Linked score (1.5 − 8.333 (cos − 0.94)) × distance (0x9B9F01); 1 × distance straight ahead, 1.5 × at the edge.</summary>
        private const float MeasuredLinkedBase = 1.5f;

        private const float MeasuredLinkedSlope = 8.333333f;

        /// <summary>Any node whose cosine is above 0.7071 (0x3F350481 at 0x9CA139, acos 45.0005 degrees) is in the cone: one at exactly 45 degrees counts.</summary>
        private const float MeasuredConeCosine = 0.7071f;

        /// <summary>Cone score (5 − 4 cos) × distance (0x9CA080): 1 × distance straight ahead, 2.17 × at the edge.</summary>
        private const float ConeBase = 5f;

        private const float MeasuredConeSlope = 4f;

        private static float LinkedCosine = MeasuredLinkedCosine;
        private static float LinkedBase = MeasuredLinkedBase;
        private static float LinkedSlope = MeasuredLinkedSlope;
        private static float ConeCosine = MeasuredConeCosine;
        private static float ConeSlope = MeasuredConeSlope;

        private const int Octants = 8;

        private const double OctantDegrees = 360.0 / Octants;

        /// <summary>
        ///     A stick component at or under this share of a full push reaches the game as 0 (both axes, the other kept):
        ///     measured 2026-12-11 in the pad state the game stores (UiManager pad state, peeked while the virtual pad held a
        ///     push), 0.2 dropped and 0.2021 kept, the same with the Options' deadzone at 1 and at 1.35 (docs/research/passive-tree.md).
        /// </summary>
        private const float AxisSnap = 0.2f;

        /// <summary>A push off the octants: <see cref="From"/>, tilted toward <see cref="Toward"/>, or halfway between them.</summary>
        public readonly record struct Tilt(int From, int Toward, bool Halfway);

        /// <summary>The model fitted to 127 moves before the code was read (2026-10-31): distance × (1 + 1.5 tan off) within 45 degrees.</summary>
        private const double FittedConeDegrees = 45;

        private const double FittedSidePenalty = 1.5;

        /// <summary>
        ///     What the game sees: the cursor's node sits at <paramref name="Cursor"/> (window pixels), the window's client
        ///     area is <paramref name="Size"/>, and a tree unit is <paramref name="PixelsPerUnit"/> pixels. The game only lands
        ///     on nodes whose centre is inside the client rect (0x9BA8D0 against the globals at RVA 0x45A4C00).
        /// </summary>
        public readonly record struct Window(Vector2 Cursor, Vector2 Size, float PixelsPerUnit)
        {
            /// <summary>Whether a node this far from the cursor's node has its centre inside the window (0 ≤ x &lt; width, 0 ≤ y &lt; height).</summary>
            public bool Shows(Vector2 offset)
            {
                var at = this.Cursor + (offset * this.PixelsPerUnit);
                return at.X >= 0 && at.X < this.Size.X && at.Y >= 0 && at.Y < this.Size.Y;
            }
        }

        /// <summary>The rule's constants as the game's exe holds them (<see cref="StickRuleCode"/>); null puts the measured ones back.</summary>
        public static void Apply(StickRuleCode.Rule? rule)
        {
            (LinkedCosine, LinkedSlope, LinkedBase, ConeCosine, ConeSlope) = rule is { } read
                ? (read.LinkedCosine, read.LinkedSlope, read.LinkedBase, read.ConeCosine, read.ConeSlope)
                : (MeasuredLinkedCosine, MeasuredLinkedSlope, MeasuredLinkedBase, MeasuredConeCosine, MeasuredConeSlope);
        }

        /// <summary>Whether the constants differ from the measured ones, for the log.</summary>
        public static bool Retuned => LinkedCosine != MeasuredLinkedCosine || LinkedSlope != MeasuredLinkedSlope || LinkedBase != MeasuredLinkedBase ||
                                      ConeCosine != MeasuredConeCosine || ConeSlope != MeasuredConeSlope;

        /// <summary>
        ///     Where the cursor's node sits once the view has settled: the game pans the canvas until the hovered node is at the
        ///     centre of the canvas's frame (1279.8,781.2 in a 2560×1440 client whose frame is 0,122 2560×1318, 2026-11-08).
        ///     Right after a push the view is still panning (the node drawn at 1307,699 a frame later), and a window placed
        ///     there let far nodes in: the finder said 3 pushes where the next push landed 7 away.
        /// </summary>
        public static Vector2 SettledCursor(Vector2 framePosition, Vector2 frameSize) => framePosition + (frameSize / 2);

        /// <summary>The unit vector of a push in the octant, y down as the game flips the stick's y (0x9B9BA0 entry).</summary>
        public static Vector2 Direction(int octant)
        {
            var angle = octant * MathF.PI / (Octants / 2);
            return new Vector2(MathF.Cos(angle), -MathF.Sin(angle));
        }

        /// <summary>
        ///     The candidate a push in the octant lands on, or -1 when the game would not move. <paramref name="linked"/> are
        ///     the candidates linked to the cursor's node in the game's edge order (empty when it skips the linked stage);
        ///     without a <paramref name="window"/> the fitted model stands in.
        /// </summary>
        public static int Pick(IReadOnlyList<Vector2> offsets, int octant, IReadOnlyList<int> linked, Window? window) =>
            window is { } seen ? Pick(offsets, Direction(octant), linked, seen) : PickFitted(offsets, octant);

        /// <summary>The candidate a push along <paramref name="direction"/> (a unit vector, y down: the stick's own, which the game does not snap) lands on, or -1.</summary>
        public static int Pick(IReadOnlyList<Vector2> offsets, Vector2 direction, IReadOnlyList<int> linked, Window seen)
        {
            var pick = -1;
            var best = float.MaxValue;
            foreach (var index in linked)
            {
                if (Aim(offsets, index, direction, seen) is not var (distance, cosine) || !(cosine >= LinkedCosine))
                {
                    continue;
                }

                var score = (LinkedBase - ((cosine - LinkedCosine) * LinkedSlope)) * distance;
                if (score < best)
                {
                    // The game keeps the cosine, not the score (0x9B9F26): no later link can beat the first one in the cone.
                    (pick, best) = (index, cosine);
                }
            }

            if (pick >= 0)
            {
                return pick;
            }

            for (var index = 0; index < offsets.Count; index++)
            {
                if (Aim(offsets, index, direction, seen) is not var (distance, cosine) || !(cosine > ConeCosine))
                {
                    continue;
                }

                var score = (ConeBase - (ConeSlope * cosine)) * distance;
                if (score < best)
                {
                    (pick, best) = (index, score);
                }
            }

            return pick;
        }

        /// <summary>The fitted model: the lowest distance × (1 + 1.5 tan off) within 45 degrees, -1 when none lies in the cone.</summary>
        public static int PickFitted(IReadOnlyList<Vector2> offsets, int octant)
        {
            var best = -1;
            var bestScore = double.MaxValue;
            for (var i = 0; i < offsets.Count; i++)
            {
                var distance = offsets[i].Length();
                var off = OffDegrees(offsets[i], octant);
                if (distance <= 0 || off > FittedConeDegrees)
                {
                    continue;
                }

                var score = distance * (1 + (FittedSidePenalty * Math.Tan(off * Math.PI / 180)));
                if (score < bestScore)
                {
                    (best, bestScore) = (i, score);
                }
            }

            return best;
        }

        /// <summary>The octant whose push lands on the target, the one nearest its angle when several do; null when none does.</summary>
        public static int? OctantTo(IReadOnlyList<Vector2> offsets, int target, IReadOnlyList<int> linked, Window? window)
        {
            int? found = null;
            for (var octant = 0; octant < Octants; octant++)
            {
                if (Pick(offsets, octant, linked, window) == target && (found is not { } previous || OffDegrees(offsets[target], octant) < OffDegrees(offsets[target], previous)))
                {
                    found = octant;
                }
            }

            return found;
        }

        /// <summary>
        ///     When no octant's push lands on the target, the push that does, nearest its angle in whole degrees: halfway between two
        ///     octants when that push lands, else the octant nearer the pushes that land, tilted toward the other; null when none does
        ///     or without a window (the fitted model knows octants only). The stick is analog: a Druid's override node lay between
        ///     Atributo (left) and Regeneración de vida (up left), was said "left, not in one push", and a push between the two
        ///     reached it (2026-11-09).
        /// </summary>
        public static Tilt? BetweenTo(IReadOnlyList<Vector2> offsets, int target, IReadOnlyList<int> linked, Window? window)
        {
            if (window is not { } seen)
            {
                return null;
            }

            bool Lands(double degrees) => Pick(offsets, AsRead(degrees), linked, seen) == target;
            int? best = null;
            var nearest = double.MaxValue;
            for (var degrees = 0; degrees < 360; degrees++)
            {
                var off = OffDegrees(offsets[target], (double)degrees);
                if (off < nearest && Lands(degrees))
                {
                    (best, nearest) = (degrees, off);
                }
            }

            if (best is not { } at)
            {
                return null;
            }

            var (low, high) = (at, at);
            while (high - at < OctantDegrees && Lands(high + 1))
            {
                high++;
            }

            while (at - low < OctantDegrees && Lands(low - 1))
            {
                low--;
            }

            var centre = ((((low + high) / 2.0) % 360) + 360) % 360;
            var half = (int)(centre / OctantDegrees) % Octants;
            var next = (half + 1) % Octants;
            return Lands((half + 0.5) * OctantDegrees) ? new Tilt(half, next, true)
                : centre - (half * OctantDegrees) < OctantDegrees / 2 ? new Tilt(half, next, false)
                : new Tilt(next, half, false);
        }

        /// <summary>
        ///     The push the game reads from a stick held at <paramref name="degrees"/> (counter-clockwise from right), y down: a
        ///     component at or under <see cref="AxisSnap"/> is dropped, then the rest normalised.
        /// </summary>
        public static Vector2 AsRead(double degrees)
        {
            var angle = degrees * Math.PI / 180;
            var (x, y) = ((float)Math.Cos(angle), -(float)Math.Sin(angle));
            return Vector2.Normalize(new Vector2(MathF.Abs(x) <= AxisSnap ? 0 : x, MathF.Abs(y) <= AxisSnap ? 0 : y));
        }

        /// <summary>The octant nearest the offset's angle (y down).</summary>
        public static int Nearest(Vector2 offset)
        {
            var angle = Math.Atan2(-offset.Y, offset.X) * 180 / Math.PI;
            return (int)(((Math.Round(angle / 45) % Octants) + Octants) % Octants);
        }

        /// <summary>
        ///     Pushes that lead from the origin to the target, each the one landing nearest it, at most <paramref name="maxMoves"/>;
        ///     null when a push lands nowhere nearer or the moves run out (<paramref name="ranOut"/>: only then is the target far).
        ///     <paramref name="linksOf"/> gives each node's linked nodes in edge order; the window stays the same, the game
        ///     centring each node the cursor lands on.
        /// </summary>
        public static List<int>? Route(IReadOnlyList<Vector2> positions, int origin, int target, int maxMoves, Func<int, IReadOnlyList<int>> linksOf, Window? window, out bool ranOut)
        {
            ranOut = false;
            var route = new List<int>();
            var here = origin;
            while (here != target)
            {
                if (route.Count == maxMoves)
                {
                    ranOut = true;
                    return null;
                }

                var offsets = new Vector2[positions.Count];
                for (var i = 0; i < positions.Count; i++)
                {
                    offsets[i] = i == here ? Vector2.Zero : positions[i] - positions[here];
                }

                var (move, next) = (-1, -1);
                var left = Vector2.Distance(positions[here], positions[target]);
                var linked = linksOf(here);
                for (var octant = 0; octant < Octants; octant++)
                {
                    var landed = Pick(offsets, octant, linked, window);
                    if (landed >= 0 && Vector2.Distance(positions[landed], positions[target]) < left)
                    {
                        (move, next, left) = (octant, landed, Vector2.Distance(positions[landed], positions[target]));
                    }
                }

                if (move < 0)
                {
                    return null;
                }

                route.Add(move);
                here = next;
            }

            return route;
        }

        /// <summary>A candidate's distance and the cosine of its angle off the push, null when the game skips it: at the cursor or outside the window.</summary>
        private static (float Distance, float Cosine)? Aim(IReadOnlyList<Vector2> offsets, int index, Vector2 direction, Window window)
        {
            var offset = offsets[index];
            var distance = offset.Length();
            if (distance <= 0 || !window.Shows(offset))
            {
                return null;
            }

            return (distance, Vector2.Dot(offset / distance, direction));
        }

        private static double OffDegrees(Vector2 offset, int octant) => OffDegrees(offset, octant * 45.0);

        private static double OffDegrees(Vector2 offset, double degrees)
        {
            var angle = Math.Atan2(-offset.Y, offset.X) * 180 / Math.PI;
            return Math.Abs((((angle - degrees + 180) % 360) + 360) % 360 - 180);
        }
    }
}
