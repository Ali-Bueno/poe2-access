namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Services;

    /// <summary>The trials' data-driven pieces: HUD formats as patterns, counters said on change, icons named, room doors opening.</summary>
    public static class TrialDataTests
    {
        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(TheRoundFormatMatchesTheShownLine), TheRoundFormatMatchesTheShownLine),
            (nameof(ATrialsRoundsComeFromTheAreaLevel), ATrialsRoundsComeFromTheAreaLevel),
            (nameof(TheExitLeverIsTheOneThatOpenedAsTheRoundWasWon), TheExitLeverIsTheOneThatOpenedAsTheRoundWasWon),
            (nameof(TheCrystalsFormatMatchesInAnyLanguage), TheCrystalsFormatMatchesInAnyLanguage),
            (nameof(AFormatWithoutNumbersIsNoPattern), AFormatWithoutNumbersIsNoPattern),
            (nameof(ACounterIsSaidOnChangeNotOnFirstSight), ACounterIsSaidOnChangeNotOnFirstSight),
            (nameof(AFallingCounterIgnoresRises), AFallingCounterIgnoresRises),
            (nameof(ACounterGoneStartsOver), ACounterGoneStartsOver),
            (nameof(AnIconIsNamedByItsArtInTheLanguageThenEnglish), AnIconIsNamedByItsArtInTheLanguageThenEnglish),
            (nameof(TheKindComesFromTheKey), TheKindComesFromTheKey),
            (nameof(ADoorIsKnownByItsFileAndOpenState), ADoorIsKnownByItsFileAndOpenState),
            (nameof(AnOpeningDoorIsNewOnce), AnOpeningDoorIsNewOnce),
            (nameof(AClassIsKnownByItsCardsLine), AClassIsKnownByItsCardsLine),
            (nameof(TheLargerCardIsTheChosenOne), TheLargerCardIsTheChosenOne),
            (nameof(AnAscendancysStartIsKnownByItsId), AnAscendancysStartIsKnownByItsId),
            (nameof(TheGuideKeepsTheNextStepAfterTheLastWeaponPoint), TheGuideKeepsTheNextStepAfterTheLastWeaponPoint),
            (nameof(TheBuildsNextNodeIsOneThereArePointsFor), TheBuildsNextNodeIsOneThereArePointsFor),
            (nameof(ANodeOfAWeaponSetIsPaidWithThatSetsPoints), ANodeOfAWeaponSetIsPaidWithThatSetsPoints),
            (nameof(TheAttributeANoteRecommendsIsNamedOrColoured), TheAttributeANoteRecommendsIsNamedOrColoured),
            (nameof(TheCostOfUnconfirmedChangesIsTwoAmounts), TheCostOfUnconfirmedChangesIsTwoAmounts),
            (nameof(AnAscendancysStartIsNoStepOfTheBuild), AnAscendancysStartIsNoStepOfTheBuild),
        };

        private static void AnAscendancysStartIsNoStepOfTheBuild()
        {
            var plan = new BuildPlan("build", new[]
            {
                new BuildPassive("melee17", 0, 0, string.Empty),
                new BuildPassive("AscendancyWarrior3Start", 1, 0, string.Empty),
                new BuildPassive("AscendancyWarrior3Notable6_0", 2, 0, string.Empty),
            });
            var both = plan.StepsOver(new HashSet<string> { "melee17", "AscendancyWarrior3Start", "AscendancyWarrior3Notable6_0" });
            Expect(2, both.Count);
            Expect(1, both.Steps["AscendancyWarrior3Notable6_0"]);
            // Before ascending the class's tree shows neither: one node is yet to come, not two.
            Expect(1, plan.StepsOver(new HashSet<string> { "melee17" }).NotShown);
        }

        private static void TheGuideKeepsTheNextStepAfterTheLastWeaponPoint()
        {
            // Act 3 Duelist, 43/72. Set II can catch up but every one of its nodes was already taken.
            var points = new TreePoints(0, 0, new[] { 7, 8 }) { WeaponSetSpent = new[] { 1, 0 } };
            var pending = new[] { (Step: 57, Pool: 1), (Step: 32, Pool: TreePoints.SkillPool) };
            var ranked = pending.OrderBy(node => BuildPlan.PointsOrder(node.Pool, points)).ToList();
            Expect(32, ranked.First().Step);
            Expect(0, points.Of(ranked.First().Pool));
            Expect(32, BuildPlan.TakeNow(ranked, points).Single());
            Expect(true, BuildPlan.PointsOrder(2, points) < BuildPlan.PointsOrder(TreePoints.SkillPool, points));
        }

        private static void TheBuildsNextNodeIsOneThereArePointsFor()
        {
            static TreePoints Points(int skill, int ascendancy) => new(skill, ascendancy, Array.Empty<int>());
            const int Tree = TreePoints.SkillPool;
            const int Ascendancy = TreePoints.AscendancyPool;

            // No skill points and two of the ascendancy's (yarkidius, just ascended): the ascendancy's nodes first.
            Expect(true, BuildPlan.PointsOrder(Ascendancy, Points(0, 2)) < BuildPlan.PointsOrder(Tree, Points(0, 2)));
            Expect(true, BuildPlan.PointsOrder(Tree, Points(3, 0)) < BuildPlan.PointsOrder(Ascendancy, Points(3, 0)));
            // Points in both: the trials' first (yarkey, 2026-12-14, two of each); the counts unread: the file's order alone.
            Expect(true, BuildPlan.PointsOrder(Ascendancy, Points(2, 2)) < BuildPlan.PointsOrder(Tree, Points(2, 2)));
            Expect(BuildPlan.PointsOrder(Tree, null), BuildPlan.PointsOrder(Ascendancy, null));
            // A weapon set's points after the ascendancy's and the tree's ("Act 3 - 1.0 Sand Master Duelist" names its
            // weapon sets' nodes first, and the guide sent yarkey five points away from the ascendancy).
            var sets = new TreePoints(2, 2, new[] { 6, 6 });
            Expect(true, BuildPlan.PointsOrder(Ascendancy, sets) < BuildPlan.PointsOrder(1, sets));
            Expect(true, BuildPlan.PointsOrder(Tree, sets) < BuildPlan.PointsOrder(2, sets));
            var paired = new TreePoints(0, 0, new[] { 6, 6 });
            Expect(true, BuildPlan.PointsOrder(Tree, paired) < BuildPlan.PointsOrder(1, paired));
            // None in either: the next point is a level's, the class's tree first.
            Expect(true, BuildPlan.PointsOrder(Tree, Points(0, 0)) < BuildPlan.PointsOrder(Ascendancy, Points(0, 0)));

            // The Build list: as many nodes of each tree as it has points, in the order given; one alone with no points.
            var pending = new[] { ("forge", Ascendancy), ("anvil", Ascendancy), ("coal", Ascendancy), ("area", Tree), ("cry", Tree) };
            Expect("forge anvil", string.Join(' ', BuildPlan.TakeNow(pending, Points(0, 2))));
            Expect("forge area cry", string.Join(' ', BuildPlan.TakeNow(pending, Points(5, 1))));
            Expect("forge", string.Join(' ', BuildPlan.TakeNow(pending, Points(0, 0))));
            Expect(5, BuildPlan.TakeNow(pending, null).Count);
        }

        private static void ANodeOfAWeaponSetIsPaidWithThatSetsPoints()
        {
            // A set names how to spend a point, not an independent budget.
            var plan = BuildPlan.Parse("""{"passives":[{"id":"melee17"},{"id":"slow_attacks2_","weapon_set":1},{"id":"warcries12","weapon_set":2},"dexterity82_",{"id":"dexterity82_","weapon_set":1}]}""")!;
            Expect(1, plan.WeaponSetOf("slow_attacks2_"));
            Expect(2, plan.WeaponSetOf("warcries12"));
            Expect(0, plan.WeaponSetOf("melee17"));
            Expect(1, plan.WeaponSetOf("dexterity82_")); // named again under its set, as the Twister file does

            var points = new TreePoints(0, 0, new[] { 8, 8 });
            Expect(false, points.HasPoints);
            Expect(TreePoints.AscendancyPool, TreePoints.PoolOf(true, 1));
            Expect(2, TreePoints.PoolOf(false, 2));
            Expect(0, points.Of(1));

            var pending = new[] { ("area", TreePoints.SkillPool), ("slow", 1), ("slower", 1), ("cry", 2) };
            var one = points with { Skill = 1 };
            Expect("area", string.Join(' ', BuildPlan.TakeNow(pending, one)));
            Expect("slow cry", string.Join(' ', BuildPlan.TakeNow(pending.Skip(1), one)));
            Expect("slow slower cry", string.Join(' ', BuildPlan.TakeNow(pending.Skip(1), points with { Skill = 2 })));
            var catchUp = new TreePoints(0, 0, new[] { 6, 8 }) { WeaponSetSpent = new[] { 2, 0 } };
            Expect(true, catchUp.HasPoints);
            Expect(0, catchUp.Of(1));
            Expect(2, catchUp.Of(2));
            Expect("cry", string.Join(' ', BuildPlan.TakeNow(pending, catchUp)));
            Expect("area cry", string.Join(' ', BuildPlan.TakeNow(pending, catchUp with { Skill = 1 })));
            Expect("slow cry", string.Join(' ', BuildPlan.TakeNow(pending.Skip(1), new TreePoints(2, 0, new[] { 1, 3 }))));
            // Points that pay for none of them: the next one alone, so the list is never empty.
            Expect("area", string.Join(' ', BuildPlan.TakeNow(pending.Take(1), points)));
            // A set whose label did not read is paid from the tree's own points.
            var unread = new TreePoints(2, 0, Array.Empty<int>());
            Expect(2, unread.Of(1));
            Expect("area slow", string.Join(' ', BuildPlan.TakeNow(pending, unread)));
        }

        private static void TheAttributeANoteRecommendsIsNamedOrColoured()
        {
            static IEnumerable<string> Words(BuildNotes.Attribute attribute) => new[] { attribute.ToString(), attribute == BuildNotes.Attribute.Strength ? "Fuerza" : attribute == BuildNotes.Attribute.Dexterity ? "Destreza" : "Inteligencia" };
            Expect(BuildNotes.Attribute.Strength, BuildNotes.Recommended("<m>{<red>{Strength +5 is recommended}}", Words));
            Expect(BuildNotes.Attribute.Dexterity, BuildNotes.Recommended("Destreza +5", Words));
            Expect(BuildNotes.Attribute.Intelligence, BuildNotes.Recommended("<m>{<blue>{Attribute is recommended}}", Words));
            Expect(null, BuildNotes.Recommended("Strength or Dexterity", Words));
            Expect(null, BuildNotes.Recommended("Take this one next", Words));
        }

        private static void TheCostOfUnconfirmedChangesIsTwoAmounts()
        {
            Expect(("4.273", "3.826"), TreePoints.SplitCost("4.273 > 3.826")!.Value);
            Expect(null, TreePoints.SplitCost(string.Empty));
            Expect(null, TreePoints.SplitCost("4.273"));
            Expect(null, TreePoints.SplitCost("a > b"));
        }

        private static void AnAscendancysStartIsKnownByItsId()
        {
            Expect(true, BuildPlan.IsAscendancyStart("AscendancyWarrior3Start"));
            Expect(true, BuildPlan.IsAscendancyStart("AscendancyWitch1Start__"));
            Expect(false, BuildPlan.IsAscendancyStart("AscendancyWarrior3Notable6_0"));
            Expect(false, BuildPlan.IsAscendancyStart("marauder_start"));
        }

        private static void ATrialsRoundsComeFromTheAreaLevel()
        {
            var catalog = new TrialCatalog(new(), new(StringComparer.Ordinal), new() { ["1"] = "4", ["60"] = "7", ["75"] = "10" });
            Expect(4, catalog.RoundsAt(38));
            Expect(7, catalog.RoundsAt(60));
            Expect(7, catalog.RoundsAt(74));
            Expect(10, catalog.RoundsAt(83));
            Expect(null, catalog.RoundsAt(0));
            Expect(null, TrialCatalog.Empty.RoundsAt(38));
        }

        private static void TheExitLeverIsTheOneThatOpenedAsTheRoundWasWon()
        {
            var news = new ExitLeverNews();
            Expect(null, news.Poll(0, new[] { (1u, true, 5f), (2u, false, 30f) }));
            news.RoundWon(1000);
            Expect(null, news.Poll(1500, new[] { (1u, true, 5f), (2u, true, 30f) }));
            Expect(2u, news.Poll(2600, new[] { (1u, true, 5f), (2u, true, 30f) }));
            Expect(null, news.Poll(3000, new[] { (1u, true, 5f), (2u, true, 30f) }));

            var unseen = new ExitLeverNews();
            unseen.RoundWon(0);
            Expect(null, unseen.Poll(1000, new[] { (1u, true, 20f) }));
            Expect(3u, unseen.Poll(2000, new[] { (1u, true, 20f), (3u, true, 8f) }));

            var none = new ExitLeverNews();
            none.RoundWon(0);
            Expect(null, none.Poll(2000, new[] { (1u, false, 20f) }));
            Expect(null, none.Poll(40000, new[] { (1u, false, 20f) }));
            Expect(1u, none.Poll(52000, new[] { (1u, true, 20f) }));
            Expect(null, none.Poll(53000, new[] { (1u, true, 20f) }));
        }

        private static void AClassIsKnownByItsCardsLine()
        {
            var catalog = new TrialCatalog(new(), new(StringComparer.Ordinal)
            {
                ["en"] = new(StringComparer.Ordinal) { ["ascendancy:Warrior3"] = "Smith of Kitava", ["ascendancy:Warrior3:about"] = "You hunger for power.", ["effect:BoonX:about"] = "Shared line." },
                ["es"] = new(StringComparer.Ordinal) { ["ascendancy:Warrior3:about"] = "Ansías el poder." },
            });
            Expect("ascendancy:Warrior3", catalog.AscendancyOf("Ansías el poder."));
            Expect("ascendancy:Warrior3", catalog.AscendancyOf("You hunger for power."));
            Expect(null, catalog.AscendancyOf("Shared line."));
            Expect(null, catalog.AscendancyOf("Smith of Kitava"));
        }

        /// <summary>The altar as dumped on 2026-11-14: Titan enlarged on the left, the build's class on the right.</summary>
        private static void TheLargerCardIsTheChosenOne()
        {
            Localization.Set("en", new());
            var cards = AscendancyChoice.InOrder(new[]
            {
                new AscendancyCard("Warbringer", "A good man must be roused to war.", false, 1279.5f, 585),
                new AscendancyCard("Smith of Kitava", "You hunger for power.", true, 1864.5f, 585),
                new AscendancyCard("Titan", "Now is the time to rise.", false, 739.5f, 819),
            });
            Expect(0, AscendancyChoice.Chosen(cards));
            Expect("Titan, 1 of 3. Now is the time to rise.", AscendancyChoice.Line(cards, 0));
            Expect("Smith of Kitava, 3 of 3, in the build. You hunger for power.", AscendancyChoice.Line(cards, 2));
            Expect(string.Empty, AscendancyChoice.Line(cards, -1));
            var level = cards.Select(card => card with { Width = 585 }).ToList();
            Expect(-1, AscendancyChoice.Chosen(level));
            Expect(-1, AscendancyChoice.Chosen(new[] { cards[0] }));
            var opened = cards.Select(card => card with { Width = card.InBuild ? 1170 : 585 }).ToList();
            Expect(2, AscendancyChoice.Chosen(opened));
            Expect(false, AscendancyChoice.Opened(cards, 0));
            Expect("Smith of Kitava, tree preview", AscendancyChoice.Line(opened, 2));
        }

        private static void Expect<T>(T expected, T actual)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new Exception($"expected '{expected}', got '{actual}'");
            }
        }

        private static void TheRoundFormatMatchesTheShownLine()
        {
            var pattern = TrialCatalog.PatternOf("Round <ultimatumnumber>{{{0}/{1}}}")!;
            var line = TrialLines.Read(pattern, new[] { "Honor: 288/513", "Round 3/10" })!;
            Expect("Round 3/10", line.Text);
            Expect(3, line.Value);
            Expect(10, line.Of);
            Expect(null, TrialLines.Read(pattern, new[] { "Round" }));
        }

        private static void TheCrystalsFormatMatchesInAnyLanguage()
        {
            var line = TrialLines.Read(TrialCatalog.PatternOf("{0} cristales de la muerte restantes"), new[] { "5 cristales de la muerte restantes" })!;
            Expect(5, line.Value);
            Expect(0, line.Of);
            Expect(null, TrialLines.Read(TrialCatalog.PatternOf("{0} Death Crystals remaining"), new[] { "Death Crystal" }));
        }

        private static void AFormatWithoutNumbersIsNoPattern()
        {
            Expect(null, TrialCatalog.PatternOf("Active Modifiers"));
            Expect(null, TrialLines.Read(null, new[] { "Round 3/10" }));
        }

        private static void ACounterIsSaidOnChangeNotOnFirstSight()
        {
            var rounds = new CounterWatch(fallsOnly: false);
            Expect(null, rounds.Heard(new CounterLine("Round 1/10", 1, 10)));
            Expect(null, rounds.Heard(new CounterLine("Round 1/10", 1, 10)));
            Expect(2, rounds.Heard(new CounterLine("Round 2/10", 2, 10))?.Value);
        }

        private static void AFallingCounterIgnoresRises()
        {
            var crystals = new CounterWatch(fallsOnly: true);
            Expect(null, crystals.Heard(new CounterLine("5 left", 5, 0)));
            Expect(4, crystals.Heard(new CounterLine("4 left", 4, 0))?.Value);
            Expect(null, crystals.Heard(new CounterLine("6 left", 6, 0)));
            Expect(2, crystals.Heard(new CounterLine("2 left", 2, 0))?.Value);
        }

        private static void ACounterGoneStartsOver()
        {
            var rounds = new CounterWatch(fallsOnly: false);
            rounds.Heard(new CounterLine("Round 4/10", 4, 10));
            Expect(null, rounds.Heard(null));
            Expect(null, rounds.Heard(new CounterLine("Round 1/10", 1, 10)));
        }

        private static TrialCatalog Catalog() => new(
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["art/2dart/uiimages/ingame/sanctum/booncurseicons/cursehonedclawsicon"] = "effect:AfflictionMonsterMoreDamage",
                ["art/2dart/uiimages/ingame/ultimatum/icons/reducedrecovery"] = "mod:PlayerDebuffRecoveryReduction1",
            },
            new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal)
            {
                ["en"] = new(StringComparer.Ordinal)
                {
                    ["effect:AfflictionMonsterMoreDamage"] = "Honed Claws",
                    ["effect:AfflictionMonsterMoreDamage:about"] = "Monsters deal 30% more Damage",
                    ["mod:PlayerDebuffRecoveryReduction1"] = "Reduced Recovery",
                    ["label:round"] = "Round <ultimatumnumber>{{{0}/{1}}}",
                },
                ["es"] = new(StringComparer.Ordinal) { ["effect:AfflictionMonsterMoreDamage:about"] = "Los monstruos infligen un 30% más de daño" },
            });

        private static void AnIconIsNamedByItsArtInTheLanguageThenEnglish()
        {
            var catalog = Catalog();
            var key = catalog.KeyOfIcon("Art/2DArt/UIImages/InGame/Sanctum/BoonCurseIcons/CurseHonedClawsIcon.dds")!;
            Expect("effect:AfflictionMonsterMoreDamage", key);
            Expect("Honed Claws", catalog.Text(key));
            Expect(null, catalog.KeyOfIcon("Art/2DItems/QuestItems/RewardCraftingBench.dds"));
            Expect("Reduced Recovery", catalog.Text(catalog.KeyOfIcon("Art/2DArt/UIImages/InGame/Ultimatum/Icons/ReducedRecovery")!));
            Expect(string.Empty, catalog.About("mod:PlayerDebuffRecoveryReduction1"));
            Expect(true, catalog.Pattern(TrialCatalog.RoundLabel)!.IsMatch("Round 7/10"));
            Expect(null, catalog.Pattern(TrialCatalog.CrystalsLabel));
            Expect(2, catalog.Count);
        }

        private static void TheKindComesFromTheKey()
        {
            Expect(TrialEntryKind.Affliction, TrialCatalog.KindOf("effect:AfflictionTrapSpeed"));
            Expect(TrialEntryKind.Boon, TrialCatalog.KindOf("effect:BoonMovementSpeed"));
            Expect(TrialEntryKind.Modifier, TrialCatalog.KindOf("mod:MonsterNoFlaskCharges"));
            Expect(TrialEntryKind.Room, TrialCatalog.KindOf("room:Gauntlet"));
            Expect(TrialEntryKind.Ascendancy, TrialCatalog.KindOf("ascendancy:Warrior1"));
            Expect(TrialEntryKind.Other, TrialCatalog.KindOf("label:round"));
        }

        private static void ADoorIsKnownByItsFileAndOpenState()
        {
            Expect(true, TrialDoors.IsDoor("Metadata/Terrain/Gallows/Leagues/Sanctum/Objects/SanctumRoomSelectorDoor@12"));
            Expect(false, TrialDoors.IsDoor("Metadata/Terrain/Gallows/Leagues/Sanctum/Objects/FloorTransitionDoor"));
            Expect(true, TrialDoors.IsOpen(new[] { ("wall", 0L), ("open", 1L) }));
            Expect(false, TrialDoors.IsOpen(new[] { ("wall", 1L), ("open", 0L) }));
            Expect(false, TrialDoors.IsOpen(Array.Empty<(string, long)>()));
        }

        private static void AnOpeningDoorIsNewOnce()
        {
            var watch = new OpenDoorWatch();
            Expect(0, watch.NewlyOpen(new[] { (1u, false), (2u, false), (3u, false) }).Count);
            Expect(2u, watch.NewlyOpen(new[] { (1u, false), (2u, true), (3u, false) }).Single());
            Expect(0, watch.NewlyOpen(new[] { (1u, false), (2u, true), (3u, false) }).Count);
            watch.Reset();
            Expect(2u, watch.NewlyOpen(new[] { (2u, true) }).Single());
        }
    }
}
