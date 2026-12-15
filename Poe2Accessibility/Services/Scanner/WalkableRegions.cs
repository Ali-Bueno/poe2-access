namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Numerics;

    /// <summary>
    ///     The walkable grid split into the pieces of ground joined to each other (eight neighbours, so a corner gap joins: the
    ///     doubt is on the side of "reachable"). Two cells apart cannot be walked between. Pure.
    /// </summary>
    public sealed class WalkableRegions
    {
        /// <summary>A cell this near the walkable ground stands on it: characters and the player stand at the edge of walls.</summary>
        public const int SnapCells = 4;

        private readonly int[] rowFirst;
        private readonly int[] runStart;
        private readonly int[] runEnd;
        private readonly int[] runLabel;
        private readonly int width;
        private readonly int height;

        private WalkableRegions(int[] rowFirst, int[] runStart, int[] runEnd, int[] runLabel, int width, int height)
        {
            (this.rowFirst, this.runStart, this.runEnd, this.runLabel) = (rowFirst, runStart, runEnd, runLabel);
            this.width = width;
            this.height = height;
        }

        /// <summary>
        ///     Labels every walkable cell of a nibble grid (<see cref="RoutePlanner.IsWalkable"/>) with its piece of ground, kept
        ///     as each row's walkable runs: a label per cell was 4 bytes for each of a big area's 8 million cells.
        /// </summary>
        public static WalkableRegions Of(byte[] grid, int bytesPerRow)
        {
            var width = bytesPerRow * 2;
            var height = bytesPerRow > 0 ? grid.Length / bytesPerRow : 0;
            var rowFirst = new int[height + 1];
            var starts = new List<int>();
            var ends = new List<int>();
            var parent = new List<int>();
            for (var y = 0; y < height; y++)
            {
                rowFirst[y] = starts.Count;
                var above = y > 0 ? rowFirst[y - 1] : 0;
                for (var x = 0; x < width; x++)
                {
                    if (!RoutePlanner.IsWalkable(grid, bytesPerRow, x, y))
                    {
                        continue;
                    }

                    var first = x;
                    while (x + 1 < width && RoutePlanner.IsWalkable(grid, bytesPerRow, x + 1, y))
                    {
                        x++;
                    }

                    var run = starts.Count;
                    starts.Add(first);
                    ends.Add(x);
                    parent.Add(run);

                    // Eight neighbours: a run of the row above touching this one, or only its corner, joins it.
                    while (above < rowFirst[y] && ends[above] < first - 1)
                    {
                        above++;
                    }

                    for (var other = above; other < rowFirst[y] && starts[other] <= x + 1; other++)
                    {
                        Join(parent, run, other);
                    }
                }
            }

            rowFirst[height] = starts.Count;
            var labels = new int[parent.Count];
            for (var run = 0; run < labels.Length; run++)
            {
                labels[run] = Root(parent, run) + 1;
            }

            return new WalkableRegions(rowFirst, starts.ToArray(), ends.ToArray(), labels, width, height);
        }

        /// <summary>The piece of ground at a grid cell, or the nearest within <see cref="SnapCells"/>; 0 when none.</summary>
        public int RegionAt(Vector2 cell)
        {
            var (cx, cy) = ((int)MathF.Round(cell.X), (int)MathF.Round(cell.Y));
            for (var radius = 0; radius <= SnapCells; radius++)
            {
                for (var dy = -radius; dy <= radius; dy++)
                {
                    for (var dx = -radius; dx <= radius; dx++)
                    {
                        var (x, y) = (cx + dx, cy + dy);
                        if ((Math.Abs(dx) == radius || Math.Abs(dy) == radius) && x >= 0 && y >= 0 && x < this.width && y < this.height &&
                            this.LabelAt(x, y) is var label and > 0)
                        {
                            return label;
                        }
                    }
                }
            }

            return 0;
        }

        private static int Root(List<int> parent, int run)
        {
            while (parent[run] != run)
            {
                parent[run] = parent[parent[run]];
                run = parent[run];
            }

            return run;
        }

        private static void Join(List<int> parent, int a, int b)
        {
            var (rootA, rootB) = (Root(parent, a), Root(parent, b));
            if (rootA != rootB)
            {
                parent[Math.Max(rootA, rootB)] = Math.Min(rootA, rootB);
            }
        }

        /// <summary>The label of the run holding a cell of row <paramref name="y"/>; 0 off the walkable ground.</summary>
        private int LabelAt(int x, int y)
        {
            var (low, high) = (this.rowFirst[y], this.rowFirst[y + 1] - 1);
            while (low <= high)
            {
                var middle = (low + high) / 2;
                if (x < this.runStart[middle])
                {
                    high = middle - 1;
                }
                else if (x > this.runEnd[middle])
                {
                    low = middle + 1;
                }
                else
                {
                    return this.runLabel[middle];
                }
            }

            return 0;
        }

        /// <summary>Both cells stand on walkable ground, and on two pieces of it no walk joins.</summary>
        public bool Apart(Vector2 a, Vector2 b) => this.RegionAt(a) is var first and > 0 && this.RegionAt(b) is var second and > 0 && first != second;
    }
}
