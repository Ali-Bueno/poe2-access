namespace Poe2Accessibility.Services
{
    using System;
    using System.Numerics;

    /// <summary>The battlefield's own ground in <see cref="ExplorationMap"/>, left for last once the castle is open (<see cref="Battlefield"/>).</summary>
    public sealed partial class ExplorationMap
    {
        /// <summary>Per block, whether it is the battlefield's; empty while there is none.</summary>
        private bool[] battlefield = Array.Empty<bool>();

        /// <summary>
        ///     The blocks of the ground joined to <paramref name="from"/> on a grid: those with at least half their walkable cells
        ///     on it, so a block across a thin wall goes to the side that has more of it. Walks the whole grid, with buffers of its
        ///     own: not for the frame thread.
        /// </summary>
        public static bool[] GroundOf(byte[] grid, int bytesPerRow, Vector2 from)
        {
            var width = bytesPerRow * 2;
            var height = bytesPerRow > 0 ? grid.Length / bytesPerRow : 0;
            var across = (width + BlockCells - 1) / BlockCells;
            var blocks = new bool[across * ((height + BlockCells - 1) / BlockCells)];
            if (height < 1 || NearestWalkable(grid, bytesPerRow, width, height, from) is not { } start)
            {
                return blocks;
            }

            var buffers = new GridWalks();
            Walk(grid, bytesPerRow, width, height, start, buffers, false);
            var lead = new int[blocks.Length]; // walkable cells on the ground less those off it
            var any = new bool[blocks.Length];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    if (Walkable(grid, bytesPerRow, x, y))
                    {
                        var block = (y / BlockCells * across) + (x / BlockCells);
                        any[block] = true;
                        lead[block] += buffers.Marks[(y * width) + x] != 0 ? 1 : -1;
                    }
                }
            }

            for (var block = 0; block < blocks.Length; block++)
            {
                blocks[block] = any[block] && lead[block] >= 0;
            }

            return blocks;
        }

        /// <summary>Takes the battlefield's blocks (<see cref="GroundOf"/>); false, and nothing changed, for a map of another size.</summary>
        public bool LeaveForLast(bool[] blocks)
        {
            if (blocks.Length == 0 || blocks.Length != this.seen.Length)
            {
                return false;
            }

            this.battlefield = blocks;
            return true;
        }

        /// <summary>Whether a grid cell is on the battlefield's ground, the castle being open.</summary>
        public bool OnBattlefield(Vector2 cell)
        {
            var x = (int)(cell.X / BlockCells);
            var y = (int)(cell.Y / BlockCells);
            return x >= 0 && y >= 0 && x < this.blocksX && y < this.blocksY && this.OnBattlefield((y * this.blocksX) + x);
        }

        private bool OnBattlefield(int block) => this.battlefield.Length > 0 && this.battlefield[block];

        /// <summary>The battlefield's blocks as bytes, kept beside <see cref="Save"/>: a bit a block; empty while there is none.</summary>
        public byte[] SaveBattlefield()
        {
            var bytes = new byte[(this.battlefield.Length + 7) / 8];
            Pack(this.battlefield, bytes);
            return bytes;
        }

        /// <summary>Blocks kept by <see cref="SaveBattlefield"/>, after <see cref="Load"/> gave the map its size; false, and nothing changed, for bytes that are not this map's.</summary>
        public bool LoadBattlefield(byte[] bytes) =>
            bytes.Length > 0 && bytes.Length == (this.seen.Length + 7) / 8 && this.LeaveForLast(Unpack(bytes, this.seen.Length));
    }
}
