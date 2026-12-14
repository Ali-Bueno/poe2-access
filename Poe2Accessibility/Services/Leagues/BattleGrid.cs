namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>Where a Conquerors battlefield position stands: its lane (1 first), how many lanes, its row and whose it is.</summary>
    public readonly record struct BattleCell(int Lane, int Lanes, bool Front, bool Enemy);

    /// <summary>
    ///     The battlefield's positions laid out from their points on screen and the order the game lists them. The positions of
    ///     both armies stand on a few parallel lanes; the game lists the front row before the back row, each row lane by lane,
    ///     and in a lane's row the enemy's position before the player's (MEASURED on the Fortified Gate, 2026-12-13,
    ///     docs/research/conquerors-league.md "The battlefield's positions"). Null when the points do not fit that layout.
    /// </summary>
    public static class BattleGrid
    {
        /// <summary>Pairs of positions whose directions differ by less than this (degrees) run along one axis.</summary>
        private const double SameDirectionDegrees = 6;

        /// <summary>The two axes (rows and lanes) are further apart than this (degrees); about 75 apart on screen.</summary>
        private const double DistinctAxesDegrees = 20;

        /// <summary>A gap between lines is at least this share of the widest gap between lines of the same axis.</summary>
        private const double LineGapShare = 0.3;

        /// <summary>The enemy's position and the player's, at most, in one lane and row.</summary>
        private const int SidesPerCell = 2;

        /// <summary>The cell of each point, in the order given; null when the layout is not recognised.</summary>
        public static IReadOnlyList<BattleCell>? Read(IReadOnlyList<(double X, double Y)> points)
        {
            if (points.Count < 4)
            {
                return null;
            }

            var angles = new List<double>();
            for (var i = 0; i < points.Count; i++)
            {
                for (var j = i + 1; j < points.Count; j++)
                {
                    var (dx, dy) = (points[j].X - points[i].X, points[j].Y - points[i].Y);
                    if (dx != 0 || dy != 0)
                    {
                        angles.Add(HalfTurn(Math.Atan2(dy, dx) * 180 / Math.PI));
                    }
                }
            }

            if (Axes(angles) is not { } axes)
            {
                return null;
            }

            var first = Lines(points, axes.First);
            var second = Lines(points, axes.Second);
            var (firstUnordered, secondUnordered) = (Unordered(points, first, axes.First), Unordered(points, second, axes.Second));
            if (firstUnordered == secondUnordered)
            {
                return null;
            }

            // A lane holds both armies' rows, so along it the list order goes front, front, back, back from the middle out; a
            // row line is one army's row, listed lane by lane.
            var lanes = (firstUnordered > secondUnordered ? first : second).OrderBy(lane => lane.Min()).ToList();
            var laneOf = new int[points.Count];
            for (var lane = 0; lane < lanes.Count; lane++)
            {
                foreach (var index in lanes[lane])
                {
                    laneOf[index] = lane;
                }
            }

            var backStart = points.Count;
            for (var i = 1; i < points.Count; i++)
            {
                if (laneOf[i] < laneOf[i - 1])
                {
                    if (backStart < points.Count)
                    {
                        return null; // a third row
                    }

                    backStart = i;
                }
            }

            var cells = new BattleCell[points.Count];
            foreach (var cell in Enumerable.Range(0, points.Count).GroupBy(index => (laneOf[index], index < backStart)))
            {
                var listed = cell.OrderBy(index => index).ToList();
                if (listed.Count > SidesPerCell)
                {
                    return null;
                }

                for (var k = 0; k < listed.Count; k++)
                {
                    cells[listed[k]] = new BattleCell(laneOf[listed[k]] + 1, lanes.Count, listed[k] < backStart, Enemy: listed.Count == SidesPerCell && k == 0);
                }
            }

            return cells;
        }

        private static double HalfTurn(double degrees) => ((degrees % 180) + 180) % 180;

        private static double Apart(double a, double b) => Math.Min(Math.Abs(a - b), 180 - Math.Abs(a - b));

        /// <summary>The two directions most pairs of positions run along (degrees, half turn), the commoner first.</summary>
        private static (double First, double Second)? Axes(IReadOnlyList<double> angles)
        {
            double? Commonest(Func<double, bool> allowed)
            {
                var best = (Count: 0, Centre: 0.0);
                foreach (var angle in angles.Where(allowed))
                {
                    var near = angles.Where(other => Apart(other, angle) <= SameDirectionDegrees).ToList();
                    if (near.Count > best.Count)
                    {
                        // The mean of the near angles, measured from this one so the half turn's seam does not split them.
                        var offset = near.Average(other => ((other - angle + 270) % 180) - 90);
                        best = (near.Count, HalfTurn(angle + offset));
                    }
                }

                return best.Count > 0 ? best.Centre : null;
            }

            return Commonest(_ => true) is { } first && Commonest(angle => Apart(angle, first) > DistinctAxesDegrees) is { } second
                ? (first, second)
                : null;
        }

        /// <summary>The points grouped into lines along an axis: by their offset across it, split at the wide gaps.</summary>
        private static List<List<int>> Lines(IReadOnlyList<(double X, double Y)> points, double axis)
        {
            var radians = axis * Math.PI / 180;
            var (nx, ny) = (-Math.Sin(radians), Math.Cos(radians));
            var across = Enumerable.Range(0, points.Count).Select(i => (Index: i, Offset: (points[i].X * nx) + (points[i].Y * ny))).OrderBy(p => p.Offset).ToList();
            var widest = Enumerable.Range(1, across.Count - 1).Max(i => across[i].Offset - across[i - 1].Offset);
            var lines = new List<List<int>> { new() { across[0].Index } };
            for (var i = 1; i < across.Count; i++)
            {
                if (across[i].Offset - across[i - 1].Offset > widest * LineGapShare)
                {
                    lines.Add(new List<int>());
                }

                lines[^1].Add(across[i].Index);
            }

            return lines;
        }

        /// <summary>How many lines of three or more points are not in list order along the axis.</summary>
        private static int Unordered(IReadOnlyList<(double X, double Y)> points, List<List<int>> lines, double axis)
        {
            var radians = axis * Math.PI / 180;
            var (ax, ay) = (Math.Cos(radians), Math.Sin(radians));
            return lines.Count(line =>
            {
                if (line.Count < 3)
                {
                    return false;
                }

                var along = line.OrderBy(i => (points[i].X * ax) + (points[i].Y * ay)).ToList();
                var rising = Enumerable.Range(1, along.Count - 1).All(k => along[k] > along[k - 1]);
                var falling = Enumerable.Range(1, along.Count - 1).All(k => along[k] < along[k - 1]);
                return !rising && !falling;
            });
        }
    }
}
