namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Linq;

    /// <summary>
    ///     A world object's choice panel laid out on screen: its choice boxes in reading order, each with the text block
    ///     drawn beside it (the Medallion's two halves and their bonuses, docs/research/world-panels.md).
    /// </summary>
    public static class WorldChoices
    {
        /// <summary>
        ///     What an object's label panel says before anything is focused: its name then its lines ("Caja fuerte del investigador,
        ///     Protegida por 5 grupos de monstruos"), each once, the generic type word dropped when the name already holds it.
        /// </summary>
        public static string LabelLine(string name, IEnumerable<string> lines)
        {
            var parts = new List<string>();
            foreach (var text in new[] { name }.Concat(lines).Select(text => text.Trim()).Where(text => text.Length > 0))
            {
                if (!parts.Any(known => known.Contains(text, StringComparison.OrdinalIgnoreCase)))
                {
                    parts.RemoveAll(known => text.Contains(known, StringComparison.OrdinalIgnoreCase));
                    parts.Add(text);
                }
            }

            return string.Join(", ", parts);
        }

        /// <summary>The boxes' indexes in reading order: rows from the top, each row from the left.</summary>
        public static IReadOnlyList<int> ReadingOrder(IReadOnlyList<RectangleF> boxes)
        {
            var rows = new List<List<int>>();
            foreach (var index in Enumerable.Range(0, boxes.Count).OrderBy(index => Middle(boxes[index]).Y))
            {
                var row = rows.Count > 0 ? rows[^1] : null;
                var middle = Middle(boxes[index]).Y;
                if (row != null && middle >= boxes[row[0]].Top && middle <= boxes[row[0]].Bottom)
                {
                    row.Add(index);
                }
                else
                {
                    rows.Add(new List<int> { index });
                }
            }

            return rows.SelectMany(row => row.OrderBy(index => Middle(boxes[index]).X)).ToList();
        }

        /// <summary>Each box's caption, the index of the nearest text block no closer box took; -1 when none is left.</summary>
        public static int[] Captions(IReadOnlyList<RectangleF> boxes, IReadOnlyList<RectangleF> texts)
        {
            var captions = Enumerable.Repeat(-1, boxes.Count).ToArray();
            var taken = new bool[texts.Count];
            var pairs = from box in Enumerable.Range(0, boxes.Count)
                        from text in Enumerable.Range(0, texts.Count)
                        orderby Distance(Middle(boxes[box]), Middle(texts[text]))
                        select (Box: box, Text: text);
            foreach (var (box, text) in pairs)
            {
                if (captions[box] < 0 && !taken[text])
                {
                    captions[box] = text;
                    taken[text] = true;
                }
            }

            return captions;
        }

        /// <summary>Each choice's lines with those every choice shares moved last, so a move says what differs first.</summary>
        public static string[][] DifferenceFirst(IReadOnlyList<IReadOnlyList<string>> choices)
        {
            var shared = new HashSet<string>(choices.Count > 1 ? choices[0] : Array.Empty<string>(), StringComparer.Ordinal);
            foreach (var lines in choices.Skip(1))
            {
                shared.IntersectWith(lines);
            }

            return choices.Select(lines => lines.Where(line => !shared.Contains(line)).Concat(lines.Where(shared.Contains)).ToArray()).ToArray();
        }

        private static PointF Middle(RectangleF rect) => new(rect.X + (rect.Width / 2), rect.Y + (rect.Height / 2));

        private static double Distance(PointF a, PointF b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));
    }
}
