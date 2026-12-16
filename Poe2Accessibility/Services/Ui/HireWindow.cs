namespace Poe2Accessibility.Services
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;

    /// <summary>One text of the Conquerors' hire box and where it lies: outside both parts, in the troop's part, in the amount frame.</summary>
    public readonly record struct HireText(string Text, HirePart Part, bool InCostFrame = false);

    public enum HirePart
    {
        Title,

        /// <summary>The troop's name, count, power, cost, description and properties (`main_stack`).</summary>
        Troop,

        /// <summary>The amount, the total and the hire button (the `unit_hiring_frame` beside the troop's part).</summary>
        Amount,
    }

    /// <summary>
    ///     What the Conquerors' hire box shows (UI dump 2026-12-13, docs/research/conquerors-league.md): the pin's name, the troop,
    ///     how many are available, its power and cost each, the amount to hire with its total, and the lines after them.
    /// </summary>
    public sealed record HireWindow(string Title, string Troop, string Available, string Power, string Cost, string Amount, string Total, IReadOnlyList<string> Notes)
    {
        private static readonly Regex LeadingNumber = new(@"^\s*(\d[\d.,]*)", RegexOptions.Compiled);
        // Power can include the squad total, e.g. "5 (75)". A percentage or text is a separate property.
        private static readonly Regex UnitValue = new(@"^\s*(\d[\d.,]*)(?:\s*\([\d.,\s]+\))?\s*$", RegexOptions.Compiled);
        private static readonly Regex Bare = new(@"^\s*\d[\d.,\s]*$", RegexOptions.Compiled);

        /// <summary>The line said with the box's focus: the pin, then the troop and what it gives.</summary>
        public string Intro => Announcements.HireIntro(this.Title, this.Troop, this.Available, this.Power, this.Cost);

        /// <summary>What the amount and the total say now.</summary>
        public string Offer => this.Amount.Length == 0 ? string.Empty : Announcements.HireOffer(this.Amount, this.Total);

        /// <summary>How many troops the amount asks for, from the field's own text ("15 unidades").</summary>
        public int Count => LeadingNumber.Match(this.Amount) is { Success: true } match && int.TryParse(match.Groups[1].Value.Replace(".", string.Empty).Replace(",", string.Empty), out var count) ? count : 0;

        /// <summary>The box from its texts in tree order, by what each is: labels end in ':', the first bare number is the count.</summary>
        public static HireWindow From(IReadOnlyList<HireText> texts)
        {
            string title = string.Empty, troop = string.Empty, available = string.Empty, power = string.Empty, cost = string.Empty, amount = string.Empty, total = string.Empty;
            var notes = new List<string>();
            var troopTexts = texts.Where(text => text.Part == HirePart.Troop).ToList();
            for (var i = 0; i < troopTexts.Count; i++)
            {
                var text = troopTexts[i].Text.Trim();
                if (text.EndsWith(':') && i + 1 < troopTexts.Count)
                {
                    var next = troopTexts[i + 1].Text.Trim();
                    var value = UnitValue.Match(next);
                    if (value.Success && cost.Length == 0)
                    {
                        // The cost frame can be unnamed, in which case it follows power.
                        if (troopTexts[i].InCostFrame || troopTexts[i + 1].InCostFrame || power.Length > 0)
                        {
                            cost = value.Groups[1].Value;
                        }
                        else
                        {
                            power = value.Groups[1].Value;
                        }

                        i++;
                        continue;
                    }

                    if (!next.EndsWith(':') && next.Length > 0)
                    {
                        text = $"{text} {next}";
                        i++;
                    }
                }

                if (Bare.IsMatch(text) && available.Length == 0)
                {
                    available = text;
                }
                else if (text.Any(char.IsLetter) && (troop.Length == 0 || (available.Length == 0 && power.Length == 0 && cost.Length == 0)))
                {
                    troop = troop.Length == 0 ? text : $"{troop} {text}";
                }
                else if (text.Length > 0)
                {
                    notes.Add(text);
                }
            }

            title = texts.FirstOrDefault(text => text.Part == HirePart.Title).Text?.Trim() ?? string.Empty;
            foreach (var text in texts.Where(text => text.Part == HirePart.Amount).Select(text => text.Text.Trim()))
            {
                if (Bare.IsMatch(text))
                {
                    total = text;
                }
                else if (amount.Length == 0 && text.Any(char.IsDigit) && text.Any(char.IsLetter))
                {
                    amount = text;
                }
            }

            return new HireWindow(title, troop, available, power, cost, amount, total, notes);
        }
    }
}
