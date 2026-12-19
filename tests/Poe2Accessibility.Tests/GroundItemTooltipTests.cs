namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Models;
    using Poe2Accessibility.Services;
    using static Check;

    /// <summary>
    ///     The L3 hold next to a ground item: its HUD tooltip read briefly (docs/controls.md, the L3 table). Lines as the
    ///     contributor's play log of 2026-12-17 shows them; tagged forms as the bag fixture inspect-layers.txt has them.
    /// </summary>
    public static class GroundItemTooltipTests
    {
        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(TheTitleIsFoundAlsoJoinedWithItsBase), TheTitleIsFoundAlsoJoinedWithItsBase),
            (nameof(ARequirementsLineIsToldByItsMarkup), ARequirementsLineIsToldByItsMarkup),
            (nameof(AnIdentifiedItemReadsItsStatsWithMetRequirementsLeftOut), AnIdentifiedItemReadsItsStatsWithMetRequirementsLeftOut),
            (nameof(UnmetRequirementsComeRightAfterTheName), UnmetRequirementsComeRightAfterTheName),
            (nameof(UnidentifiedAndCorruptedStayLines), UnidentifiedAndCorruptedStayLines),
            (nameof(CountsStackSizesAndButtonHintsAreLeftOut), CountsStackSizesAndButtonHintsAreLeftOut),
            (nameof(GoldIsNamedByItsTitle), GoldIsNamedByItsTitle),
            (nameof(TheTooltipIsTheTitlesHighestAncestorWithNothingElseUnderIt), TheTooltipIsTheTitlesHighestAncestorWithNothingElseUnderIt),
            (nameof(WithoutAKnownOutsiderNothingIsTaken), WithoutAKnownOutsiderNothingIsTaken),
            (nameof(HudFurnitureIsTheTrackerTheGaugesAndTheSkillBar), HudFurnitureIsTheTrackerTheGaugesAndTheSkillBar),
            (nameof(ARareSaysItsBaseAfterItsName), ARareSaysItsBaseAfterItsName),
            (nameof(ATitleJoinedWithASpaceIsStillTheTitle), ATitleJoinedWithASpaceIsStillTheTitle),
            (nameof(NoTextBeforeTheTitleButCounts), NoTextBeforeTheTitleButCounts),
            (nameof(AChainCutShortProvesNothing), AChainCutShortProvesNothing),
            (nameof(AQualityWordInTheTitleIsStillTheTitle), AQualityWordInTheTitleIsStillTheTitle),
            (nameof(ABaseShownAsItsOwnTextIsSaid), ABaseShownAsItsOwnTextIsSaid),
            (nameof(AHiddenItemsTooltipIsNotReadByItself), AHiddenItemsTooltipIsNotReadByItself),
        };

        private static void AHiddenItemsTooltipIsNotReadByItself()
        {
            // Dev build log 2026-12-19 13:17:38: the game targeted Spiral Wraps, which the item filter hides, and the HUD's news
            // said "Spiral Wraps. Gloves" by itself (the contributor: remove it; the hold still reads the whole tooltip).
            static string Heard(Func<IEnumerable<string>, bool>? groundItemShown)
            {
                var sink = new Silent();
                var narrator = new ScreenNarrator(sink, new PluginLog(System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests"), false), _ => string.Empty)
                {
                    HudLayer = (IntPtr)12,
                    GroundItemShown = groundItemShown,
                };
                narrator.Reset(true);
                var tracker = ScreenFixtures.Text(1200, "Legacy of the Vaal");
                var hud = ScreenFixtures.Layer(12, 12, false, tracker);
                narrator.OnScreenChange(new ScreenChange(ScreenChangeKind.LayerOpened, hud, hud.Texts), ScreenFixtures.Snapshot(hud), null, IntPtr.Zero);
                var tooltip = new[]
                {
                    ScreenFixtures.Text(1210, "Spiral Wraps"), ScreenFixtures.Text(1211, "Gloves"), ScreenFixtures.Text(1212, "Evasion Rating: 43"),
                    ScreenFixtures.Text(1213, "Requires: 24 Dexterity, 24 Int"),
                };
                var shown = ScreenFixtures.Layer(12, 12, false, new[] { tracker }.Concat(tooltip).ToArray());
                narrator.OnScreenChange(new ScreenChange(ScreenChangeKind.TextsAppeared, shown, tooltip), ScreenFixtures.Snapshot(shown), null, IntPtr.Zero);
                for (var waited = 0; waited < 1000; waited += 50)
                {
                    System.Threading.Thread.Sleep(50);
                    narrator.Tick();
                }

                return string.Join(" | ", sink.Said);
            }

            Equal(true, Heard(null).Contains("Spiral Wraps. Gloves", StringComparison.Ordinal), "unknown to the mod: the HUD's news reads it, as heard");
            Equal(false, Heard(texts => texts.Contains("Spiral Wraps")).Contains("Spiral Wraps", StringComparison.Ordinal), "a ground item's tooltip: nothing by itself");
        }

        private static void AQualityWordInTheTitleIsStillTheTitle()
        {
            // Play log 2026-12-17 20:27:09: "Superior Riveted Mitts | Gloves | Quality: +11% | …", said "Riveted Mitts, magic, A".
            var mitts = new GroundTooltip.Item("Riveted Mitts", "Riveted Mitts", "Riveted Mitts, magic");
            Equal(true, GroundItemTooltip.IsTitle("Superior Riveted Mitts", mitts), "one word before the base");
            Equal(true, GroundItemTooltip.IsTitle("Riveted Mitts Superior", mitts), "or after it, as another language may put it");
            Equal(false, GroundItemTooltip.IsTitle("Find the Riveted Mitts", mitts), "a sentence naming it is no title");
            var lines = new[] { L("Superior Riveted Mitts"), L("Gloves"), L("Quality: +11%"), L("Armour: 42"), L("Unidentified") };
            Equal("Riveted Mitts, magic. Gloves. Quality: +11%. Armour: 42. Unidentified", GroundItemTooltip.Speech(mitts, "Superior Riveted Mitts", lines), "the quality line says it");
        }

        private static void ABaseShownAsItsOwnTextIsSaid()
        {
            var lines = new[] { L("Corruption Horn"), L("Wicker Tiara"), L("Helmet") };
            Equal("Corruption Horn, rare. Wicker Tiara. Helmet", GroundItemTooltip.Speech(Horn, "Corruption Horn", lines), "the base under the name, as a text of its own");
        }

        private static readonly IntPtr Root = new(1);

        private static void ARareSaysItsBaseAfterItsName()
        {
            var lines = new[] { L("Corruption Horn. Wicker Tiara"), L("Helmet"), L("Energy Shield: 32") };
            Equal("Corruption Horn, rare. Wicker Tiara. Helmet. Energy Shield: 32", GroundItemTooltip.Speech(Horn, "Corruption Horn. Wicker Tiara", lines),
                "the base the tooltip shows under the name (play log 2026-12-17 22:29)");
        }

        private static void ATitleJoinedWithASpaceIsStillTheTitle()
        {
            var cuerno = new GroundTooltip.Item("Cuerno de ira", "Tiara de mimbre", "Cuerno de ira, raro");
            var shown = Announcements.Flatten("Cuerno de ira\nTiara de mimbre");
            Equal("Cuerno de ira Tiara de mimbre", shown, "a name ending in a short word runs on into the base");
            Equal(true, GroundItemTooltip.IsTitle(shown, cuerno), "still the title");
            Equal("Cuerno de ira, raro. Tiara de mimbre. Casco", GroundItemTooltip.Speech(cuerno, shown, new[] { L(shown), L("Casco") }), "and its base said");
        }

        private static void NoTextBeforeTheTitleButCounts()
        {
            // HUD 1; one HUD child 3 holds a buff (text 0, "Totem", and its count, text 1) and the tooltip 4 (title text 2, body text 3);
            // the quest tracker 2 (text 4) is elsewhere.
            var chains = Hud(new long[] { 10, 7, 3, 1 }, new long[] { 15, 7, 3, 1 }, new long[] { 11, 4, 3, 1 }, new long[] { 12, 4, 3, 1 }, new long[] { 13, 2, 1 });
            Equal("2,3", string.Join(",", GroundItemTooltip.Members(chains, 2, new[] { 4 }, new[] { 1 }, Root)), "the buff before the title is not the item's");
            var counted = Hud(new long[] { 14, 4, 3, 1 }, new long[] { 11, 4, 3, 1 }, new long[] { 12, 4, 3, 1 }, new long[] { 13, 2, 1 });
            Equal("0,1,2", string.Join(",", GroundItemTooltip.Members(counted, 1, new[] { 3 }, new[] { 0 }, Root)), "a stack's count before the title is");
        }

        private static void AChainCutShortProvesNothing()
        {
            var cut = Hud(new long[] { 13, 2 }, new long[] { 11, 4, 3, 1 }, new long[] { 12, 4, 3, 1 });
            Equal(0, GroundItemTooltip.Members(cut, 1, new[] { 0 }, Array.Empty<int>(), Root).Count, "a quest line whose parents no longer read is no outsider");
            var lost = Hud(new long[] { 13, 2, 1 }, new long[] { 11, 4 }, new long[] { 12, 4, 3, 1 });
            Equal(0, GroundItemTooltip.Members(lost, 1, new[] { 0 }, Array.Empty<int>(), Root).Count, "a title whose parents no longer read: nothing");
        }

        /// <summary>Each HUD text's element, then its parents, up to the HUD layer (address 1).</summary>
        private static IReadOnlyList<IReadOnlyList<IntPtr>> Hud(params long[][] chains) =>
            chains.Select(chain => (IReadOnlyList<IntPtr>)chain.Select(at => new IntPtr(at)).ToList()).ToList();

        private static void TheTooltipIsTheTitlesHighestAncestorWithNothingElseUnderIt()
        {
            // HUD 1; quest tracker 2 (text 0); tooltip 3 with header 4 (the title, text 1) and body 5 (texts 2, 3); flasks 6 (text 4).
            var chains = Hud(new long[] { 10, 2, 1 }, new long[] { 11, 4, 3, 1 }, new long[] { 12, 5, 3, 1 }, new long[] { 13, 5, 3, 1 }, new long[] { 14, 6, 1 });
            Equal("1,2,3", string.Join(",", GroundItemTooltip.Members(chains, 1, new[] { 0 }, Array.Empty<int>(), Root)), "title and body, not the tracker nor the flasks");
        }

        private static void WithoutAKnownOutsiderNothingIsTaken()
        {
            var chains = Hud(new long[] { 11, 4, 3, 1 }, new long[] { 12, 5, 3, 1 });
            Equal(0, GroundItemTooltip.Members(chains, 0, Array.Empty<int>(), Array.Empty<int>(), Root).Count, "the whole HUD is never an item");
            var shared = Hud(new long[] { 10, 4, 3, 1 }, new long[] { 11, 4, 3, 1 });
            Equal(0, GroundItemTooltip.Members(shared, 1, new[] { 0 }, Array.Empty<int>(), Root).Count, "an outsider beside the title: no container");
        }

        private static void HudFurnitureIsTheTrackerTheGaugesAndTheSkillBar()
        {
            var narrator = new ScreenNarrator(new Silent(), new PluginLog(System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests"), false), _ => string.Empty)
            {
                IsSkillBarText = at => at == new IntPtr(7),
                IgnoredHudText = () => new IntPtr(8),
                IsQuestTrackerText = at => at == new IntPtr(9),
            };
            Equal(true, narrator.IsHudFurniture(new ScreenText(new IntPtr(9), "A Call to Arms", GameLayout.InGameUi.QuestTitleName, false, true)), "a quest's title in the tracker");
            Equal(true, narrator.IsHudFurniture(new ScreenText(new IntPtr(1), "Gather Supplies", GameLayout.InGameUi.QuestLineName, false, true)), "a quest line");
            Equal(true, narrator.IsHudFurniture(new ScreenText(new IntPtr(2), "Mana, 260/260", string.Empty, false, true)), "a gauge");
            Equal(true, narrator.IsHudFurniture(new ScreenText(new IntPtr(7), "Inventory Full", string.Empty, false, true)), "the skill bar's alert");
            Equal(true, narrator.IsHudFurniture(new ScreenText(new IntPtr(8), "Rotten Wolf", string.Empty, false, true)), "the aimed monster's name label");
            Equal(false, narrator.IsHudFurniture(new ScreenText(new IntPtr(3), "Wicker Tiara", GameLayout.InGameUi.QuestTitleName, false, true)), "a title_label is not the tracker by name alone");
            Equal(false, narrator.IsHudFurniture(new ScreenText(new IntPtr(4), "Energy Shield: 32", string.Empty, false, true)), "a tooltip line");
        }

        private sealed class Silent : IAccessibilityOutputService
        {
            public List<string> Said { get; } = new();

            public string BackendName => "test";

            public void Speak(string text, bool interrupt = false) => this.Said.Add(text);

            public void Urge(string text, int holdMs = 1500, bool yieldsToMoves = false) => this.Said.Add(text);

            public void Repeat()
            {
            }

            public void Stop()
            {
            }

            public void Dispose()
            {
            }
        }

        private static GroundTooltip.Item Tiara => new("Wicker Tiara", "Wicker Tiara", "Wicker Tiara, magic");

        private static GroundTooltip.Item Horn => new("Corruption Horn", "Wicker Tiara", "Corruption Horn, rare");

        private static GroundTooltip.Item Rune => new("Iron Rune", "Iron Rune", "Iron Rune, 1");

        private static GroundItemTooltip.Line L(string text, string? tagged = null) => new(text, tagged ?? text);

        private static void TheTitleIsFoundAlsoJoinedWithItsBase()
        {
            Equal(true, GroundItemTooltip.IsTitle("Wicker Tiara", Tiara), "a magic item's title");
            Equal(true, GroundItemTooltip.IsTitle("Corruption Horn. Wicker Tiara", Horn), "an identified rare: name and base in one text");
            Equal(false, GroundItemTooltip.IsTitle("Helmet", Tiara), "the class line is no title");
        }

        private static void ARequirementsLineIsToldByItsMarkup()
        {
            Equal(true, GroundItemTooltip.IsRequirementLine("Requires: <valuedefault>{Level <valuedefault>{5}, <valuedefault>{11} Int}"), "bag fixture, all met");
            Equal(true, GroundItemTooltip.IsRequirementLine("Requires: <valuedefault>{<valuedefault>{16} [Dexterity|Dexterity]}"), "one attribute");
            Equal(true, GroundItemTooltip.IsRequirementLine("Requiere: <valuedefault>{Nivel <unmet>{30}}"), "Spanish, unmet");
            Equal(false, GroundItemTooltip.IsRequirementLine("Body Armour: <valuedefault>{Item Level 8}"), "the class line");
            Equal(false, GroundItemTooltip.IsRequirementLine("[EnergyShield|Energy Shield]: <augmented>{43}"), "a property");
            Equal(false, GroundItemTooltip.IsRequirementLine("Grants Skill: <valuedefault>{Spear Throw}"), "a granted skill is kept");
        }

        private static void AnIdentifiedItemReadsItsStatsWithMetRequirementsLeftOut()
        {
            var lines = new[]
            {
                L("Wicker Tiara"), L("Helmet"), L("Energy Shield: 32", "[EnergyShield|Energy Shield]: <augmented>{32}"),
                L("Requires: Level 10, 17 Int", "Requires: <valuedefault>{Level <valuedefault>{10}, <valuedefault>{17} Int}"),
                L("10% increased Energy Shield"), L("+27 to maximum Life"),
            };
            Equal("Wicker Tiara, magic. Helmet. Energy Shield: 32. 10% increased Energy Shield. +27 to maximum Life",
                GroundItemTooltip.Speech(Tiara, "Wicker Tiara", lines), "name, class, figures, modifiers");
        }

        private static void UnmetRequirementsComeRightAfterTheName()
        {
            var lines = new[]
            {
                L("Frenzied Talisman"), L("Talisman"), L("Attacks per Second: 1.30"),
                L("Requires: Level 22, 28 Str, 20 Int", "Requires: <valuedefault>{Level <unmet>{22}, <unmet>{28} Str, <valuedefault>{20} Int}"),
            };
            var talisman = new GroundTooltip.Item("Frenzied Talisman", "Frenzied Talisman", "Frenzied Talisman");
            Equal("Frenzied Talisman. Cannot use: Level 22, 28 Str. Talisman. Attacks per Second: 1.30",
                GroundItemTooltip.Speech(talisman, "Frenzied Talisman", lines), "the unmet values first, the line gone");
        }

        private static void UnidentifiedAndCorruptedStayLines()
        {
            var lines = new[] { L("Wicker Tiara"), L("Helmet"), L("Unidentified", "<unidentified>{Unidentified}"), L("Corrupted", "<corrupted>{Corrupted}") };
            Equal("Wicker Tiara, magic. Helmet. Unidentified. Corrupted", GroundItemTooltip.Speech(Tiara, "Wicker Tiara", lines), "states, not requirements");
        }

        private static void CountsStackSizesAndButtonHintsAreLeftOut()
        {
            var lines = new[]
            {
                L("1"), L("Iron Rune"), L("Stack Size: 1/10"), L("Rune"),
                L("X to use, then A on an unidentified item to apply it.", "<<xbox_button_x>> to use, then <<xbox_button_a>> on an unidentified item to apply it."),
                L("Martial Weapon: 16% increased Physical Damage"),
            };
            Equal("Iron Rune, 1. Rune. Martial Weapon: 16% increased Physical Damage", GroundItemTooltip.Speech(Rune, "Iron Rune", lines), "count, stack size and the hint dropped");
        }

        private static void GoldIsNamedByItsTitle()
        {
            var gold = new GroundTooltip.Item("Gold", string.Empty, string.Empty);
            var lines = new[] { L("6"), L("Gold"), L("Stack Size: 6/10,000"), L("Can be spent at Vendors.") };
            Equal("Gold. Can be spent at Vendors.", GroundItemTooltip.Speech(gold, "Gold", lines), "no spoken name: the title");
        }
    }
}
