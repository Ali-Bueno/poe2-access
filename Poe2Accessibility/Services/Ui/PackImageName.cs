namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    ///     The name of a supporter pack or pack series from its downloaded picture, the only name the shop's Packages tab
    ///     shows: "…/PaymentPackage/es_ES/returnoftheancientsbloodreaver_thumb_poe2.png|0,0,0,0|1" is "Return of the Ancients
    ///     Bloodreaver" (UI dumps 2026-12-12, docs/research/shop.md). The stem is one lower-case run, cut into the phrases of
    ///     the game's own cosmetic names (<see cref="CosmeticIcons"/>), which carry the packs' words. Pure.
    /// </summary>
    public static class PackImageName
    {
        private const string Folder = "/PaymentPackage/";

        /// <summary>The longest run of a cosmetic name's words taken as one phrase ("Return of the Ancients").</summary>
        private const int MaxPhraseWords = 5;

        /// <summary>A letter no phrase covers costs this many phrases, so the cut takes any phrases over loose letters.</summary>
        private const int LooseLetterCost = 100;

        /// <summary>Parts of the file name that say which picture of the pack it is, not its name.</summary>
        private static readonly string[] Suffixes = { "_poe2", "_thumb", "_title", "_bg" };

        private const string GamePrefix = "poe2";

        /// <summary>"returnoftheancientsbloodreaver": the file's stem without the picture's kind and the game's name; null for another picture.</summary>
        public static string? Stem(string textureKey)
        {
            var path = textureKey.Split('|')[0].Replace('\\', '/');
            var at = path.IndexOf(Folder, StringComparison.OrdinalIgnoreCase);
            if (at < 0)
            {
                return null;
            }

            var stem = System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            foreach (var suffix in Suffixes)
            {
                var cut = stem.IndexOf(suffix, StringComparison.Ordinal);
                stem = cut > 0 ? stem[..cut] : stem;
            }

            stem = stem.StartsWith(GamePrefix, StringComparison.Ordinal) && stem.Length > GamePrefix.Length ? stem[GamePrefix.Length..] : stem;
            return stem.Length > 0 ? stem : null;
        }

        /// <summary>Every run of up to five words of the names, by its letters run together ("returnoftheancients" → "Return of the Ancients").</summary>
        public static Dictionary<string, string> Phrases(IEnumerable<string> names)
        {
            var phrases = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var name in names)
            {
                var words = name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Select(word => new string(word.Where(char.IsLetterOrDigit).ToArray()))
                    .Where(word => word.Length > 0)
                    .ToList();
                for (var start = 0; start < words.Count; start++)
                {
                    for (var count = 1; count <= MaxPhraseWords && start + count <= words.Count; count++)
                    {
                        var run = words.GetRange(start, count);
                        phrases.TryAdd(string.Concat(run).ToLowerInvariant(), string.Join(" ", run));
                    }
                }
            }

            return phrases;
        }

        /// <summary>The stem cut into the fewest phrases; letters no phrase covers are kept as they are, first one in capital.</summary>
        public static string Words(string stem, IReadOnlyDictionary<string, string> phrases)
        {
            // best[i]: the cheapest cut of stem[..i], and where its last part starts and whether that part is a phrase.
            var cost = new int[stem.Length + 1];
            var from = new int[stem.Length + 1];
            var phrase = new bool[stem.Length + 1];
            Array.Fill(cost, int.MaxValue);
            cost[0] = 0;
            for (var end = 1; end <= stem.Length; end++)
            {
                if (cost[end - 1] != int.MaxValue && cost[end - 1] + LooseLetterCost < cost[end])
                {
                    (cost[end], from[end], phrase[end]) = (cost[end - 1] + LooseLetterCost, end - 1, false);
                }

                for (var start = 0; start < end; start++)
                {
                    if (cost[start] != int.MaxValue && cost[start] + 1 < cost[end] && phrases.ContainsKey(stem[start..end]))
                    {
                        (cost[end], from[end], phrase[end]) = (cost[start] + 1, start, true);
                    }
                }
            }

            var parts = new List<string>();
            var loose = string.Empty;
            for (var end = stem.Length; end > 0; end = from[end])
            {
                if (phrase[end])
                {
                    AddLoose(parts, ref loose);
                    parts.Add(phrases[stem[from[end]..end]]);
                }
                else
                {
                    loose = stem[from[end]..end] + loose;
                }
            }

            AddLoose(parts, ref loose);
            parts.Reverse();
            return string.Join(" ", parts);
        }

        /// <summary>The pack's name from its picture's texture key, or empty when the picture is no pack's.</summary>
        public static string Name(string textureKey, IReadOnlyDictionary<string, string> phrases) =>
            Stem(textureKey) is { } stem ? Words(stem, phrases) : string.Empty;

        private static void AddLoose(List<string> parts, ref string loose)
        {
            if (loose.Length > 0)
            {
                parts.Add(char.ToUpperInvariant(loose[0]) + loose[1..]);
                loose = string.Empty;
            }
        }
    }
}
