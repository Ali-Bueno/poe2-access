namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;

    /// <summary>
    ///     The tooltip of the ground item the game targets, read on the L3 hold: the game's own lines, briefly (the
    ///     contributor, 2026-12-18: "as brief as possible, so you can manage your inventory"). What the HUD shows of it is in
    ///     the play log of 2026-12-17 ("Wicker Tiara | Helmet | Energy Shield: 29 | Requires: 17 Intelligence |
    ///     Unidentified"); the tagged forms are the bag's (Fixtures/inspect-layers.txt). Pure.
    /// </summary>
    public static class GroundItemTooltip
    {
        /// <summary>The value block a requirements line opens after its label; inside it each requirement is tagged again.</summary>
        private const string ValueBlock = "<valuedefault>{";

        /// <summary>A tag block inside the value block: "Level &lt;valuedefault&gt;{5}", "&lt;unmet&gt;{21} Int".</summary>
        private static readonly Regex InnerTag = new(@"<\w+>\{", RegexOptions.Compiled);

        /// <summary>A stack's size, which the spoken name already carries: "Stack Size: 1/40", "Stack Size: 6/10,000".</summary>
        private static readonly Regex StackSize = new(@"^[^:：]+[:：]\s*[\d.,\s]+/[\d.,\s]+$", RegexOptions.Compiled);

        /// <summary>One text of the tooltip: as shown, and with the game's markup (glyphs, coloured values).</summary>
        public readonly record struct Line(string Text, string Tagged);

        /// <summary>
        ///     Whether a HUD text is the item's title: its title or base name, also as one line of a text holding both (an
        ///     identified rare's "Corruption Horn. Wicker Tiara", play log 2026-12-17).
        /// </summary>
        public static bool IsTitle(string text, GroundTooltip.Item item) => TitleRest(text, item) != null;

        /// <summary>
        ///     What a title text shows beside the item's own name: a rare's or a unique's base ("Wicker Tiara" of "Corruption
        ///     Horn. Wicker Tiara"), empty when the text is the name alone, null when it is no title. Its two lines are joined
        ///     by ". ", or by a space when the name ends in a short word (<see cref="Announcements.JoinLines"/>: "Cuerno de ira
        ///     Tiara de mimbre").
        /// </summary>
        public static string? TitleRest(string text, GroundTooltip.Item item)
        {
            bool Names(string part) => (item.Title.Length > 0 && part == item.Title) || (item.BaseName.Length > 0 && part == item.BaseName);
            var shown = text.Trim();
            if (item.Title.Length > 0 && shown == item.Title)
            {
                return string.Empty;
            }

            if (item.BaseName.Length > 0 && shown == item.BaseName)
            {
                return item.BaseName; // a rare's base as a text of its own; said unless the spoken name has it
            }

            // The quality word of an item with quality: "Superior Riveted Mitts" for "Riveted Mitts" (play log 2026-12-17).
            // The mod knows no list of that word, whose place differs by language: one word more, before or after.
            if (new[] { item.Title, item.BaseName }.Any(name => name.Length > 0 && OneWordMore(shown, name)))
            {
                return string.Empty;
            }

            if (item.Title.Length > 0 && item.BaseName.Length > 0 && item.Title != item.BaseName &&
                (shown == $"{item.Title}. {item.BaseName}" || shown == $"{item.Title} {item.BaseName}"))
            {
                return item.BaseName;
            }

            var parts = shown.Split(". ").Select(part => part.Trim()).ToList();
            return parts.Any(Names) ? string.Join(". ", parts.Where(part => part != item.Title)) : null;
        }

        /// <summary>Whether a text is a name with one word before or after it.</summary>
        private static bool OneWordMore(string shown, string name)
        {
            static bool OneWord(string word) => word.Length > 0 && !word.Any(char.IsWhiteSpace) && !word.Contains('.');
            return (shown.EndsWith(" " + name, StringComparison.Ordinal) && OneWord(shown[..^(name.Length + 1)])) ||
                   (shown.StartsWith(name + " ", StringComparison.Ordinal) && OneWord(shown[(name.Length + 1)..]));
        }

        /// <summary>
        ///     Whether a line is the item's requirements, told by its markup in any language: after the label, a value block
        ///     that holds tagged values ("Requires: &lt;valuedefault&gt;{Level &lt;valuedefault&gt;{5}, &lt;valuedefault&gt;{11} Int}").
        ///     Every requirements line of the bag fixtures has it and no other line does; a line that cannot be told is kept.
        /// </summary>
        public static bool IsRequirementLine(string tagged)
        {
            var colon = tagged.IndexOfAny(new[] { ':', '：' });
            if (colon <= 0)
            {
                return false;
            }

            var value = tagged[(colon + 1)..].TrimStart();
            return value.StartsWith(ValueBlock, StringComparison.Ordinal) && InnerTag.IsMatch(value[ValueBlock.Length..]);
        }

        /// <summary>
        ///     Which HUD texts are the tooltip: those under the highest parent of the title that holds no text known to be the
        ///     HUD's own (<paramref name="outside"/>: quest lines, gauges, the skill bar's alerts) and nothing before the title
        ///     but bare counts (<paramref name="numbers"/>; every ground tooltip in the play log of 2026-12-17 starts with its
        ///     title, after a stack's count). <paramref name="chains"/> holds each text's element, then its parents up to the
        ///     HUD layer <paramref name="root"/>, which is never taken; a chain that does not reach it was cut by a read that
        ///     failed and proves nothing. Empty when no outsider reaches the root (the whole HUD could pass for the item), the
        ///     title's own chain does not, or an outsider or another text sits beside the title. MEASURED 2026-12-19: the
        ///     ground tooltip is the HUD's child 22 with nothing else under it, which this rule takes
        ///     (docs/research/ui-layers.md, gameplay layers).
        /// </summary>
        public static IReadOnlyList<int> Members(
            IReadOnlyList<IReadOnlyList<IntPtr>> chains, int title, IReadOnlyCollection<int> outside, IReadOnlyCollection<int> numbers, IntPtr root)
        {
            bool Whole(int index) => chains[index].Count > 1 && chains[index][^1] == root;
            if (title < 0 || title >= chains.Count || !Whole(title))
            {
                return Array.Empty<int>();
            }

            var known = outside.Where(index => index != title && index >= 0 && index < chains.Count && Whole(index)).ToList();
            if (known.Count == 0)
            {
                return Array.Empty<int>();
            }

            var titleChain = chains[title];
            IntPtr? container = null;
            for (var at = 1; at < titleChain.Count - 1; at++)
            {
                var parent = titleChain[at];
                var before = Enumerable.Range(0, title).Any(index => !numbers.Contains(index) && chains[index].Contains(parent));
                if (before || known.Any(index => chains[index].Contains(parent)))
                {
                    break; // every parent above holds it too
                }

                container = parent;
            }

            return container is { } holder
                ? Enumerable.Range(0, chains.Count).Where(index => chains[index].Contains(holder)).ToList()
                : Array.Empty<int>();
        }

        /// <summary>
        ///     What the hold says: the item's spoken name (else the title shown, for gold), the base a rare's or a unique's
        ///     title shows under its name (<see cref="TitleRest"/>), what the character does not meet
        ///     ("Cannot use: Level 22, 28 Str"), then the other lines in the tooltip's order. Left out: the title, bare counts,
        ///     button hints ("X to use…"), the stack size, and a requirements line once its unmet values are said.
        /// </summary>
        public static string Speech(GroundTooltip.Item item, string shownTitle, IReadOnlyList<Line> lines)
        {
            var name = item.Spoken.Length > 0 ? item.Spoken : shownTitle;
            var unmet = new List<string>();
            var bases = new List<string>();
            var said = new List<string>();
            foreach (var line in lines)
            {
                var text = line.Text.Trim();
                if (TitleRest(text, item) is { } rest)
                {
                    if (rest.Length > 0 && !name.Contains(rest, StringComparison.Ordinal) && !bases.Contains(rest))
                    {
                        bases.Add(rest);
                    }

                    continue;
                }

                if (text.Length == 0 || ScreenReadout.IsNumber(text) || ControllerGlyphs.HasGlyphs(line.Tagged) || StackSize.IsMatch(text))
                {
                    continue;
                }

                if (IsRequirementLine(line.Tagged))
                {
                    unmet.AddRange(UnmetRequirements.Of(line.Tagged).Where(requirement => !unmet.Contains(requirement)));
                    continue;
                }

                if (!said.Contains(text))
                {
                    said.Add(text);
                }
            }

            var parts = new List<string> { name };
            parts.AddRange(bases);
            if (unmet.Count > 0)
            {
                parts.Add(Announcements.Unmet(string.Join(", ", unmet)));
            }

            parts.AddRange(said);
            return Announcements.Sentences(parts);
        }
    }
}
