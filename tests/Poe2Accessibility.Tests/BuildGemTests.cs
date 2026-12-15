namespace Poe2Accessibility.Tests
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Poe2Accessibility.Services;

    /// <summary>The Build Planner's gems: the file's skills, the active build, and what the character has of them.</summary>
    public static class BuildGemTests
    {
        // The shape of a Mobalytics export (yarkey's build, 2026-11-10): gem paths under Gem/ and Gems/.
        private const string File =
            "{\"name\":\"Twister\",\"passives\":[\"projectiles18\"],\"skills\":[" +
            "{\"id\":\"Metadata/Items/Gems/SkillGemWhirlingSlash\",\"level_interval\":[1,100],\"support_skills\":[" +
            "{\"id\":\"Metadata/Items/Gems/SupportGemRageTwo\",\"level_interval\":[1,100]},{\"id\":\"Metadata/Items/Gems/SupportGemMartialTempoTwo\",\"level_interval\":[1,100]}]}," +
            "{\"id\":\"Metadata/Items/Gem/SkillGemTwister\",\"level_interval\":[1,100],\"support_skills\":[{\"id\":\"Metadata/Items/Gems/SupportGemFrostNexus\",\"level_interval\":[30,100]}]}," +
            "{\"id\":\"Metadata/Items/Gem/SkillGemCombatFrenzy\",\"level_interval\":[26,100],\"support_skills\":[]}," +
            "{\"id\":\"Metadata/Items/Gem/SkillGemFangsOfFrost\",\"level_interval\":[6,100]}," +
            "{\"id\":\"Metadata/Items/Gem/SkillGemOld\",\"level_interval\":[1,10]}]}";

        public static IEnumerable<(string Name, Action Test)> All() => new (string, Action)[]
        {
            (nameof(TheFilesSkillsAreReadWithTheirSupports), TheFilesSkillsAreReadWithTheirSupports),
            (nameof(TheActiveBuildIsTheCharactersFile), TheActiveBuildIsTheCharactersFile),
            (nameof(ATreesBuildIsItsOwnCharacters), ATreesBuildIsItsOwnCharacters),
            (nameof(AGuidesStageIsToldFromTheNext), AGuidesStageIsToldFromTheNext),
            (nameof(ABuildOfAnotherClassIsNeverTheCharacters), ABuildOfAnotherClassIsNeverTheCharacters),
            (nameof(ARemovedBuildEndsAtOnce), ARemovedBuildEndsAtOnce),
            (nameof(ASupportIsWhereTheCharacterHasIt), ASupportIsWhereTheCharacterHasIt),
            (nameof(ASkillsSupportsAreHeardByGroup), ASkillsSupportsAreHeardByGroup),
            (nameof(AMetaGemsSkillIsAmongItsGems), AMetaGemsSkillIsAmongItsGems),
            (nameof(TheNextGemIsOneTheLevelAllows), TheNextGemIsOneTheLevelAllows),
            (nameof(AGemIsNamedInTheGamesLanguage), AGemIsNamedInTheGamesLanguage),
            (nameof(TheGameFilesNameTheBuildsGems), TheGameFilesNameTheBuildsGems),
            (nameof(AnEngravingChoiceIsNamedBeforeItsLevel), AnEngravingChoiceIsNamedBeforeItsLevel),
            (nameof(AnEngravingChoiceSaysWhetherItIsHeld), AnEngravingChoiceSaysWhetherItIsHeld),
            (nameof(AnEngravingTabSaysWhatItsSkillHas), AnEngravingTabSaysWhatItsSkillHas),
            (nameof(TooManyMarksAreNoBuild), TooManyMarksAreNoBuild),
            (nameof(TheStepsAreOfTheNodesTheTreeShows), TheStepsAreOfTheNodesTheTreeShows),
            (nameof(MarkupGoesAndAPlaceToFillStays), MarkupGoesAndAPlaceToFillStays),
        };

        private static void Expect<T>(T expected, T actual, string what)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new Exception($"{what}: expected '{expected}', got '{actual}'");
            }
        }

        private static void TheFilesSkillsAreReadWithTheirSupports()
        {
            var plan = BuildPlan.Parse(File)!;
            Expect(5, plan.Skills.Count, "skills");
            Expect("SkillGemWhirlingSlash SkillGemTwister SkillGemCombatFrenzy SkillGemFangsOfFrost SkillGemOld", string.Join(" ", plan.Skills.Select(skill => skill.Gem.Key)), "keys whatever the folder");
            Expect("SupportGemRageTwo SupportGemMartialTempoTwo", string.Join(" ", plan.Skills[0].Supports.Select(support => support.Key)), "supports in the file's order");
            Expect((26, 100), (plan.Skills[2].Gem.FromLevel, plan.Skills[2].Gem.ToLevel), "level interval");
            var bare = BuildPlan.Parse("{\"passives\":[],\"skills\":[{\"id\":\"a\",\"level_interval\":31}]}")!.Skills[0].Gem;
            Expect((31, 100), (bare.FromLevel, bare.ToLevel), "a bare number is the first level");
            foreach (var kept in new[] { "{\"build\":{\"hash\":\"x\",\"content\":{\"name\":\"Web\",\"passives\":[\"a\"]}}}", "{\"build\":{\"hash\":\"x\",\"name\":\"Web\",\"passives\":[\"a\"]}}",
                         "{\"build\":{\"hash\":\"x\",\"content\":\"{\\\"name\\\":\\\"Web\\\",\\\"passives\\\":[\\\"a\\\"]}\"}}", "{\"name\":\"Web\",\"passives\":[\"a\"]}" })
            {
                Expect("Web", BuildPlan.ParseOnline(kept)?.Name, "a build of the website, however the game keeps it: " + kept);
            }

            Expect(null, BuildPlan.ParseOnline("{\"build\":{\"hash\":\"x\"}}"), "one with no build in it");
            Expect(0, BuildPlan.Parse("{\"passives\":[]}")!.Skills.Count, "a file without skills");
            Expect(true, BuildGems.IsGemId("Metadata/Items/Gem/SkillGemTwister") && BuildGems.IsGemId("Metadata/Items/Gems/SupportGemUncut") &&
                         !BuildGems.IsGemId("Metadata/Items/Currency/CurrencyIdentification"), "gems lie under Gem/ and Gems/");
        }

        private static void TheActiveBuildIsTheCharactersFile()
        {
            const string Config = "[UI]\r\nfoo=1\r\nactive_builds=[{\"character\":\"yarkey\",\"path\":\"file:C:/Users/x/BuildPlanner/Campaign.build\"},{\"character\":\"web\",\"path\":\"https://example/build\"}]\r\nbar=2\r\n";
            Expect("C:/Users/x/BuildPlanner/Campaign.build", BuildPlan.ActivePath(Config, "yarkey"), "the character's file");
            Expect(null, BuildPlan.ActivePath(Config, "hairin"), "a character with no build");
            Expect(null, BuildPlan.ActivePath(Config, "web"), "a build that is no file");
            Expect("a1B2.json", BuildPlan.ActivePath("active_builds=[{\"character\":\"web\",\"path\":\"online:a1B2\"}]", "web"), "one of the website is the game's copy of it");
            Expect(null, BuildPlan.ActivePath("active_builds=not json", "yarkey"), "a broken line");
            Expect(null, BuildPlan.ActivePath("[UI]\nfoo=1", "yarkey"), "no line");
        }

        /// <summary>What one character's tree marked is never the build of the next character played, nor of the co-op partner.</summary>
        private static void ATreesBuildIsItsOwnCharacters()
        {
            var folder = System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests", "builds-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(folder);
            try
            {
                System.IO.File.WriteAllText(System.IO.Path.Join(folder, "Twister.build"), File);
                System.IO.File.WriteAllText(System.IO.Path.Join(folder, "Other.build"), "{\"name\":\"Other\",\"passives\":[\"melee3\"],\"skills\":[]}");
                var config = System.IO.Path.Join(folder, "config.ini");
                var other = System.IO.Path.Join(folder, "Other.build").Replace('\\', '/');
                System.IO.File.WriteAllText(config, "active_builds=[{\"character\":\"hairin\",\"path\":\"file:" + other + "\"}]");
                var plans = new BuildPlanFolder(folder, config);
                Expect("Twister", plans.Matching("yarkey", new[] { "projectiles18" })?.Name, "the plan under yarkey's marks");
                Expect("Twister", plans.Active("yarkey")?.Name, "is yarkey's while the tree is closed");
                Expect("Other", plans.Active("hairin")?.Name, "another character has the build the game's settings give it");
                Expect(null, plans.Active("kehgan")?.Name, "and one with no build has none, not yarkey's");
                Expect("Twister", plans.Matching(string.Empty, new[] { "projectiles18" })?.Name, "a tree read without the character's name is still read");
                Expect(null, plans.Active(string.Empty)?.Name, "but is nobody's build afterwards");
                Expect(null, plans.Matching("yarkey", Array.Empty<string>())?.Name, "the tree showing no marks");
                Expect(null, plans.Active("yarkey")?.Name, "is that character's news");
            }
            finally
            {
                System.IO.Directory.Delete(folder, true);
            }
        }

        /// <summary>A Duelist made with a deleted Mercenary's name is not given the Mercenary's build; an unknown class changes nothing.</summary>
        private static void ABuildOfAnotherClassIsNeverTheCharacters()
        {
            var before = PassiveTreeCatalog.Shared;
            var folder = System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests", "builds-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(folder);
            try
            {
                PassiveTreeCatalog.Shared = PassiveTreeCatalog.Parse("{\"classes\":{\"en\":{\"Metadata/Characters/StrDex/StrDexFourb\":\"Mercenary\",\"Metadata/Characters/Str/StrFour\":\"Duelist\"}}}");
                var known = PassiveTreeCatalog.Shared.EnglishClassNames;
                Expect(true, BuildClassMatch.Differs("Mercenary", "Duelist", known), "another class");
                Expect(false, BuildClassMatch.Differs("Mercenary", "mercenary", known), "the same class");
                Expect(false, BuildClassMatch.Differs("Mercenary", string.Empty, known), "the character's class unknown");
                Expect(false, BuildClassMatch.Differs(null, "Duelist", known), "a plan of no class");
                Expect(false, BuildClassMatch.Differs("Odd", "Duelist", known), "a plan class the files do not know");
                Expect("Mercenary", BuildClassMatch.PlanClass(new BuildPlan("x", new List<BuildPassive>()) { Ascendancy = "Mercenary3" }, PassiveTreeCatalog.Shared), "the class of an ascendancy");
                System.IO.File.WriteAllText(System.IO.Path.Join(folder, "Merc.build"), "{\"name\":\"Merc\",\"ascendancy\":\"Mercenary3\",\"passives\":[\"a\",\"b\"],\"skills\":[]}");
                var config = System.IO.Path.Join(folder, "config.ini");
                var path = System.IO.Path.Join(folder, "Merc.build").Replace('\\', '/');
                System.IO.File.WriteAllText(config, "active_builds=[{\"character\":\"yarkey\",\"path\":\"file:" + path + "\"}]");
                var plans = new BuildPlanFolder(folder, config);
                var told = new List<string>();
                plans.Log = told.Add;
                Expect(null, plans.Active("yarkey", "Duelist")?.Name, "same name, another class: no build from the settings");
                Expect(null, plans.Matching("yarkey", new[] { "a", "b" }, "Duelist")?.Name, "nor from the tree's marks");
                plans.Shown("yarkey", "Merc", "Duelist");
                Expect(null, plans.Active("yarkey", "Duelist")?.Name, "nor from the planner's list");
                Expect(1, told.Count(line => line.Contains("is a Mercenary build, not this Duelist character's")), "told once");
                Expect("Merc", plans.Active("yarkey", "Mercenary")?.Name, "the same class keeps the build");
                Expect("Merc", plans.Active("yarkey")?.Name, "an unknown class is as before");
                Expect("Merc", plans.Matching("kehgan", new[] { "a", "b" })?.Name, "the tree's marks with no class");
            }
            finally
            {
                PassiveTreeCatalog.Shared = before;
                System.IO.Directory.Delete(folder, true);
            }
        }

        /// <summary>A build removed in the game (its settings entry gone) is no build here, though the tree showed it before.</summary>
        private static void ARemovedBuildEndsAtOnce()
        {
            var folder = System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests", "builds-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(folder);
            try
            {
                System.IO.File.WriteAllText(System.IO.Path.Join(folder, "Twister.build"), File);
                var config = System.IO.Path.Join(folder, "config.ini");
                var path = System.IO.Path.Join(folder, "Twister.build").Replace('\\', '/');
                System.IO.File.WriteAllText(config, "active_builds=[{\"character\":\"yarkey\",\"path\":\"file:" + path + "\"}]");
                var plans = new BuildPlanFolder(folder, config);
                Expect("Twister", plans.Matching("yarkey", new[] { "projectiles18" })?.Name, "the tree's marks");
                Expect("Twister", plans.Active("yarkey")?.Name, "the build while the settings are older");
                System.IO.File.WriteAllText(config, "active_builds=[]");
                System.IO.File.SetLastWriteTimeUtc(config, DateTime.UtcNow.AddMinutes(1));
                Expect(null, plans.Active("yarkey")?.Name, "removed in the game: no build, though the file is still in the folder");
                Expect(null, plans.Active("yarkey")?.Name, "and it stays so");
            }
            finally
            {
                System.IO.Directory.Delete(folder, true);
            }
        }

        /// <summary>
        ///     A guide's later stage holds the first stage's whole tree, some nodes twice: kehgan's "Lvl 1-23" was read as
        ///     "23+ Unarmed", 33 entries against 29 over the same 27 nodes (2026-11-13).
        /// </summary>
        private static void AGuidesStageIsToldFromTheNext()
        {
            var folder = System.IO.Path.Join(System.IO.Path.GetTempPath(), "poe2access-tests", "builds-" + Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(folder);
            try
            {
                void Write(string name, string passives) =>
                    System.IO.File.WriteAllText(System.IO.Path.Join(folder, name + ".build"), "{\"name\":\"" + name + "\",\"passives\":[" + passives + "],\"skills\":[]}");
                Write("23+ Unarmed", "\"a\",\"a\",\"b\",\"b\",\"c\",\"d\",\"e\"");
                Write("Lvl 1-23", "\"a\",\"b\",\"c\"");
                var config = System.IO.Path.Join(folder, "config.ini");
                var marks = new HashSet<string> { "a", "b", "c" };
                var plans = new BuildPlanFolder(folder, config);
                Expect("Lvl 1-23", plans.Matching("kehgan", marks)?.Name, "the stage whose tree is the marks, not the next that holds it");
                Expect("23+ Unarmed", plans.Matching("kehgan", new HashSet<string> { "a", "b", "c", "d", "e" })?.Name, "the next stage under its own marks");

                Write("Lvl 1-23 Cold", "\"c\",\"b\",\"a\"");
                string Entry(string character, string name) =>
                    "{\"character\":\"" + character + "\",\"path\":\"file:" + System.IO.Path.Join(folder, name + ".build").Replace('\\', '/') + "\"}";
                System.IO.File.WriteAllText(config, "active_builds=[" + Entry("kehgan", "Lvl 1-23") + "," + Entry("yarkey", "Lvl 1-23 Cold") + "]");
                var twins = new BuildPlanFolder(folder, config);
                Expect("Lvl 1-23", twins.Matching("kehgan", marks)?.Name, "of two files with one tree, the one the game's settings name");
                Expect("Lvl 1-23 Cold", twins.Matching("yarkey", marks)?.Name, "for each character its own");

                // The planner's list is the game's own word, before its settings are written.
                twins.Shown("kehgan", " lvl 1-23 cold ");
                Expect("Lvl 1-23 Cold", twins.Active("kehgan")?.Name, "the build picked in the list is the character's at once, the tree closed");
                Expect("Lvl 1-23 Cold", twins.Matching("kehgan", marks)?.Name, "and stays so under marks two files share");
                Expect("Lvl 1-23 Cold", twins.Active("yarkey")?.Name, "another character keeps its own");
                twins.Shown("kehgan", "Ninguna");
                Expect("Lvl 1-23 Cold", twins.Active("kehgan")?.Name, "a name of no file tells nothing");
                twins.Shown("kehgan", "23+ Unarmed");
                Expect("23+ Unarmed", twins.Active("kehgan")?.Name, "another file picked is read, and no other");
                Expect("Lvl 1-23", twins.Matching("kehgan", new HashSet<string> { "a", "b" })?.Name, "marks of another tree outrank a name picked before");

                // A number written as a null or a text stopped every file read after it; a settings file never written threw.
                System.IO.File.WriteAllText(System.IO.Path.Join(folder, "Broken.build"), "{\"name\":\"Broken\",\"passives\":[{\"id\":\"q\",\"weapon_set\":null}],\"skills\":[{\"id\":\"g\",\"level_interval\":[null,\"3\"]}]}");
                var mended = new BuildPlanFolder(folder, System.IO.Path.Join(folder, "no-such.ini"));
                Expect("Broken", mended.Matching("hairin", new HashSet<string> { "q" })?.Name, "a file with a number mistyped is read without it");
                Expect("Broken", mended.Active("hairin")?.Name, "and no settings file is no build of the settings', not a fault");

                // The list shows the name written in the file (play log 2026-11-13), which the file's own name cannot always spell.
                System.IO.File.WriteAllText(System.IO.Path.Join(folder, "ACT 34 - Grenades.build"), "{\"name\":\"ACT 3/4 - Grenades \",\"passives\":[\"x\",\"y\"],\"skills\":[]}");
                var slashed = new BuildPlanFolder(folder, config);
                var told = new List<string>();
                slashed.Log = told.Add;
                slashed.Shown("kehgan", "ACT 3/4 - Grenades");
                Expect("ACT 3/4 - Grenades ", slashed.Active("kehgan")?.Name, "a name with a slash and a trailing space is its file");
                Expect("Build plan: kehgan follows ACT 34 - Grenades.build (the planner's list)", told.LastOrDefault(), "and the log says whose build, which file and why");
                slashed.Shown("kehgan", "ACT 3/4 - Grenades");
                Expect("1", told.Count.ToString(), "once, not at every reading");
            }
            finally
            {
                System.IO.Directory.Delete(folder, true);
            }
        }

        private static void ASupportIsWhereTheCharacterHasIt()
        {
            var plan = BuildPlan.Parse(File)!;
            var holdings = new GemHoldings(
                new[] { new OwnedSkill("SkillGemWhirlingSlash", new[] { "SupportGemMartialTempo" }), new OwnedSkill("SkillGemTwister", new[] { "SupportGemRageTwo" }) },
                new[] { "SupportGemFrostNexus" });
            var statuses = BuildGems.Status(plan, 23, holdings);
            Expect("SkillGemWhirlingSlash SkillGemTwister SkillGemCombatFrenzy SkillGemFangsOfFrost", string.Join(" ", statuses.Select(status => status.Skill.Gem.Key)), "a skill past its levels is left out");
            Expect("True True False False", string.Join(" ", statuses.Select(status => status.Owned)), "owned");
            var slash = statuses[0].Supports;
            Expect((GemState.InOtherSkill, "SkillGemTwister"), (slash[0].State, slash[0].Held), "socketed in another skill");
            Expect((GemState.OtherTier, "SupportGemMartialTempo"), (slash[1].State, slash[1].Held), "another tier in its socket");
            Expect(GemState.InBag, statuses[1].Supports[0].State, "cut, in the inventory");
            var own = BuildGems.StatusOf(plan.Skills[0], 23, holdings, new OwnedSkill("SkillGemWhirlingSlash", new[] { "SupportGemRageTwo" }));
            Expect((GemState.Socketed, GemState.Missing), (own.Supports[0].State, own.Supports[1].State), "the copy asked about decides");
            Expect("SkillGemTwister", string.Join(" ", BuildGems.SkillsUsing(plan, 23, "SupportGemFrostNexus").Select(skill => skill.Gem.Key)), "the skills a support goes in");
            Expect(null, BuildGems.SkillOf(plan, 23, "SkillGemOld"), "a skill past its levels is no longer the build's");
        }

        private static void ASkillsSupportsAreHeardByGroup()
        {
            static string Support(string key, int from, int to) => "{\"id\":\"Metadata/Items/Gems/" + key + "\",\"level_interval\":[" + from + "," + to + "]}";
            var plan = BuildPlan.Parse("{\"name\":\"Groups\",\"passives\":[],\"skills\":[{\"id\":\"Metadata/Items/Gem/SkillGemTwister\",\"level_interval\":[1,100],\"support_skills\":[" +
                string.Join(",", Support("SupportGemRageTwo", 1, 100), Support("SupportGemBrutality", 1, 100), Support("SupportGemMartialTempoTwo", 1, 100),
                    Support("SupportGemFrostNexus", 1, 100), Support("SupportGemZenithTwo", 1, 100), Support("SupportGemLate", 26, 100), Support("SupportGemGone", 1, 10)) + "]}]}")!;
            var own = new OwnedSkill("SkillGemTwister", new[] { "SupportGemRageTwo", "SupportGemMartialTempo", "SupportGemStranger", "SupportGemGone" });
            var holdings = new GemHoldings(new[] { own, new OwnedSkill("SkillGemOther", new[] { "SupportGemFrostNexus" }) }, new[] { "SupportGemBrutality" });
            var groups = BuildGems.Grouped(BuildGems.StatusOf(plan.Skills[0], 23, holdings, own), own);
            static string Keys(IEnumerable<SupportStatus> supports) => string.Join(" ", supports.Select(support => support.Gem.Key));
            Expect(6, groups.Wanted, "the supports the build still uses at this level");
            Expect("SupportGemRageTwo", Keys(groups.Socketed), "socketed");
            Expect("SupportGemBrutality", Keys(groups.InBag), "in the inventory");
            Expect("SupportGemMartialTempoTwo SupportGemMartialTempo", Keys(groups.OtherTier) + " " + groups.OtherTier[0].Held, "another tier, with the one held");
            Expect("SupportGemFrostNexus SkillGemOther", Keys(groups.InOtherSkill) + " " + groups.InOtherSkill[0].Held, "in another skill, with the skill");
            Expect("SupportGemZenithTwo SupportGemLate", Keys(groups.Missing), "missing, a later one among them, in the build's order");
            Expect("SupportGemStranger SupportGemGone", string.Join(" ", groups.Outside), "socketed here and not the build's: a stranger, one the build dropped; not the other tier");
            Expect(0, BuildGems.Grouped(BuildGems.StatusOf(plan.Skills[0], 23, holdings, null), null).Outside.Count, "a skill not owned holds no stranger");

            Localization.Set("es", new());
            try
            {
                Expect("Asistencias de la build: 1 de 4 engarzadas. Engarzadas: Furia II. En tu inventario: Brutalidad. De otro nivel: tienes Furia I, la build pide Furia II. " +
                       "En otra habilidad: Nexo, en Tornado. Faltan: Cénit II; Lanzamiento calculado, desde el nivel 26. Fuera de la build: Ajena",
                    Announcements.BuildSupportGroups(4, new[] { "Furia II" }, new[] { "Brutalidad" }, new[] { Announcements.BuildTierHeld("Furia I", "Furia II") },
                        new[] { Announcements.GemInSkill("Nexo", "Tornado") }, new[] { "Cénit II", Announcements.GemFromLevel("Lanzamiento calculado", 26) }, new[] { "Ajena" }),
                    "the count, then each group that holds something");
                Expect("Asistencias de la build: 2 de 2 engarzadas", Announcements.BuildSupportGroups(2, new[] { "A", "B" }, Array.Empty<string>(), Array.Empty<string>(),
                    Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>()), "all socketed: the count alone");
                Expect("Asistencias de la build: 0 de 1 engarzadas. Faltan: A", Announcements.BuildSupportGroups(1, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(),
                    Array.Empty<string>(), new[] { "A" }, Array.Empty<string>()), "an empty group is not named");
                Expect("Fuera de la build: A", Announcements.BuildSupportGroups(0, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(),
                    Array.Empty<string>(), Array.Empty<string>(), new[] { "A" }), "a build skill without supports names only the strangers");
            }
            finally
            {
                Localization.Set("en", new());
            }
        }

        /// <summary>
        ///     Raxx's Oracle build (BuildPlanner folder, 2026-11-28) lists Thunderstorm among Cast on Critical's supports, and
        ///     Thunderstorm on its own with the meta's two supports: one gem, supported by the meta's supports.
        /// </summary>
        private static void AMetaGemsSkillIsAmongItsGems()
        {
            static string Gem(string key, int from) => "{\"id\":\"Metadata/Items/Gems/" + key + "\",\"level_interval\":[" + from + ",100]}";
            var plan = BuildPlan.Parse("{\"name\":\"Oracle\",\"passives\":[],\"skills\":[" +
                "{\"id\":\"Metadata/Items/Gems/SkillGemThunderstorm\",\"level_interval\":[14,100],\"support_skills\":[" + Gem("SupportGemMagnifiedEffectTwo", 1) + "," + Gem("SupportGemConduction", 1) + "]}," +
                "{\"id\":\"Metadata/Items/Gems/SkillGemCastOnCritical\",\"level_interval\":[58,100],\"support_skills\":[" +
                Gem("SkillGemThunderstorm", 14) + "," + Gem("SupportGemConduction", 1) + "," + Gem("SupportGemMagnifiedEffectTwo", 1) + "]}]}")!;
            var index = new GemIndex(GemCatalog.Parse(
                "{\"gems\":{" +
                "\"Metadata/Items/Gems/SkillGemCastOnCritical\":{\"kind\":\"MetaSkillGem\",\"effects\":[],\"skills\":[],\"tags\":[\"meta\"],\"str\":0,\"dex\":0,\"int\":100}," +
                "\"Metadata/Items/Gems/SkillGemThunderstorm\":{\"kind\":\"ActiveSkillGem\",\"effects\":[],\"skills\":[],\"tags\":[],\"str\":0,\"dex\":0,\"int\":100}," +
                "\"Metadata/Items/Gems/SupportOlrothsConviction\":{\"kind\":\"SupportSkillGem\",\"effects\":[],\"skills\":[],\"tags\":[],\"str\":100,\"dex\":0,\"int\":0}}," +
                "\"names\":{},\"skills\":{}}"));
            static HeldGem Bare(string key) => new(key, Array.Empty<HeldGem>());
            var meta = new HeldGem("SkillGemCastOnCritical", new[] { Bare("SkillGemThunderstorm"), Bare("SupportGemConduction"), Bare("SupportGemMagnifiedEffectTwo"), Bare("SupportOlrothsConviction") });
            var owned = BuildGems.Owned(new[] { meta }, index);
            Expect("SkillGemCastOnCritical: SkillGemThunderstorm SupportGemConduction SupportGemMagnifiedEffectTwo SupportOlrothsConviction | " +
                   "SkillGemThunderstorm: SupportGemConduction SupportGemMagnifiedEffectTwo SupportOlrothsConviction",
                string.Join(" | ", owned.Select(skill => $"{skill.Key}: {string.Join(" ", skill.Supports)}")), "the meta holds its skill; the skill counts, with the meta's supports");
            var statuses = BuildGems.Status(plan, 60, new GemHoldings(owned, Array.Empty<string>()));
            Expect("True True", string.Join(" ", statuses.Select(status => status.Owned)), "both of the build's skills owned");
            Expect(true, statuses.All(status => status.Supports.All(support => support.State == GemState.Socketed)), "the skill socketed in the meta, the supports in both");
            Expect(((BuildGem?)null, false), (BuildGems.Next(statuses, 60).Skill, BuildGems.Next(statuses, 60).Support.HasValue), "nothing next");

            var own = new HeldGem("SkillGemThunderstorm", new[] { Bare("SupportGemFrostNexus") });
            var both = BuildGems.Owned(new[] { meta, own }, index);
            Expect("SupportGemFrostNexus", string.Join(" ", both.Single(skill => skill.Key == "SkillGemThunderstorm").Supports), "a copy in a slot of its own is the one read");

            Localization.Set("es", new());
            try
            {
                Expect("Gemas de la build: 1 de 3 engarzadas. Engarzadas: Tormenta. Faltan: Conducción; Efecto magnificado II", Announcements.BuildSupportGroups(3, new[] { "Tormenta" },
                    Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), new[] { "Conducción", "Efecto magnificado II" }, Array.Empty<string>(), holdsSkills: true), "a meta gem's list holds gems, not only supports");
                Expect("Siguiente: Tormenta en Lanzar al crítico", Announcements.BuildNextHeldSkill("Tormenta", "Lanzar al crítico"), "the skill to put in a meta");
            }
            finally
            {
                Localization.Set("en", new());
            }
        }

        private static void TheNextGemIsOneTheLevelAllows()
        {
            var plan = BuildPlan.Parse(File)!;
            var holdings = new GemHoldings(new[] { new OwnedSkill("SkillGemTwister", Array.Empty<string>()) }, Array.Empty<string>());
            var (skill, support) = BuildGems.Next(BuildGems.Status(plan, 23, holdings), 23);
            Expect("SkillGemWhirlingSlash", skill?.Key, "the file's first missing skill the level allows");
            Expect(null, support?.Support.Key, "a support for a later level is not next");
            (skill, support) = BuildGems.Next(BuildGems.Status(plan, 30, holdings), 30);
            Expect("SupportGemFrostNexus SkillGemTwister", $"{support?.Support.Key} {support?.For.Gem.Key}", "the first open support of an owned skill");
            var all = new GemHoldings(new[] { "SkillGemWhirlingSlash", "SkillGemTwister", "SkillGemFangsOfFrost" }.Select(key => new OwnedSkill(key, Array.Empty<string>())).ToList(), Array.Empty<string>());
            Expect("SkillGemCombatFrenzy", BuildGems.Next(BuildGems.Status(plan, 23, all), 23).Skill?.Key, "then the one for a later level");
        }

        private static void AGemIsNamedInTheGamesLanguage()
        {
            var index = new GemIndex(GemCatalog.Parse(
                "{\"gems\":{" +
                "\"Metadata/Items/Gem/SkillGemTwister\":{\"kind\":\"ActiveSkillGem\",\"effects\":[],\"skills\":[\"TwisterPlayer\"],\"tags\":[],\"str\":0,\"dex\":100,\"int\":0}," +
                "\"Metadata/Items/Gems/SupportGemRageTwo\":{\"kind\":\"SupportSkillGem\",\"effects\":[],\"skills\":[],\"tags\":[],\"str\":100,\"dex\":0,\"int\":0}," +
                "\"Metadata/Items/Gem/SkillGemArmourPiercingRounds\":{\"kind\":\"ActiveSkillGem\",\"effects\":[],\"skills\":[\"LoadArmourPiercingRoundsPlayer\",\"Unnamed\"],\"tags\":[],\"str\":0,\"dex\":100,\"int\":0}," +
                "\"Metadata/Items/Gem/SkillGemSummonSpectre\":{\"kind\":\"ActiveSkillGem\",\"effects\":[],\"skills\":[\"CommandPlayer\"],\"tags\":[],\"str\":0,\"dex\":0,\"int\":100}," +
                "\"Metadata/Items/Gem/SkillGemAxeChop\":{\"kind\":\"ActiveSkillGem\",\"effects\":[],\"skills\":[],\"tags\":[],\"str\":100,\"dex\":0,\"int\":0}}," +
                "\"names\":{\"en\":{\"Metadata/Items/Gem/SkillGemTwister\":\"Twister\",\"Metadata/Items/Gems/SupportGemRageTwo\":\"Rage II\"," +
                "\"Metadata/Items/Gem/SkillGemArmourPiercingRounds\":\"Armour Piercing Rounds\",\"Metadata/Items/Gem/SkillGemSummonSpectre\":\"Spectre: {0}\"," +
                "\"Metadata/Items/Gem/SkillGemAxeChop\":\"[DNT-UNUSED] Axe Chop\"}," +
                "\"es\":{\"Metadata/Items/Gem/SkillGemTwister\":\"Torbellino\",\"Metadata/Items/Gem/SkillGemSummonSpectre\":\"Espectro: {0}\"}," +
                "\"th\":{\"Metadata/Items/Gems/SupportGemRageTwo\":\"<size:37>{Rage II}\"}}," +
                "\"skills\":{\"en\":{\"TwisterPlayer\":\"Twister\",\"LoadArmourPiercingRoundsPlayer\":\"Load Armour Piercing Rounds\",\"CommandPlayer\":\"Command: {0}\"}}}"));
            Expect("Torbellino", GemNames.Of("SkillGemTwister", index, "es"), "from the game files, in the game's language");
            Expect("Rage II", GemNames.Of("SupportGemRageTwo", index, "es"), "English when the language has none");
            Expect("Rage II", GemNames.Of("SupportGemRageTwo", index, "th"), "markup out");
            Expect("Espectro", GemNames.Of("SkillGemSummonSpectre", index, "es"), "a pattern without the place the game fills");
            Expect("Axe Chop", GemNames.Of("SkillGemAxeChop", index, "en"), "a gem marked unused, by its id's words");
            Expect("Frost Nexus", GemNames.Of("SupportGemFrostNexus", index, "en"), "a gem newer than the catalog, by its id's words");
            Expect("Frost Nexus", GemNames.Of("SupportGemFrostNexus"), "and without a catalog at all");
            Expect("Armour Piercing Rounds|Load Armour Piercing Rounds", string.Join("|", GemNames.RowNames("SkillGemArmourPiercingRounds", index, "en")), "a skill row shows the skill's name, which is not its gem's");
            Expect("Twister", string.Join("|", GemNames.RowNames("SkillGemTwister", index, "en")), "the same name once");
            Expect("Spectre|Command", string.Join("|", GemNames.RowNames("SkillGemSummonSpectre", index, "en")), "patterns without their holes");
        }

        /// <summary>The shipped catalog of the name, or null away from the repository.</summary>
        private static string? Shipped(string name)
        {
            for (var folder = new System.IO.DirectoryInfo(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
            {
                var file = System.IO.Path.Combine(folder.FullName, "Poe2Accessibility", "catalog", name);
                if (System.IO.File.Exists(file))
                {
                    return file;
                }
            }

            return null;
        }

        /// <summary>
        ///     The names the Build Planner's lines said on 2026-11-10 ("Siguiente habilidad: Colmillos de escarcha"), now from
        ///     the game files' gems.json: yarkey's builds name 101 gems, and all read as before in every language.
        /// </summary>
        private static void TheGameFilesNameTheBuildsGems()
        {
            if (Shipped("gems.json") is not { } file)
            {
                return;
            }

            var index = new GemIndex(GemCatalog.Parse(System.IO.File.ReadAllText(file)));
            Expect("Colmillos de escarcha", GemNames.Of("SkillGemFangsOfFrost", index, "es"), "the build's next skill");
            Expect("Torbellino", GemNames.Of("SkillGemTwister", index, "es"), "a skill under Gem/");
            Expect("Corte giratorio", GemNames.Of("SkillGemWhirlingSlash", index, "es"), "a skill under Gems/");
            Expect("Furia II", GemNames.Of("SupportGemRageTwo", index, "es"), "a support's tier");
            Expect("Ataques rápidos II", GemNames.Of("SupportGemMartialTempoTwo", index, "es"), "a support named unlike its id");
            Expect("Convicción de Olroth", GemNames.Of("SupportOlrothsConviction", index, "es"), "a lineage support, no SupportGem prefix");
            Expect("Lanzar al infligir impactos críticos", GemNames.Of("SkillGemCastOnCritical", index, "es"), "a meta gem");
            Expect("Fangs of Frost", GemNames.Of("SkillGemFangsOfFrost", index, "en"), "English");
            Expect("Fangs of Frost", GemNames.Of("skillgemfangsoffrost", index, "en"), "whatever the id's case");
            Expect("Espectro", GemNames.Of("SkillGemSummonSpectre", index, "es"), "a name the game fills in play, without its hole");
            Expect("Axe Chop", GemNames.Of("SkillGemAxeChop", index, "es"), "a gem the files mark unused, by its id's words");
            Expect("Frost Nexus Nine", GemNames.Of("SupportGemFrostNexusNine", index, "es"), "a gem newer than the catalog, by its id's words");
            Expect(false, GemNames.Of("SkillGemTwister", index, "th").Contains('<'), "Thai names without their size tag");
            Expect(true, BuildGems.IsSupport("SupportOlrothsConviction", index) && !BuildGems.IsSupport("SupportOlrothsConviction"), "a support whose key does not say so, by the files' kind");
            Expect(true, BuildGems.IsSupport("SupportGemRageTwo", index) && !BuildGems.IsSupport("SkillGemTwister", index), "the kind for the rest too");
            Expect(true, BuildGems.IsSupport("SupportGemFrostNexusNine", index), "a gem the files lack, by its key");
        }

        /// <summary>"Spectre: {0}" came out as "Spectre: {0": every closing brace was taken for a tag's.</summary>
        private static void MarkupGoesAndAPlaceToFillStays()
        {
            Expect("Strength +5 is recommended", BuildNotes.Plain("<m>{<red>{Strength +5 is recommended}}"), "nested tags");
            Expect("Spectre: {0}", BuildNotes.Plain("Spectre: {0}"), "a place the game fills is no tag");
            Expect("Spectre: {0}", BuildNotes.Plain("<size:37>{Spectre: {0}}"), "nor inside a tag");
            Expect("Take this first", BuildNotes.Plain("<b>Take   this <i>{first}"), "bare tags and runs of spaces");
            Expect("half open", BuildNotes.Plain("<red>{half open"), "a tag left open");
            Expect("closed twice", BuildNotes.Plain("<red>{closed twice}}"), "a brace without its pair");
        }

        /// <summary>The engraving window's choice reads "Destrozahuesos, Nivel 1": the build's skill was not marked there (live 2026-11-11).</summary>
        private static void AnEngravingChoiceIsNamedBeforeItsLevel()
        {
            Expect(true, BuildGems.Labels("Destrozahuesos, Nivel 1", "Destrozahuesos"), "the name before the level");
            Expect(true, BuildGems.Labels("destrozahuesos", "Destrozahuesos"), "the name alone");
            Expect(false, BuildGems.Labels("Golpe perfecto, Nivel 5", "Golpe"), "another skill that begins alike");
            Expect(false, BuildGems.Labels("Terremoto, Nivel 1", string.Empty), "a gem with no name");
            Expect(true, BuildGems.Labels("Furious Slam, Level 6 > Level 7", "Furious Slam"), "a level-up's name before its levels");
            Expect(true, BuildGems.LevelsUp("Furious Slam, Level 6 > Level 7"), "a gem the character has, levelled up (live 2026-12-14)");
            Expect(true, BuildGems.LevelsUp("Volcán, Nivel 2 > Nivel 7"), "told by the sign, whatever the word for level");
            Expect(false, BuildGems.LevelsUp("Herald of Ash, Level 7"), "a new gem");
            Expect(false, BuildGems.LevelsUp("Destrozahuesos"), "the name alone");
        }

        /// <summary>Before an uncut gem is spent: whether the build's gem offered is already the character's (user 2026-11-11).</summary>
        private static void AnEngravingChoiceSaysWhetherItIsHeld()
        {
            const string Shared =
                "{\"name\":\"Mace\",\"passives\":[],\"skills\":[" +
                "{\"id\":\"Metadata/Items/Gem/SkillGemBoneshatter\",\"level_interval\":[1,100],\"support_skills\":[{\"id\":\"Metadata/Items/Gems/SupportGemRageTwo\",\"level_interval\":[1,100]}]}," +
                "{\"id\":\"Metadata/Items/Gem/SkillGemRollingSlam\",\"level_interval\":[1,100],\"support_skills\":[{\"id\":\"Metadata/Items/Gems/SupportGemRageTwo\",\"level_interval\":[1,100]}]}]}";
            Expect(2, BuildPlan.Parse(Shared)!.Skills.Count, "the build's skills");
            Localization.Set("es", new());
            try
            {
                Expect("ya la tienes", Announcements.EngraveSkillHeld(true, false), "a skill owned");
                Expect("la tienes en tu inventario", Announcements.EngraveSkillHeld(false, true), "a skill cut and not yet in the panel");
                Expect("no la tienes", Announcements.EngraveSkillHeld(false, false), "a skill to get");
            }
            finally
            {
                Localization.Set("en", new());
            }
        }

        /// <summary>
        ///     A support offered on a skill's tab of the engraving window goes into that skill: the line tells what that skill
        ///     has of it, and on the other tabs which build skills use it and which have it (tester 2026-11-26: the other
        ///     skills' "missing" on a skill's tab read as if something was wrong).
        /// </summary>
        private static void AnEngravingTabSaysWhatItsSkillHas()
        {
            const string Shared =
                "{\"name\":\"Mace\",\"passives\":[],\"skills\":[" +
                "{\"id\":\"Metadata/Items/Gem/SkillGemBoneshatter\",\"level_interval\":[1,100],\"support_skills\":[{\"id\":\"Metadata/Items/Gems/SupportGemRageTwo\",\"level_interval\":[1,100]}]}," +
                "{\"id\":\"Metadata/Items/Gem/SkillGemRollingSlam\",\"level_interval\":[1,100],\"support_skills\":[{\"id\":\"Metadata/Items/Gems/SupportGemRageTwo\",\"level_interval\":[1,100]}]}]}";
            var plan = BuildPlan.Parse(Shared)!;
            static bool Rage(string key) => key == "SupportGemRageTwo";
            static GemHoldings Holding(string[] boneshatter, params string[] bag) =>
                new(new[] { new OwnedSkill("SkillGemBoneshatter", boneshatter), new OwnedSkill("SkillGemRollingSlam", Array.Empty<string>()) }, bag);
            TabSupportAnswer Tab(string skill, GemHoldings holdings) => BuildGems.OnSkillTab(plan, 5, skill, Rage, "SupportGemRageTwo", holdings);
            Expect(new TabSupportAnswer(TabSupport.Has, string.Empty, false), Tab("SkillGemBoneshatter", Holding(new[] { "SupportGemRageTwo" })), "socketed in the tab's skill");
            Expect(new TabSupportAnswer(TabSupport.Needs, string.Empty, false), Tab("SkillGemBoneshatter", Holding(new[] { "SupportGemRage" })),
                "another tier in the tab's skill, the build asking for the one offered");
            Expect(new TabSupportAnswer(TabSupport.NotHere, string.Empty, false), Tab("SkillGemOther", new(new[] { new OwnedSkill("SkillGemOther", new[] { "SupportGemRage" }) }, Array.Empty<string>())),
                "another tier in a skill the build puts none of it in");
            Expect(new TabSupportAnswer(TabSupport.Needs, string.Empty, true), Tab("SkillGemBoneshatter", Holding(Array.Empty<string>(), "SupportGemRageTwo")), "the build's, cut in the bag");
            Expect(new TabSupportAnswer(TabSupport.Needs, string.Empty, false), Tab("SkillGemBoneshatter", Holding(Array.Empty<string>())), "the build's, not held");
            Expect(new TabSupportAnswer(TabSupport.NotHere, string.Empty, false), Tab("SkillGemOther", Holding(Array.Empty<string>())), "a skill the build does not put it in");

            // The choice of another tier than the build's ("Rage I" from Show All, the build asking for Rage II): told by its own key.
            static bool RageOne(string key) => key == "SupportGemRage";
            TabSupportAnswer TierTab(GemHoldings holdings) => BuildGems.OnSkillTab(plan, 5, "SkillGemBoneshatter", RageOne, "SupportGemRage", holdings);
            Expect(new TabSupportAnswer(TabSupport.NotHere, string.Empty, false), TierTab(Holding(new[] { "SupportGemRageTwo" })),
                "the build's tier socketed, another offered: not in the build, like any other support (user 2026-12-14)");
            Expect(new TabSupportAnswer(TabSupport.NotHere, string.Empty, false), TierTab(Holding(new[] { "SupportGemRageThree" })),
                "a third tier socketed: the build's tier is not asked for on another tier's choice");
            Expect(new TabSupportAnswer(TabSupport.NeedsOtherTier, "SupportGemRageTwo", false), TierTab(Holding(Array.Empty<string>())), "the build asks for another tier");
            Expect(new TabSupportAnswer(TabSupport.Has, string.Empty, false), BuildGems.OnSkillTab(plan, 5, "SkillGemBoneshatter", _ => false, "SupportGemRageTwo", Holding(new[] { "SupportGemRageTwo" })),
                "told by its key when the label names nothing the build has");

            static string Places(IReadOnlyList<(BuildSkill Skill, bool Has)> places) => string.Join(" ", places.Select(place => $"{place.Skill.Gem.Key}:{place.Has}"));
            Expect("SkillGemBoneshatter:True SkillGemRollingSlam:False", Places(BuildGems.ForOtherTab(plan, 5, Rage, "SupportGemRageTwo", Holding(new[] { "SupportGemRageTwo" }))), "an attribute tab");
            Expect("SkillGemBoneshatter:False SkillGemRollingSlam:False", Places(BuildGems.ForOtherTab(plan, 5, Rage, "SupportGemRageTwo", GemHoldings.None)), "no skill read yet");
            Expect(string.Empty, Places(BuildGems.ForOtherTab(plan, 5, key => key == "SupportGemBrutality", "SupportGemBrutality", GemHoldings.None)), "a support the build does not use");
            Expect("SkillGemBoneshatter:True SkillGemRollingSlam:False", Places(BuildGems.ForOtherTab(plan, 5, RageOne, "SupportGemRage", Holding(new[] { "SupportGemRageTwo" }))),
                "another tier offered: the build's skills of its family, and who has one");
            var twice = BuildPlan.Parse(Shared.Replace("\"skills\":[", "\"skills\":[{\"id\":\"Metadata/Items/Gem/SkillGemBoneshatter\",\"level_interval\":[1,100],\"support_skills\":[{\"id\":\"Metadata/Items/Gems/SupportGemRageTwo\",\"level_interval\":[1,100]}]},"))!;
            Expect("SkillGemBoneshatter:False SkillGemRollingSlam:False", Places(BuildGems.ForOtherTab(twice, 5, Rage, "SupportGemRageTwo", GemHoldings.None)), "a skill the file lists twice, once");

            Localization.Set("es", new());
            try
            {
                Expect("Destrozahuesos ya tiene esta asistencia", Announcements.SkillHasSupport("Destrozahuesos"), "has");
                Expect("Destrozahuesos necesita esta asistencia", Announcements.SkillNeedsSupport("Destrozahuesos"), "needs");
                Expect("Tienes una en tu inventario", Announcements.SpareInBag, "a spare");
                Expect("No está en la build para Destrozahuesos", Announcements.NotInBuildFor("Destrozahuesos"), "not here");
                Expect("En la build para Destrozahuesos y Golpe rodante", Announcements.InBuildFor(new[] { "Destrozahuesos", "Golpe rodante" }), "two skills");
                Expect("En la build para Destrozahuesos, Terremoto y Golpe rodante", Announcements.InBuildFor(new[] { "Destrozahuesos", "Terremoto", "Golpe rodante" }), "three skills");
                Expect("Destrozahuesos necesita Furia II", Announcements.SkillNeedsGem("Destrozahuesos", "Furia II"), "needs another tier");
                Expect("Destrozahuesos ya la tiene", Announcements.SkillsHaveIt(new[] { "Destrozahuesos" }), "one of them has it");
                Expect("Destrozahuesos y Golpe rodante ya la tienen", Announcements.SkillsHaveIt(new[] { "Destrozahuesos", "Golpe rodante" }), "two have it, one line");
                Expect("No está en la build", Announcements.NotInBuild, "nowhere");
            }
            finally
            {
                Localization.Set("en", new());
            }

            Expect("In the build for Boneshatter", Announcements.InBuildFor(new[] { "Boneshatter" }), "one skill, English");
            Expect("In the build for Boneshatter and Rolling Slam", Announcements.InBuildFor(new[] { "Boneshatter", "Rolling Slam" }), "two skills, English");
        }

        private static void TooManyMarksAreNoBuild()
        {
            Expect(true, BuildPlan.MarksPlausible(85, 1500), "a build's nodes");
            Expect(true, BuildPlan.MarksPlausible(0, 1500), "no build chosen");
            Expect(false, BuildPlan.MarksPlausible(400, 1500), "over a quarter of the tree");
        }

        /// <summary>The shape of yarkey's file (2026-11-10): 85 entries for 60 marked nodes — repeats for weapon sets and attributes, an ascendancy not drawn.</summary>
        private static void TheStepsAreOfTheNodesTheTreeShows()
        {
            var plan = BuildPlan.Parse("{\"passives\":[\"spear3\",\"dexterity20\",{\"id\":\"accuracy38\",\"weapon_set\":1},{\"id\":\"dexterity20\",\"weapon_set\":2}," +
                                       "\"AscendancyMercenary3Small1\",\"AscendancyMercenary3Notable1_\",\"dexterity20\",\"spear3\"]}")!;
            var steps = plan.StepsOver(new HashSet<string> { "spear3", "dexterity20", "accuracy38", "marked_but_not_in_the_file" });
            Expect(8, plan.Passives.Count, "the file's entries");
            Expect(3, steps.Count, "the nodes the tree shows, each once");
            Expect(0, steps.Steps["spear3"], "the first node");
            Expect(1, steps.Steps["dexterity20"], "a node named three times keeps its first place");
            Expect(2, steps.Steps["accuracy38"], "a weapon set's node follows");
            Expect(2, steps.NotShown, "the ascendancy's two nodes are not on the tree");
            Localization.Detect("es");
            try
            {
                Expect("Build: paso 3 de 3", Announcements.BuildStep(steps.Steps["accuracy38"] + 1, steps.Count), "the last step is the count");
                Expect(2, steps.Ascendancy, "both are ascendancy passives by their ids");
                Expect("AscendancyMercenary3Small1, AscendancyMercenary3Notable1_", string.Join(", ", steps.NotShownIds), "named for the log, in the file's order");
                Expect("1 de 3 asignados, 2 puntos fuera de la build, 2 más de la build son pasivas de ascendencia, que este árbol aún no muestra", Announcements.BuildProgress(1, steps.Count, 2, steps.NotShown, steps.Ascendancy), "the list's header says what they are");
                Expect("1 de 3 asignados, 1 más de la build es una pasiva de ascendencia, que este árbol aún no muestra, 2 más de la build no están en este árbol", Announcements.BuildProgress(1, 3, 0, 3, 1), "an ascendancy's node and two of no known kind");
                Expect("1 de 3 asignados, 2 puntos fuera de la build, 2 más de la build no están en este árbol", Announcements.BuildProgress(1, steps.Count, 2, steps.NotShown), "nodes of no known kind keep the plain words");
                Expect("1 de 3 asignados, 1 más de la build no está en este árbol", Announcements.BuildProgress(1, 3, 0, 1), "one node left out");
                Expect("1 de 3 asignados", Announcements.BuildProgress(1, 3, 0, 0), "a file wholly on the tree");
            }
            finally
            {
                Localization.Detect("en");
            }
        }
    }
}
