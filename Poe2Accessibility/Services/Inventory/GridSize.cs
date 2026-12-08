namespace Poe2Accessibility.Services
{
    using System;

    /// <summary>
    ///     An inventory grid as many cells wide and high as the server inventory it shows (field audit K3): its unscaled size
    ///     over its cell size is that inventory's TotalBoxes both ways. Live 2026-12-08: the bag 960 x 400 over 80 is 12 x 5,
    ///     a weapon slot 103.18 x 206.36 over 51.59 is 2 x 4, a ring, body armour and belt 1 x 1, 2 x 3, 2 x 1. Not so for a
    ///     flask slot, a 1 x 1 grid showing the 5 x 2 belt, which is therefore no witness. Pure.
    /// </summary>
    public static class GridSize
    {
        /// <summary>How far a grid's size in cells may be from a whole number (a weapon slot read 2.0000002).</summary>
        private const float Tolerance = 0.02f;

        public static bool Matches(float width, float height, float cell, int columns, int rows, int maxCells) =>
            cell > 0 && columns > 0 && columns <= maxCells && rows > 0 && rows <= maxCells &&
            MathF.Abs((width / cell) - columns) < Tolerance && MathF.Abs((height / cell) - rows) < Tolerance;
    }
}
