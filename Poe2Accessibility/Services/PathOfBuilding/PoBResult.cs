namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;

    /// <summary>One version's numbers from Path of Building, by its output keys ("Life", "FullDPS"…).</summary>
    public sealed class PoBNumbers
    {
        private readonly IReadOnlyDictionary<string, string> values;

        public PoBNumbers(IReadOnlyDictionary<string, string> values) => this.values = values;

        /// <summary>Gets the error Path of Building gave for this version; null when it calculated.</summary>
        public string? Error => this.values.TryGetValue("error", out var error) ? error : this.values.ContainsKey("ok") ? null : "no result";

        /// <summary>Gets the skill it calculated ("Explosive Grenade"); empty when none.</summary>
        public string MainSkill => this.values.TryGetValue("MainSkill", out var skill) ? skill : string.Empty;

        /// <summary>The part of the main skill calculated, when it has parts ("Blood Waves"); empty otherwise.</summary>
        public string MainSkillPart => this.values.TryGetValue("MainSkillPart", out var part) ? part : string.Empty;

        /// <summary>Gets the ascendancy it found from the passives taken; empty when none.</summary>
        public string Ascendancy => this.values.TryGetValue("Ascendancy", out var ascendancy) ? ascendancy : string.Empty;

        /// <summary>The main skill's damage per second (hits, damage over time and the rest of it together).</summary>
        public double MainDps => this[MainDpsKey];

        /// <summary>All skills' damage per second together, each used at its full rate (Path of Building's "Full DPS").</summary>
        public double AllDps => this[AllDpsKey];

        public const string MainDpsKey = "CombinedDPS", AllDpsKey = "FullDPS";

        /// <summary>A number; 0 when Path of Building gave none.</summary>
        public double this[string key] =>
            this.values.TryGetValue(key, out var text) && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : 0;

        public bool Has(string key) => this.values.ContainsKey(key);
    }

    /// <summary>
    ///     The helper's output file read: "key=value" lines, "v1." before the first version's keys. A difference between two
    ///     versions, the biggest things first. Pure.
    /// </summary>
    public static class PoBResult
    {
        /// <summary>The numbers told when one thing changes, in the order said: what a player looks at first.</summary>
        public static readonly string[] Compared =
        {
            PoBNumbers.AllDpsKey, PoBNumbers.MainDpsKey, "Life", "EnergyShield", "Mana", "Spirit", "TotalEHP", "FireResist", "ColdResist", "LightningResist", "ChaosResist",
            "Armour", "Evasion", "EffectiveBlockChance", "DeflectChance", "Str", "Dex", "Int", "EffectiveMovementSpeedMod",
        };

        /// <summary>The versions in the file's order, and the error of the whole run (null when it ran).</summary>
        public static (IReadOnlyList<PoBNumbers> Versions, string? Error) Read(IEnumerable<string> lines)
        {
            var versions = new SortedDictionary<int, Dictionary<string, string>>();
            string? error = null;
            var finished = false;
            foreach (var line in lines)
            {
                var equals = line.IndexOf('=');
                if (equals <= 0)
                {
                    continue;
                }

                var key = line[..equals];
                var value = line[(equals + 1)..];
                if (key == "error")
                {
                    error = Clean(value);
                }
                else if (key == "ok")
                {
                    finished = true;
                }
                else if (key.Length > 2 && key[0] == 'v' && key.IndexOf('.') is var dot and > 1 && int.TryParse(key[1..dot], NumberStyles.None, CultureInfo.InvariantCulture, out var index))
                {
                    if (!versions.TryGetValue(index, out var numbers))
                    {
                        versions[index] = numbers = new Dictionary<string, string>(StringComparer.Ordinal);
                    }

                    numbers[key[(dot + 1)..]] = key[(dot + 1)..] == "error" ? Clean(value) : value;
                }
            }

            error ??= finished ? null : "no result";
            return (versions.Values.Select(numbers => new PoBNumbers(numbers)).ToList(), error);
        }

        /// <summary>A number of a version by a <see cref="Compared"/> name.</summary>
        public static double Value(PoBNumbers numbers, string name) => numbers[name];

        /// <summary>What differs from <paramref name="before"/> to <paramref name="after"/>: each number that changed, in <see cref="Compared"/>'s order.</summary>
        public static IReadOnlyList<(string Name, double Before, double After)> Changes(PoBNumbers before, PoBNumbers after) =>
            Compared.Select(name => (name, Value(before, name), Value(after, name)))
                .Where(change => Math.Abs(change.Item3 - change.Item2) >= Smallest(change.name))
                .ToList();

        /// <summary>The least change worth saying: a whole point, a hundredth of the movement speed's multiplier.</summary>
        private static double Smallest(string name) => name == "EffectiveMovementSpeedMod" ? 0.005 : 0.5;

        /// <summary>Path of Building's colour codes ("^1", "^xE05030") and line breaks out of a message.</summary>
        private static string Clean(string message) =>
            System.Text.RegularExpressions.Regex.Replace(message, @"\^(x[0-9A-Fa-f]{6}|\d)", string.Empty).Replace(" | ", ": ").Trim();
    }
}
