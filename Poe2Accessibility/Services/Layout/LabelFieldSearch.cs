namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>The three places a label keeps its text at: with its markup, stripped, and a copy of the stripped one.</summary>
    /// <param name="Tagged">The text with its markup.</param>
    /// <param name="Text">The stripped text.</param>
    /// <param name="Copy">The second stripped text, equal to the first.</param>
    public readonly record struct LabelFields(int Tagged, int Text, int Copy);

    /// <summary>
    ///     Where the labels keep their texts and their colour when a game update moves each on its own, as 1.0 did: the markup
    ///     moved alone, so no one shift brought the three texts back and every button lost its words in silence. Needs no
    ///     measured place: a label says its own text at exactly three places, and a crowd of them keeps one colour each at one.
    ///     Pure: the bytes and the decoder are given.
    /// </summary>
    public static class LabelFieldSearch
    {
        /// <summary>Different texts that must read at the same three places: fonts repeat too, but there are three or four of them.</summary>
        public const int MinTexts = 6;

        /// <summary>Different colours a crowd of labels must show at the colour's place.</summary>
        public const int MinColors = 6;

        /// <summary>Labels a colour is judged on.</summary>
        public const int MinColorLabels = 30;

        /// <summary>A text shorter than this could repeat by chance.</summary>
        private const int MinLength = 2;

        private const int Places = 3;

        /// <summary>
        ///     The three places where <paramref name="labels"/> repeat their own text (<paramref name="textAt"/>); null unless
        ///     <see cref="MinTexts"/> different texts agree on them and no other three places come near. A label with markup
        ///     repeats it at two of them only: the third is then the tagged one; with no such label, the first is.
        /// </summary>
        public static LabelFields? Texts(IReadOnlyList<byte[]> labels, Func<byte[], int, string?> textAt, int step)
        {
            var triples = new Dictionary<(int First, int Second, int Third), HashSet<string>>();
            var pairs = new Dictionary<(int First, int Second), int>();
            foreach (var label in labels)
            {
                var places = new Dictionary<string, List<int>>(StringComparer.Ordinal);
                for (var at = 0; at < label.Length; at += step)
                {
                    if (textAt(label, at) is not { Length: >= MinLength } text)
                    {
                        continue;
                    }

                    if (!places.TryGetValue(text, out var held))
                    {
                        places[text] = held = new List<int>();
                    }

                    held.Add(at);
                }

                foreach (var (text, held) in places)
                {
                    if (held.Count == Places)
                    {
                        var triple = (held[0], held[1], held[2]);
                        if (!triples.TryGetValue(triple, out var texts))
                        {
                            triples[triple] = texts = new HashSet<string>(StringComparer.Ordinal);
                        }

                        texts.Add(text);
                    }
                    else if (held.Count == Places - 1)
                    {
                        pairs[(held[0], held[1])] = pairs.GetValueOrDefault((held[0], held[1])) + 1;
                    }
                }
            }

            var ranked = triples.OrderByDescending(triple => triple.Value.Count).Take(2).ToList();
            if (ranked.Count == 0 || ranked[0].Value.Count < MinTexts || (ranked.Count > 1 && ranked[1].Value.Count * 2 > ranked[0].Value.Count))
            {
                return null;
            }

            var (first, second, third) = ranked[0].Key;
            var withoutFirst = pairs.GetValueOrDefault((second, third));
            var withoutSecond = pairs.GetValueOrDefault((first, third));
            var withoutThird = pairs.GetValueOrDefault((first, second));
            return withoutSecond > withoutFirst && withoutSecond >= withoutThird ? new LabelFields(second, first, third)
                : withoutThird > withoutFirst ? new LabelFields(third, first, second)
                : new LabelFields(first, second, third);
        }

        /// <summary>
        ///     The colour's place (opaque ARGB): nearly every one of <paramref name="labels"/> holds an opaque colour there and
        ///     they show at least <see cref="MinColors"/> different ones, twice as many as at any other place; null when none does.
        /// </summary>
        public static int? Color(IReadOnlyList<byte[]> labels)
        {
            if (labels.Count < MinColorLabels)
            {
                return null;
            }

            var ranked = new List<(int Place, int Colors)>();
            var last = labels.Min(label => label.Length) - sizeof(uint);
            for (var at = 0; at <= last; at += sizeof(uint))
            {
                var colors = new HashSet<uint>();
                var opaque = 0;
                foreach (var label in labels)
                {
                    var color = BitConverter.ToUInt32(label, at);
                    if (color >> 24 == 0xFF)
                    {
                        opaque++;
                        colors.Add(color);
                    }
                }

                if (opaque * 10 >= labels.Count * 9)
                {
                    ranked.Add((at, colors.Count));
                }
            }

            var best = ranked.OrderByDescending(place => place.Colors).Take(2).ToList();
            return best.Count > 0 && best[0].Colors >= MinColors && (best.Count == 1 || best[1].Colors * 2 <= best[0].Colors) ? best[0].Place : null;
        }
    }
}
