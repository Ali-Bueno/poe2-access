namespace Poe2Accessibility.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    /// <summary>
    ///     The totals of the character panel for the dev command `charsheet`, written to the log and never spoken. Each is the
    ///     stat the panel's own table (CharacterPanelStats) builds the line from, read by its Id in catalog/game-ids.txt, with
    ///     where it was held: the Stats component's buff list, its item list, or neither ("absent", which the plugin reads as 0).
    ///     Life, mana, energy shield and level are also given as the Life and Player components hold them, so the two sources check
    ///     each other. Pure.
    /// </summary>
    public static class CharacterSheet
    {
        /// <summary>How every line starts in the log.</summary>
        public const string Prefix = "Character sheet: ";

        /// <summary>Where a held stat was found, or why none was.</summary>
        public enum Source
        {
            Buffs,
            Items,
            Absent,
            NotListed,
        }

        /// <summary>
        ///     What a line's number is: a plain count, a percentage, ten-thousandths shown as a signed percentage, or a cap in
        ///     percent, which neither list holds at the game's default (75% for a resistance): its absence is no 0.
        /// </summary>
        public enum Unit
        {
            Count,
            Percent,
            Permyriad,
            Maximum,
        }

        /// <summary>The panel's lines in its order: the name logged, the stat's Id in the game, and its unit.</summary>
        public static IReadOnlyList<(string Label, string Stat, Unit Unit)> Lines { get; } = new (string, string, Unit)[]
        {
            ("level", "level", Unit.Count),
            ("life", "maximum_life", Unit.Count),
            ("mana", "maximum_mana", Unit.Count),
            ("energy shield", "maximum_energy_shield", Unit.Count),
            ("spirit", "spirit", Unit.Count),
            ("strength", "strength", Unit.Count),
            ("dexterity", "dexterity", Unit.Count),
            ("intelligence", "intelligence", Unit.Count),
            ("armour", "armour", Unit.Count),
            ("evasion rating", "evasion_rating", Unit.Count),
            ("movement speed modifier", "movement_velocity_+permyriad", Unit.Permyriad),
            ("fire resistance", "fire_damage_resistance_%", Unit.Percent),
            ("fire resistance uncapped", "uncapped_fire_damage_resistance_%", Unit.Percent),
            ("fire resistance maximum", "maximum_fire_damage_resistance_%", Unit.Maximum),
            ("cold resistance", "cold_damage_resistance_%", Unit.Percent),
            ("cold resistance uncapped", "uncapped_cold_damage_resistance_%", Unit.Percent),
            ("cold resistance maximum", "maximum_cold_damage_resistance_%", Unit.Maximum),
            ("lightning resistance", "lightning_damage_resistance_%", Unit.Percent),
            ("lightning resistance uncapped", "uncapped_lightning_damage_resistance_%", Unit.Percent),
            ("lightning resistance maximum", "maximum_lightning_damage_resistance_%", Unit.Maximum),
            ("chaos resistance", "chaos_damage_resistance_%", Unit.Percent),
            ("chaos resistance uncapped", "uncapped_chaos_damage_resistance_%", Unit.Percent),
            ("chaos resistance maximum", "maximum_chaos_damage_resistance_%", Unit.Maximum),
        };

        /// <summary>
        ///     One log line a panel line: "life 390 (maximum_life key 240, buffs)", "chaos resistance 0% (chaos_damage_resistance_%
        ///     key 302, absent)"; a stat the catalog does not list has no number. <paramref name="component"/> is what another
        ///     component holds for the same total, added when known ("; Life component 390").
        /// </summary>
        public static string Format(string label, string stat, Unit unit, int? key, int value, Source source, (string Name, int Value)? component = null)
        {
            var also = component is { } other ? $"; {other.Name} {other.Value.ToString(CultureInfo.InvariantCulture)}" : string.Empty;
            if (source == Source.NotListed || key == null)
            {
                return $"{Prefix}{label}: {stat} not in game-ids.txt{also}";
            }

            if (source == Source.Absent && unit == Unit.Maximum)
            {
                return $"{Prefix}{label}: not held in either list ({stat} key {key.Value.ToString(CultureInfo.InvariantCulture)}){also}";
            }

            var said = unit switch
            {
                Unit.Percent or Unit.Maximum => $"{value.ToString(CultureInfo.InvariantCulture)}%",
                Unit.Permyriad => $"{(value >= 0 ? "+" : string.Empty)}{(value / 100m).ToString("0.##", CultureInfo.InvariantCulture)}% ({value.ToString(CultureInfo.InvariantCulture)} permyriad)",
                _ => value.ToString(CultureInfo.InvariantCulture),
            };
            return $"{Prefix}{label} {said} ({stat} key {key.Value.ToString(CultureInfo.InvariantCulture)}, {source.ToString().ToLowerInvariant()}){also}";
        }
    }
}
