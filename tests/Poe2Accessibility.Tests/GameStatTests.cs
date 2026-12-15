namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using GameReader.RemoteEnums;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>
    ///     The host's GameStats enum made from the game's Stats table (tools/Poe2UiExtract game-stats), and the dev command
    ///     `charsheet` that names the character panel's totals in the log.
    /// </summary>
    public static class GameStatTests
    {
        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(AStatIdBecomesANameByTheOldRule), AStatIdBecomesANameByTheOldRule),
            (nameof(AnIdThatMakesNoNameIsRefused), AnIdThatMakesNoNameIsRefused),
            (nameof(EachRowIsItsRowPlusOne), EachRowIsItsRowPlusOne),
            (nameof(TwoIdsWithOneNameStopTheFile), TwoIdsWithOneNameStopTheFile),
            (nameof(TheCompiledEnumAgreesWithTheCatalog), TheCompiledEnumAgreesWithTheCatalog),
            (nameof(TheSheetSaysTheValueTheStatAndWhereItWasHeld), TheSheetSaysTheValueTheStatAndWhereItWasHeld),
            (nameof(EverySheetStatIsInTheCatalog), EverySheetStatIsInTheCatalog),
        };

        private static void AStatIdBecomesANameByTheOldRule()
        {
            Equal("level", StatEnumSource.Name("level"), "a plain Id");
            Equal("fire_damage_resistance_percentage", StatEnumSource.Name("fire_damage_resistance_%"), "a percent sign");
            Equal("culling_strike_threshold_positive_percentage", StatEnumSource.Name("culling_strike_threshold_+%"), "a plus before it");
            Equal("melee_skill_gem_level_positive_", StatEnumSource.Name("melee_skill_gem_level_+"), "a plus at the end");
            Equal("damage_taken_negative_percentage", StatEnumSource.Name("damage_taken_-%"), "a minus");
            Equal("X_mana_per_4_strength", StatEnumSource.Name("X_mana_per_4_strength"), "a capital and a digit inside");
        }

        private static void AnIdThatMakesNoNameIsRefused()
        {
            Equal(null, StatEnumSource.Name("1_handed_damage"), "a leading digit");
            Equal(null, StatEnumSource.Name("has space"), "a blank");
            Equal(null, StatEnumSource.Name("a.b"), "another sign");
            Equal(null, StatEnumSource.Name("base"), "a C# keyword");
            Equal(null, StatEnumSource.Name(string.Empty), "nothing");
            var (text, problem) = StatEnumSource.Write(new[] { "level", "a b" });
            Equal(null, text, "no file");
            Expect(true, problem?.Contains("row 1 'a b'", StringComparison.Ordinal) == true, "the row and its Id are named");
        }

        private static void EachRowIsItsRowPlusOne()
        {
            var (text, problem) = StatEnumSource.Write(new[] { "level", "item_drop_slots", "fire_damage_resistance_%" });
            Equal(null, problem, "no problem");
            Expect(true, text!.Contains("        level = 0 + 1,", StringComparison.Ordinal), "row 0 is key 1");
            Expect(true, text.Contains("        fire_damage_resistance_percentage = 2 + 1,", StringComparison.Ordinal), "row 2 is key 3, named");
            Expect(true, text.Contains("public enum GameStats", StringComparison.Ordinal), "the host's enum");
        }

        private static void TwoIdsWithOneNameStopTheFile()
        {
            var (text, problem) = StatEnumSource.Write(new[] { "level", "x_+", "x_positive_" });
            Equal(null, text, "no file");
            Expect(true, problem?.Contains("rows 1 'x_+' and 2 'x_positive_'", StringComparison.Ordinal) == true, "both rows named");
        }

        // Both come from the same table: an enum left behind by a patch names the stat next to the one meant (1.0: strength read 563,
        // the game's 562), and the catalog's stats are the ones the plugin reads.
        private static void TheCompiledEnumAgreesWithTheCatalog()
        {
            var stats = CatalogStats();
            Expect(true, stats.Count >= 30, "the catalog lists its stats");
            foreach (var (id, key) in stats)
            {
                var name = StatEnumSource.Name(id);
                Expect(true, name != null && Enum.TryParse<GameStats>(name, out var compiled) && (int)compiled == key, $"{id}: GameStats.{name} is the catalog's {key}");
            }
        }

        private static void TheSheetSaysTheValueTheStatAndWhereItWasHeld()
        {
            Equal(
                "Character sheet: life 390 (maximum_life key 240, buffs); Life component 390",
                CharacterSheet.Format("life", "maximum_life", CharacterSheet.Unit.Count, 240, 390, CharacterSheet.Source.Buffs, ("Life component", 390)),
                "a count beside the component's");
            Equal(
                "Character sheet: chaos resistance 0% (chaos_damage_resistance_% key 302, absent)",
                CharacterSheet.Format("chaos resistance", "chaos_damage_resistance_%", CharacterSheet.Unit.Percent, 302, 0, CharacterSheet.Source.Absent),
                "a stat the game holds none of");
            Equal(
                "Character sheet: movement speed modifier +10.5% (1050 permyriad) (movement_velocity_+permyriad key 237, items)",
                CharacterSheet.Format("movement speed modifier", "movement_velocity_+permyriad", CharacterSheet.Unit.Permyriad, 237, 1050, CharacterSheet.Source.Items),
                "ten-thousandths as a signed percentage");
            Equal(
                "Character sheet: movement speed modifier -4% (-400 permyriad) (movement_velocity_+permyriad key 237, buffs)",
                CharacterSheet.Format("movement speed modifier", "movement_velocity_+permyriad", CharacterSheet.Unit.Permyriad, 237, -400, CharacterSheet.Source.Buffs),
                "a slower character");
            Equal(
                "Character sheet: fire resistance maximum: not held in either list (maximum_fire_damage_resistance_% key 139)",
                CharacterSheet.Format("fire resistance maximum", "maximum_fire_damage_resistance_%", CharacterSheet.Unit.Maximum, 139, 0, CharacterSheet.Source.Absent),
                "a cap neither list holds is no 0% (the panel says Max 75%)");
            Equal(
                "Character sheet: fire resistance maximum 76% (maximum_fire_damage_resistance_% key 139, buffs)",
                CharacterSheet.Format("fire resistance maximum", "maximum_fire_damage_resistance_%", CharacterSheet.Unit.Maximum, 139, 76, CharacterSheet.Source.Buffs),
                "a cap a list holds is its number");
            Equal(
                "Character sheet: spirit: spirit not in game-ids.txt",
                CharacterSheet.Format("spirit", "spirit", CharacterSheet.Unit.Count, null, 0, CharacterSheet.Source.NotListed),
                "a stat the catalog lacks has no number");
        }

        private static void EverySheetStatIsInTheCatalog()
        {
            var listed = CatalogStats().Select(stat => stat.Id).ToHashSet(StringComparer.Ordinal);
            foreach (var (label, stat, _) in CharacterSheet.Lines)
            {
                Expect(true, listed.Contains(stat), $"{label}: {stat} is in game-ids.txt (GameIdExtractor.Stats)");
            }
        }

        private static List<(string Id, int Key)> CatalogStats()
        {
            var directory = AppContext.BaseDirectory;
            while (!File.Exists(Path.Join(directory, "Poe2Accessibility", "catalog", "game-ids.txt")))
            {
                directory = Path.GetDirectoryName(directory) ?? throw new FileNotFoundException("game-ids.txt is not under any folder above the tests");
            }

            return File.ReadLines(Path.Join(directory, "Poe2Accessibility", "catalog", "game-ids.txt"))
                .Select(line => line.Split(' '))
                .Where(parts => parts.Length == 3 && parts[0] == "stat")
                .Select(parts => (parts[1], int.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture)))
                .ToList();
        }
    }
}
