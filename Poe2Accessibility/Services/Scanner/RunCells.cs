namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections;
    using System.Collections.Generic;

    /// <summary>A room's cells kept as the rows' runs the catalog writes them in, each cell told when it is read.</summary>
    public sealed class RunCells : IReadOnlyList<(int X, int Y, int Class)>
    {
        /// <summary>The numbers one run takes: its row, its first column, how many cells it spans and their class.</summary>
        public const int RunNumbers = 4;

        private readonly int[] runs;

        /// <summary>The count of cells before each run, and in the last place the whole count.</summary>
        private readonly int[] before;

        public RunCells(int[] runs)
        {
            var count = runs.Length / RunNumbers;
            (this.runs, this.before) = (runs[..(count * RunNumbers)], new int[count + 1]);
            for (var run = 0; run < count; run++)
            {
                this.before[run + 1] = this.before[run] + Math.Max(0, runs[(run * RunNumbers) + 2]);
            }
        }

        public int Count => this.before[^1];

        public (int X, int Y, int Class) this[int index]
        {
            get
            {
                if ((uint)index >= (uint)this.Count)
                {
                    throw new ArgumentOutOfRangeException(nameof(index));
                }

                var run = Array.BinarySearch(this.before, index);
                run = run >= 0 ? run : ~run - 1;
                while (this.before[run + 1] == this.before[run])
                {
                    run++;
                }

                return this.Cell(run, index - this.before[run]);
            }
        }

        public IEnumerator<(int X, int Y, int Class)> GetEnumerator()
        {
            for (var run = 0; run < this.before.Length - 1; run++)
            {
                for (var at = 0; at < this.before[run + 1] - this.before[run]; at++)
                {
                    yield return this.Cell(run, at);
                }
            }
        }

        IEnumerator IEnumerable.GetEnumerator() => this.GetEnumerator();

        private (int X, int Y, int Class) Cell(int run, int at)
        {
            var start = run * RunNumbers;
            return (this.runs[start + 1] + at, this.runs[start], this.runs[start + 3]);
        }
    }
}
