namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using Poe2Accessibility.Services;

    /// <summary>The quest step's goal areas by tracker line and language, and the way toward them over the areas' connections.</summary>
    public static class QuestGoalTests
    {
        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(GoalsComeByLineAndLanguageWithEnglishAsFallback), GoalsComeByLineAndLanguageWithEnglishAsFallback),
            (nameof(ALineIsMatchedWhateverTheHudDoesToIt), ALineIsMatchedWhateverTheHudDoesToIt),
            (nameof(ALineTheHudMakesOfAStepElsewhereNamesItsArea), ALineTheHudMakesOfAStepElsewhereNamesItsArea),
            (nameof(AMissingFileIsAnEmptyCatalog), AMissingFileIsAnEmptyCatalog),
            (nameof(NextDoorTheGoalItselfIsTheStep), NextDoorTheGoalItselfIsTheStep),
            (nameof(TwoHopsGiveTheFirstExitOfAShortestWay), TwoHopsGiveTheFirstExitOfAShortestWay),
            (nameof(HereIsTheGoalNeedsNoStep), HereIsTheGoalNeedsNoStep),
            (nameof(VarricWaitsForTheTravelSupplies), VarricWaitsForTheTravelSupplies),
            (nameof(AnUnconnectedAreaHasNoStep), AnUnconnectedAreaHasNoStep),
            (nameof(NoWayLeadsThroughATown), NoWayLeadsThroughATown),
        };

        private static QuestGoalCatalog Sample() => new(
            new Dictionary<string, Dictionary<string, string[]>>
            {
                ["en"] = new() { ["Find the Sanctum"] = new[] { "G2_4_3" }, ["Reach the Grelwood"] = new[] { "G1_4" } },
                ["es"] = new() { ["Encuentra el Santuario"] = new[] { "G2_4_3" } },
            },
            new Dictionary<string, string[]>
            {
                ["G2_4_1"] = new[] { "G2_4_2" },
                ["G2_4_2"] = new[] { "G2_4_1", "G2_4_3" },
                ["G2_4_3"] = new[] { "G2_4_2" },
                ["G2_3"] = new[] { "G2_4_1", "G2_4_3" },
            });

        private static void Expect<T>(T expected, T actual, string what) => Check.Expect(expected, actual, what);

        private static void GoalsComeByLineAndLanguageWithEnglishAsFallback()
        {
            var catalog = Sample();
            Expect("G2_4_3", string.Join(",", catalog.GoalsOf(new[] { "Encuentra el Santuario" }, "es")), "the language's line");
            Expect("G1_4", string.Join(",", catalog.GoalsOf(new[] { "Reach the Grelwood" }, "es")), "a line only English has");
            Expect("G2_4_3,G1_4", string.Join(",", catalog.GoalsOf(new[] { "Find the Sanctum", "Reach the Grelwood" }, "en")), "two lines, both goals");
            Expect(0, catalog.GoalsOf(new[] { "Talk to someone" }, "en").Count, "an unknown line");
            Expect(1, catalog.GoalsOf(new[] { "Find the Sanctum" }, "xx").Count, "an unknown language falls back");
        }

        private static void ALineIsMatchedWhateverTheHudDoesToIt()
        {
            var catalog = Sample();
            Expect(1, catalog.GoalsOf(new[] { "  Find   the\tSanctum " }, "en").Count, "blanks");
            Expect(1, catalog.GoalsOf(new[] { "<white>{Find the Sanctum}" }, "en").Count, "colour");
            Expect(1, catalog.GoalsOf(new[] { "[Find|Find] the Sanctum" }, "en").Count, "a link");
            Expect(2, catalog.GoalsOf(new[] { "Find the Sanctum\r\nReach the Grelwood" }, "en").Count, "a text of two lines");
        }

        private static void ALineTheHudMakesOfAStepElsewhereNamesItsArea()
        {
            var catalog = new QuestGoalCatalog(
                new Dictionary<string, Dictionary<string, string[]>> { ["es"] = new() { ["Viaja a las Tierras de cultivo de Ogham"] = new[] { "G1_6" } } },
                new Dictionary<string, string[]> { ["G1_2"] = new[] { "G1_town", "G1_3", "G1_4" }, ["G1_4"] = new[] { "G1_2", "G1_6" }, ["G1_6"] = new[] { "G1_4" } },
                travel: new Dictionary<string, string[]>
                {
                    ["es"] = new[] { "Viaja a {0}", "Viaja a {0} o {1}" }, ["fr"] = new[] { "Rendez-vous dans la zone «\u00a0{0}\u00a0»" }, ["ko"] = new[] { "{0}(으)로 이동하기" },
                },
                areas: new Dictionary<string, Dictionary<string, string[]>>
                {
                    ["es"] = new() { ["Tierras de cultivo de Ogham"] = new[] { "G1_6" }, ["El bosque singular"] = new[] { "G1_4" } },
                    ["fr"] = new() { ["Le Grelwood"] = new[] { "G1_4" } },
                    ["ko"] = new() { ["그렐우드"] = new[] { "G1_4" } },
                });
            var goals = catalog.TravelGoalsOf(new[] { "Viaja a Tierras de cultivo de Ogham" }, "es");
            Expect("G1_6", string.Join(",", goals), "the area the HUD names");
            Expect(0, catalog.GoalsOf(new[] { "Viaja a Tierras de cultivo de Ogham" }, "es").Count, "no goal to walk to from anywhere");
            Expect("G1_6", string.Join(",", catalog.NextDoor("G1_4", goals)), "next door: its exit is the quest's");
            Expect(0, catalog.NextDoor("G1_2", goals).Count, "two areas off: no exit is, a player takes the waypoint");
            Expect(0, catalog.NextDoor("G1_6", goals).Count, "in the area itself: none");
            Expect("G1_4,G1_6", string.Join(",", catalog.TravelGoalsOf(new[] { "Viaja a El bosque singular o Tierras de cultivo de Ogham" }, "es").Order()), "two areas");
            Expect("G1_4", string.Join(",", catalog.TravelGoalsOf(new[] { "Rendez-vous dans la zone « Le Grelwood »" }, "fr")), "a non-breaking blank in the sentence");
            Expect("G1_4", string.Join(",", catalog.TravelGoalsOf(new[] { "그렐우드(으)로 이동하기" }, "ko")), "the name first");
            Expect(0, catalog.TravelGoalsOf(new[] { "Viaja a un sitio sin nombre" }, "es").Count, "no area of that name");
        }

        private static void AMissingFileIsAnEmptyCatalog()
        {
            var log = new PluginLog(Path.Join(Path.GetTempPath(), "poe2access-tests"), false);
            var catalog = QuestGoalCatalog.Load(log, Path.Join(Path.GetTempPath(), "poe2access-tests", "no-quest-goals.json"));
            Expect(0, catalog.GoalsOf(new[] { "Find the Sanctum" }, "en").Count, "no goals");
            Expect(0, catalog.StepsToward("G2_4_2", new[] { "G2_4_3" }).Count, "no way");
        }

        private static void NextDoorTheGoalItselfIsTheStep() =>
            Expect("G2_4_3", string.Join(",", Sample().StepsToward("G2_4_2", new[] { "G2_4_3" })), "next door");

        private static void TwoHopsGiveTheFirstExitOfAShortestWay() =>
            Expect("G2_4_2", string.Join(",", Sample().StepsToward("G2_4_1", new[] { "G2_4_3" })), "G2_4_1 to G2_4_3 through G2_4_2");

        private static void HereIsTheGoalNeedsNoStep()
        {
            Expect(0, Sample().StepsToward("G2_4_3", new[] { "G2_4_3", "G1_4" }).Count, "here is a goal");
            var both = Sample().StepsToward("G2_3", new[] { "G2_4_3", "G2_4_1" }).OrderBy(area => area).ToList();
            Expect("G2_4_1,G2_4_3", string.Join(",", both), "two goals next door");
        }

        private static void VarricWaitsForTheTravelSupplies()
        {
            const string travel = "Reúne suministros y luego habla con Varric para viajar al Pueblo azak ";
            var catalog = new QuestGoalCatalog(new Dictionary<string, Dictionary<string, string[]>>(),
                new Dictionary<string, string[]>(), new Dictionary<string, List<string[]>>
                {
                    ["es"] = new() { new[] { travel + "({0}/{1})" } },
                });
            var tracker = new[] { "Rescata a los soldados (1/4)", travel + "(68/275)" };
            Expect(207, catalog.MissingSupplies(tracker, "es", "Varric"), "travel cost less current supplies");
            Expect(0, catalog.MissingSupplies(tracker, "es", "Servi"), "another character");
            Expect(0, catalog.MissingSupplies(new[] { travel + "(275/275)" }, "es", "Varric"), "ready");
            Expect(0, catalog.MissingSupplies(new[] { "Habla con Varric (1/4)" }, "es", "Varric"), "unknown counter");
            var waiting = new ScanEntry(113, ScanCategory.Npcs, "Varric, te faltan 207 suministros", 0, 0, 0, ScanEntry.AwaitingSupplies);
            Expect(false, waiting.RingsForQuest(true, tracker), "no repeated quest bell");
            Expect(waiting.Id, QuestMatcher.Targets(new[] { waiting }, tracker).Single().Id, "still listed under Quest");
            Expect(true, (waiting with { Kind = "npc_quest" }).RingsForQuest(true, tracker), "bell when ready");
        }

        private static void AnUnconnectedAreaHasNoStep()
        {
            Expect(0, Sample().StepsToward("G9_9", new[] { "G2_4_3" }).Count, "an area with no connections");
            Expect(0, Sample().StepsToward("G2_4_2", new[] { "G1_4" }).Count, "a goal nothing leads to");
        }

        // The Spires of Deshar with "Use the Desert Map to travel to the Trial of the Sekhemas" on the tracker: the Quest
        // category led back through the Path of Mourning, toward Deshar and the caravan, with a waypoint six steps away, and
        // the player went back and forth twice (2026-12-17). The tables' own connections and line.
        private static void NoWayLeadsThroughATown()
        {
            const string Trial = "Use the Desert Map to travel to the Trial of the Sekhemas";
            var catalog = new QuestGoalCatalog(
                new Dictionary<string, Dictionary<string, string[]>> { ["en"] = new() { [Trial] = new[] { "G2_13" }, ["Travel through the Path of Mourning"] = new[] { "G2_9_2" } } },
                new Dictionary<string, string[]>
                {
                    ["G2_8"] = new[] { "G2_town", "G2_9_1" },
                    ["G2_9_1"] = new[] { "G2_8", "G2_9_2" },
                    ["G2_9_2"] = new[] { "G2_9_1" },
                    ["G2_13"] = new[] { "G2_town" },
                    ["G2_town"] = new[] { "G2_8", "G2_13" },
                });
            var trial = catalog.GoalsOf(new[] { Trial }, "en");
            Expect(0, catalog.StepsToward("G2_9_2", trial).Count, "the Spires to the Trial: past the caravan, a waypoint's trip");
            Expect(0, catalog.StepsToward("G2_9_1", trial).Count, "the Path of Mourning: the caravan two areas off");
            Expect("G2_town", string.Join(",", catalog.StepsToward("G2_8", trial)), "Deshar: the caravan next door, its desert map");
            Expect("G2_13", string.Join(",", catalog.StepsToward("G2_town", trial)), "from the caravan itself, its stop");
            Expect("G2_9_1", string.Join(",", catalog.StepsToward("G2_8", catalog.GoalsOf(new[] { "Travel through the Path of Mourning" }, "en"))), "no town on the way: walked");

            // What the Quest category lists there: the tracker's texts of 22:09:21 and its two objective lines.
            const string Jamanra = "Defeat Jamanra, the Abomination";
            var hud = new[] { "7", "9", "Out Of Mana", Trial, Jamanra, "Cycle Quest 1/3 LT + D-pad right", "Wolf Companion", "2", "The Spires of Deshar", "Where the Honoured Dead lie buried in the sky" };
            var exits = new[]
            {
                new ScanEntry(1, ScanCategory.Exits, "Path of Mourning", 0, 0, 0, QuestMatcher.ExitKind),
                new ScanEntry(2, ScanCategory.Waypoints, "Waypoint", 0, 0, 0, "waypoint"),
            };
            Expect(0, QuestMatcher.Targets(exits, hud, "The Spires of Deshar", "Path of Mourning", leadsTo: Array.Empty<string>(), objectives: new[] { Trial, Jamanra }).Count, "no exit is the quest's");
            Expect(1, QuestMatcher.Targets(exits, hud, "The Spires of Deshar", "Path of Mourning", leadsTo: new[] { "Path of Mourning" }, objectives: new[] { Trial, Jamanra }).Count, "as it was: the exit back");
        }
    }
}
