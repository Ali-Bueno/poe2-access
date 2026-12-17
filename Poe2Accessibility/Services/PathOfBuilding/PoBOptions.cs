namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;

    /// <summary>One answer of a choice option: the value Path of Building keeps (a number when <paramref name="IsNumber"/>) and its label.</summary>
    public sealed record PoBChoice(string Value, string Label, bool IsNumber);

    /// <summary>
    ///     An option of Path of Building's Configuration tab it shows for a build (the helper's "option=" lines): its name
    ///     (var), kind ("check", "count", "countAllowZero", "integer", "float", "list"), section, label, default, the answers
    ///     of a list and its tooltip.
    /// </summary>
    public sealed record PoBOption(string Var, string Type, string Section, string Label, string Default, IReadOnlyList<PoBChoice> Choices, string Tooltip)
    {
        public bool IsCheck => this.Type == "check";

        public bool IsList => this.Type == "list";

        /// <summary>Gets a value indicating whether the option is a number that cannot go below 0.</summary>
        public bool NotNegative => this.Type is "count" or "countAllowZero";

        /// <summary>The label as said: Path of Building's trailing colon left off ("Rage:" is "Rage").</summary>
        public string Name => this.Label.TrimEnd().TrimEnd(':').Trim();
    }

    /// <summary>A value given Path of Building for an option: the Input element's attribute ("boolean", "number", "string") and value.</summary>
    public sealed record PoBInput(string Var, string Kind, string Value);

    /// <summary>
    ///     Path of Building's options: read from the helper's answer, stepped by the settings menu and written into the
    ///     character file; the player's values remembered per character as "name, a tab, var, a tab, value" lines. Pure.
    /// </summary>
    public static class PoBOptions
    {
        /// <summary>The settings menu's key of an option's entry (then its var) and of a section's submenu (then its name).</summary>
        public const string OptionPrefix = "pob_opt:", SectionPrefix = "pob_menu:";

        /// <summary>The options in an answer's "option=" lines, in Path of Building's order; a line it cannot read is left out.</summary>
        public static IReadOnlyList<PoBOption> Read(IEnumerable<string> lines)
        {
            var options = new List<PoBOption>();
            foreach (var line in lines)
            {
                if (!line.StartsWith("option=", StringComparison.Ordinal))
                {
                    continue;
                }

                var fields = line["option=".Length..].Split('\t');
                if (fields.Length < 5 || fields[0].Length == 0)
                {
                    continue;
                }

                var choices = fields.Length > 5 && fields[5].Length > 0
                    ? fields[5].Split('|').Select(Choice).Where(choice => choice != null).Select(choice => choice!).ToList()
                    : new List<PoBChoice>();
                if (fields[1] == "list" && choices.Count == 0)
                {
                    continue;
                }

                options.Add(new PoBOption(fields[0], fields[1], fields[2], fields[3], fields[4], choices, fields.Length > 6 ? fields[6].Trim() : string.Empty));
            }

            return options;
        }

        /// <summary>The player's values for a character, by var.</summary>
        public static IReadOnlyDictionary<string, string> Values(IEnumerable<string> lines, string character)
        {
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var parts in lines.Select(line => line.Split('\t', 3)).Where(parts => parts.Length == 3 && parts[0] == character))
            {
                values[parts[1]] = parts[2];
            }

            return values;
        }

        /// <summary>Remembers a value for a character; null forgets it (Path of Building's default again).</summary>
        public static void Set(List<string> lines, string character, string var, string? value)
        {
            lines.RemoveAll(line => line.StartsWith($"{character}\t{var}\t", StringComparison.Ordinal));
            if (value != null)
            {
                lines.Add($"{character}\t{var}\t{value}");
            }
        }

        /// <summary>
        ///     The value after a step of the settings menu (left -1, right +1) from <paramref name="current"/> (null: the
        ///     default): a switch turns over; a list goes to the next answer, round; a number moves by a step that grows with it
        ///     (1 up to 10, 5 up to 100, 50 up to 1,000, then 500), not below 0 for a count. Null is the default again: a switch
        ///     or answer back on it, or a number back to an empty default's 0.
        /// </summary>
        public static string? Step(PoBOption option, string? current, int step)
        {
            var now = current ?? option.Default;
            if (option.IsCheck)
            {
                var turned = now == "true" ? "false" : "true";
                return turned == (option.Default == "true" ? "true" : "false") ? null : turned;
            }

            if (option.IsList)
            {
                var at = Math.Max(0, option.Choices.ToList().FindIndex(choice => choice.Value == now));
                var next = option.Choices[SettingsCursor.Wrap(at + step, option.Choices.Count)].Value;
                return next == option.Default ? null : next;
            }

            var number = double.TryParse(now, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : 0;
            var size = Math.Abs(number) switch { < 10 => 1, < 100 => 5, < 1000 => 50, _ => 500 };
            if (step < 0 && Math.Abs(number) is 10 or 100 or 1000)
            {
                size = Math.Abs(number) switch { 10 => 1, 100 => 5, _ => 50 }; // coming down, the smaller step from the edge
            }

            var moved = number + (step * size);
            if (option.NotNegative)
            {
                moved = Math.Max(0, moved);
            }

            var text = moved.ToString(CultureInfo.InvariantCulture);
            return text == option.Default || (option.Default.Length == 0 && moved == 0) ? null : text;
        }

        /// <summary>The Input elements for the values the player set on options Path of Building showed.</summary>
        public static IReadOnlyList<PoBInput> Inputs(IReadOnlyList<PoBOption> options, IReadOnlyDictionary<string, string> values)
        {
            var inputs = new List<PoBInput>();
            foreach (var option in options)
            {
                if (!values.TryGetValue(option.Var, out var value))
                {
                    continue;
                }

                if (option.IsCheck)
                {
                    inputs.Add(new PoBInput(option.Var, "boolean", value == "true" ? "true" : "false"));
                }
                else if (option.IsList)
                {
                    if (option.Choices.FirstOrDefault(choice => choice.Value == value) is { } choice)
                    {
                        inputs.Add(new PoBInput(option.Var, choice.IsNumber ? "number" : "string", choice.Value));
                    }
                }
                else if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                {
                    inputs.Add(new PoBInput(option.Var, "number", value));
                }
            }

            return inputs;
        }

        private static PoBChoice? Choice(string text)
        {
            var colon = text.IndexOf(':');
            if (colon < 0)
            {
                return null;
            }

            var number = text.StartsWith('#');
            return new PoBChoice(text[(number ? 1 : 0)..colon], text[(colon + 1)..].Trim(), number);
        }
    }

    /// <summary>A skill gem's parts as Path of Building lists them (its stat sets): the gem, its granted effect and the parts' labels, the first the default.</summary>
    public sealed record PoBSkillParts(string GemId, string EffectId, IReadOnlyList<string> Labels);

    /// <summary>The skills' parts: read from the helper's "parts=" lines and chosen per character in the settings menu. Pure.</summary>
    public static class PoBParts
    {
        /// <summary>The settings menu's key of a skill's part entry: this, then the gem id.</summary>
        public const string KeyPrefix = "pob_part:";

        public static IReadOnlyList<PoBSkillParts> Read(IEnumerable<string> lines) =>
            lines.Where(line => line.StartsWith("parts=", StringComparison.Ordinal))
                .Select(line => line["parts=".Length..].Split('\t'))
                .Where(fields => fields.Length == 3 && fields[0].Length > 0 && fields[1].Length > 0)
                .Select(fields => new PoBSkillParts(fields[0], fields[1], fields[2].Split('|')))
                .Where(parts => parts.Labels.Count > 1)
                .ToList();

        /// <summary>The part after a step (left -1, right +1), round; null is the first, Path of Building's default.</summary>
        public static string? Step(PoBSkillParts parts, string? current, int step)
        {
            var at = int.TryParse(current, NumberStyles.None, CultureInfo.InvariantCulture, out var chosen) && chosen >= 1 && chosen <= parts.Labels.Count ? chosen - 1 : 0;
            var next = SettingsCursor.Wrap(at + step, parts.Labels.Count);
            return next == 0 ? null : (next + 1).ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>The skills with the parts chosen (by gem id, from 1) on their skill gems.</summary>
        public static IReadOnlyList<PoBSkill> Apply(IReadOnlyList<PoBSkill> skills, IReadOnlyList<PoBSkillParts> known, IReadOnlyDictionary<string, string> chosen) =>
            skills.Select(skill =>
                known.FirstOrDefault(parts => parts.GemId == skill.Skill.Id) is { } parts &&
                chosen.TryGetValue(skill.Skill.Id, out var text) && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var part) &&
                part > 1 && part <= parts.Labels.Count
                    ? skill with { Skill = skill.Skill with { Part = part, EffectId = parts.EffectId } }
                    : skill).ToList();
    }

    /// <summary>A skill that builds up stages, as Path of Building counts them: the gem and the most stages it reaches.</summary>
    public sealed record PoBSkillStages(string GemId, int Most);

    /// <summary>The skills' stages: read from the helper's "stages=" lines and chosen per character, beside the parts. Pure.</summary>
    public static class PoBStages
    {
        /// <summary>The settings menu's key of a skill's stages entry: this, then the gem id.</summary>
        public const string KeyPrefix = "pob_stage:";

        /// <summary>The key a skill's stages are kept by among the parts chosen (the gem id alone is its part's).</summary>
        public static string Stored(string gemId) => "stage:" + gemId;

        public static IReadOnlyList<PoBSkillStages> Read(IEnumerable<string> lines) =>
            lines.Where(line => line.StartsWith("stages=", StringComparison.Ordinal))
                .Select(line => line["stages=".Length..].Split('\t'))
                .Where(fields => fields.Length == 2 && fields[0].Length > 0 && int.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out var most) && most > 1)
                .Select(fields => new PoBSkillStages(fields[0], int.Parse(fields[1], CultureInfo.InvariantCulture)))
                .GroupBy(stages => stages.GemId).Select(group => group.First())
                .ToList();

        /// <summary>The stages counted: the one chosen within 1 and the most, else 1 (Path of Building's own start).</summary>
        public static int Of(PoBSkillStages stages, string? chosen) =>
            int.TryParse(chosen, NumberStyles.None, CultureInfo.InvariantCulture, out var count) && count >= 1 ? Math.Min(count, stages.Most) : 1;

        /// <summary>The stages after a step (left -1, right +1), held within 1 and the most; null is 1, Path of Building's own.</summary>
        public static string? Step(PoBSkillStages stages, string? chosen, int step)
        {
            var next = Math.Clamp(Of(stages, chosen) + step, 1, stages.Most);
            return next == 1 ? null : next.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>The skills with the stages chosen on their skill gems.</summary>
        public static IReadOnlyList<PoBSkill> Apply(IReadOnlyList<PoBSkill> skills, IReadOnlyList<PoBSkillStages> known, IReadOnlyDictionary<string, string> chosen) =>
            skills.Select(skill =>
                known.FirstOrDefault(stages => stages.GemId == skill.Skill.Id) is { } stages && chosen.GetValueOrDefault(Stored(skill.Skill.Id)) is { } text
                    ? skill with { Skill = skill.Skill with { Stages = Of(stages, text) } }
                    : skill).ToList();
    }
}
