namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>The Map Modifiers panel written from the area's stats, and the buffs a monster's bar shows (docs/research/area-modifiers.md).</summary>
    public static class AreaModifierTests
    {
        // The map file's own block and its keys (Stats row + 1); the item descriptions it includes are a second catalog.
        private const string MapTexts =
            "{\"source\":\"test\",\"keys\":{\"map_boss_deadly\":900,\"map_pack_size_+%\":901,\"map_area_level_override\":11337,\"base_maximum_life\":902}," +
            "\"texts\":[{\"stats\":\"map_boss_deadly\",\"texts\":{\"en\":[\"1|# \\\"Area contains a [DeadlyMapBoss|Deadly Map Boss]\\\"\"],\"es\":[\"1|# \\\"El área contiene un [DeadlyMapBoss|jefe de mapa mortal]\\\"\"]}}," +
            "{\"stats\":\"map_pack_size_+%\",\"texts\":{\"en\":[\"# \\\"{0}% increased Pack size\\\"\"],\"es\":[\"# \\\"Tamaño de grupo aumentado un {0}%\\\"\"]}}]}";

        private const string Included =
            "{\"source\":\"test\",\"texts\":[{\"stats\":\"base_maximum_life\",\"texts\":{\"en\":[\"# \\\"{0:+d} to maximum Life\\\"\"],\"es\":[\"# \\\"{0:+d} a la vida máxima\\\"\"]}}]}";

        private const string Buffs =
            "{\"flags\":{\"snipers_mark\":\"both\",\"decay\":\"debuff\",\"curse_enfeeble\":\"curse\"}," +
            "\"names\":{\"en\":{\"snipers_mark\":\"Sniper's Mark\",\"decay\":\"Decay\",\"curse_enfeeble\":\"Enfeeble\"},\"es\":{\"decay\":\"Decaimiento\"}}}";

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(PanelLinesInItsOrder), PanelLinesInItsOrder),
            (nameof(UndescribedAndZeroStatsGiveNoLine), UndescribedAndZeroStatsGiveNoLine),
            (nameof(IncludedDescriptionsAreTheFallback), IncludedDescriptionsAreTheFallback),
            (nameof(BarBuffsNamedOnceInTheLanguage), BarBuffsNamedOnceInTheLanguage),
        };

        private static void PanelLinesInItsOrder()
        {
            var catalog = AreaModifiers.FromJson(MapTexts);
            var all = new Dictionary<int, int> { [900] = 1, [901] = 30, [11337] = 65 };
            var lines = catalog.Lines(new[] { 901, 900 }, all, "es", ModTextCatalog.FromJson("{}"));
            Equal(2, lines.Count, "one line a described stat");
            Equal("Tamaño de grupo aumentado un 30%", lines[0], "the panel's order");
            Equal("El área contiene un jefe de mapa mortal", lines[1], "a keyword link said as its text");
            Equal("map_pack_size_+%", catalog.StatId(901), "a key names its stat");
        }

        private static void UndescribedAndZeroStatsGiveNoLine()
        {
            var catalog = AreaModifiers.FromJson(MapTexts);
            var all = new Dictionary<int, int> { [900] = 0, [11337] = 65, [12345] = 4 };
            Equal(0, catalog.Lines(new[] { 900, 11337, 12345 }, all, "en", ModTextCatalog.FromJson("{}")).Count, "nothing worth saying");
        }

        private static void IncludedDescriptionsAreTheFallback()
        {
            var catalog = AreaModifiers.FromJson(MapTexts);
            var lines = catalog.Lines(new[] { 902 }, new Dictionary<int, int> { [902] = 50 }, "en", ModTextCatalog.FromJson(Included));
            Equal(1, lines.Count, "the included file describes it");
            Equal("+50 to maximum Life", lines[0], "written by the included block");
        }

        private static void BarBuffsNamedOnceInTheLanguage()
        {
            var buffs = BarBuffs.FromJson(Buffs);
            var names = buffs.Names(new[] { "decay", "hidden_tracker", "snipers_mark", "decay" }, "es");
            Equal(2, names.Count, "only the bar's buffs, each once");
            Equal("Decaimiento", names[0], "the language's name");
            Equal("Sniper's Mark", names[1], "English when the language lacks one");
        }
    }
}
