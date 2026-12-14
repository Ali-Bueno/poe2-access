namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text.RegularExpressions;

    /// <summary>
    ///     The tooltip of a Conquerors mission map's pin said name first (docs/research/conquerors-league.md): the game draws
    ///     the name last, after a long description, and a recruitment pin's troop count as a bare number.
    /// </summary>
    public static class MissionPinLine
    {
        private static readonly Regex Bare = new(@"^\s*\d+\s*$", RegexOptions.Compiled);

        /// <summary>The index of the one text drawn in a face of its own (the title), else -1; bare numbers do not count.</summary>
        public static int TitleByFont(IReadOnlyList<string> texts, IReadOnlyList<string> faces)
        {
            var words = Enumerable.Range(0, Math.Min(texts.Count, faces.Count)).Where(i => !Bare.IsMatch(texts[i]) && faces[i].Length > 0).ToList();
            var groups = words.GroupBy(i => faces[i]).ToList();
            return groups.Count == 2 && groups.Count(group => group.Count() == 1) == 1 ? groups.First(group => group.Count() == 1).Single() : -1;
        }

        /// <summary>
        ///     The pin's line, or null when the texts are not a pin's (they are then said as they come).
        /// </summary>
        /// <param name="levelStart">What the monster level text starts with, from the game's own label; empty when unknown.</param>
        /// <param name="have">The bar's supplies and army power by <see cref="Announcements.SuppliesUnit"/> and <see cref="Announcements.PowerUnit"/>.</param>
        public static string? Build(IReadOnlyList<string> texts, int titleIndex, string levelStart, IReadOnlyDictionary<string, long> have)
        {
            // A label and the number drawn after it are one text ("Poder del enemigo:" "409").
            var entries = new List<(int At, string Text)>();
            for (var i = 0; i < texts.Count; i++)
            {
                if (!Bare.IsMatch(texts[i]) && texts[i].TrimEnd().EndsWith(':') && i + 1 < texts.Count && Bare.IsMatch(texts[i + 1]))
                {
                    entries.Add((i, $"{texts[i].Trim()} {texts[i + 1].Trim()}"));
                    i++;
                }
                else if (!Bare.IsMatch(texts[i]))
                {
                    entries.Add((i, texts[i].Trim()));
                }
            }

            var numbers = texts.Where(text => Bare.IsMatch(text)).ToList();
            var title = titleIndex >= 0 && titleIndex < texts.Count && !Bare.IsMatch(texts[titleIndex]) ? titleIndex
                : levelStart.Length > 0 && entries.Any(entry => entry.Text.StartsWith(levelStart, StringComparison.Ordinal)) ? entries[^1].At
                : entries.Count == 1 ? entries[0].At
                : -1;
            if (title < 0)
            {
                return null;
            }

            var name = texts[title].Trim();
            var rest = entries.Where(entry => entry.At != title).ToList();
            if (rest.Count == 0)
            {
                return numbers.Count == 1 ? Announcements.PinRecruits(name, int.Parse(numbers[0].Trim(), CultureInfo.InvariantCulture)) : null;
            }

            var asked = rest.FindIndex(entry => MapOpening.Amounts(entry.Text).Count > 0);
            if (asked < 0)
            {
                return null;
            }

            var label = asked > 0 && rest[asked - 1].Text.EndsWith(':') ? rest[asked - 1] : default;
            var others = rest.Where((entry, i) => i != asked && (label.Text == null || i != asked - 1)).Select(entry => entry.Text).ToList();
            var level = others.Where(text => levelStart.Length > 0 && text.StartsWith(levelStart, StringComparison.Ordinal)).ToList();
            var description = others.Except(level).OrderByDescending(text => text.Length).FirstOrDefault() ?? string.Empty;
            var enemy = others.Except(level).Where(text => text != description);
            var requirement = Announcements.PinRequirement(label.Text ?? string.Empty, rest[asked].Text, Verdict(MapOpening.Amounts(rest[asked].Text), have));
            return Announcements.Sentences(new[] { name, requirement }.Concat(enemy).Concat(level).Append(description));
        }

        /// <summary>Whether the bar covers the requirement: "tienes suficiente", what is short, or empty when the bar's numbers are unknown.</summary>
        private static string Verdict(IReadOnlyList<(string Unit, string Amount)> asked, IReadOnlyDictionary<string, long> have)
        {
            var lacking = new List<string>();
            var known = false;
            foreach (var (unit, amount) in asked)
            {
                if (!have.TryGetValue(unit, out var owned) || Digits(amount) is not { } need)
                {
                    continue;
                }

                known = true;
                if (need > owned)
                {
                    lacking.Add(unit == Announcements.PowerUnit ? Announcements.PinShortPower(owned) : Announcements.PinShortOf(unit, need - owned));
                }
            }

            return !known ? string.Empty : lacking.Count == 0 ? Announcements.PinEnough : string.Join(", ", lacking);
        }

        /// <summary>A number as the game writes it ("3.650", "3,650"): its digits.</summary>
        public static long? Digits(string text)
        {
            var digits = new string(text.Where(char.IsDigit).ToArray());
            return long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var value) ? value : null;
        }
    }
}
