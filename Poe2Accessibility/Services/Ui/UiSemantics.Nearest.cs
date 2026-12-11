namespace Poe2Accessibility.Services
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Numerics;

    /// <summary>Pure geometry of <see cref="UiSemantics"/> (compiled into the tests).</summary>
    public sealed partial class UiSemantics
    {
        /// <summary>Index of the first rect holding the point, else of the rect whose centre is nearest; -1 when there are none.</summary>
        internal static int NearestRect(IReadOnlyList<(Vector2 Position, Vector2 Size)> rects, Vector2 point)
        {
            var best = -1;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < rects.Count; i++)
            {
                var (position, size) = rects[i];
                if (point.X >= position.X && point.X <= position.X + size.X && point.Y >= position.Y && point.Y <= position.Y + size.Y)
                {
                    return i;
                }

                var distance = Vector2.Distance(point, position + (size / 2));
                if (distance < bestDistance)
                {
                    (best, bestDistance) = (i, distance);
                }
            }

            return best;
        }

        /// <summary>
        ///     The row and column of rect <paramref name="index"/> among <paramref name="rects"/> laid out in rows, and its row's
        ///     length; a rect starts a new row more than half its height below the row's top, as <see cref="InReadingOrder"/>
        ///     reads them. Null for an index out of range or a single row (nothing for a row to tell). Pure.
        /// </summary>
        internal static (int Row, int Column, int Width)? GridPlace(IReadOnlyList<(Vector2 Position, Vector2 Size)> rects, int index)
        {
            if (index < 0 || index >= rects.Count)
            {
                return null;
            }

            var rows = new List<List<int>>();
            var rowTop = 0f;
            foreach (var at in Enumerable.Range(0, rects.Count).OrderBy(at => rects[at].Position.Y))
            {
                if (rows.Count == 0 || rects[at].Position.Y - rowTop > rects[at].Size.Y / 2)
                {
                    rows.Add(new List<int>());
                    rowTop = rects[at].Position.Y;
                }

                rows[^1].Add(at);
            }

            if (rows.Count < 2)
            {
                return null;
            }

            var row = rows.FindIndex(members => members.Contains(index));
            var ordered = rows[row].OrderBy(at => rects[at].Position.X).ToList();
            return (row, ordered.IndexOf(index), ordered.Count);
        }
    }
}
